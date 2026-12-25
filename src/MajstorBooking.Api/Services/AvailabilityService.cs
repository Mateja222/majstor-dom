using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

/// <summary>Sve odluke o tome da li je majstor slobodan su na ovom mestu.</summary>
public class AvailabilityService(AppDbContext db, LocalClock clock, TravelService travel, TravelOptions travelOptions)
{
    private const int SlotStepMinutes = 30;

    private enum Fit { Free, Busy, CannotArrive }

    /// <summary>Odobren deo posla i koliko treba od njega do novog posla i nazad.</summary>
    private record Job(DateTime Start, DateTime End, TimeSpan ToNew, TimeSpan FromNew);

    private record Schedule(List<WorkingHours> Hours, List<Block> TimeOff, List<Job> Booked)
    {
        public Fit Check(IReadOnlyCollection<Block> plan)
        {
            if (plan.Any(p => TimeOff.Any(o => p.Start < o.End && p.End > o.Start)
                    || Booked.Any(j => p.Start < j.End && p.End > j.Start)))
                return Fit.Busy;
            return plan.Any(p => Booked.Any(j =>
                    (j.End <= p.Start && p.Start - j.End < j.ToNew) || (j.Start >= p.End && j.Start - p.End < j.FromNew)))
                ? Fit.CannotArrive : Fit.Free;
        }
    }

    public async Task<AvailabilityDto> GetAvailabilityAsync(int craftsmanId, int serviceId, decimal? quantity, DateOnly? from, int days, int? placeId)
    {
        var service = await GetServiceAsync(craftsmanId, serviceId);
        var estimate = Estimate(service, quantity);

        var now = clock.Now;
        var today = DateOnly.FromDateTime(now);
        // Termini u prošlosti nisu ponudivi, a gornja granica čuva od besmislenih datuma.
        var firstDay = from is null || from < today ? today : from.Value;
        if (firstDay > today.AddYears(1))
            throw AppException.BadRequest("Termini se mogu gledati najviše godinu dana unapred.");

        var schedule = await LoadAsync(craftsmanId, firstDay.ToDateTime(TimeOnly.MinValue), placeId);
        var result = new List<AvailableDayDto>();
        for (var i = 0; i < days; i++)
        {
            var date = firstDay.AddDays(i);
            var starts = new List<TimeOnly>();
            foreach (var h in schedule.Hours.Where(h => h.Day == date.DayOfWeek).OrderBy(h => h.Start))
            {
                var end = date.ToDateTime(h.End);
                for (var s = date.ToDateTime(h.Start); s < end; s = s.AddMinutes(SlotStepMinutes))
                {
                    if (s <= now) continue;
                    var plan = WorkPlanner.Plan(s, estimate.Minutes, service.CanSplit, schedule.Hours, schedule.TimeOff);
                    if (plan is not null && plan[0].Start == s && schedule.Check(plan) == Fit.Free)
                        starts.Add(TimeOnly.FromDateTime(s));
                }
            }
            result.Add(new AvailableDayDto(date, starts));
        }
        return new AvailabilityDto(service.Id, estimate.Minutes, estimate.Price, result);
    }

    /// <summary>Cena, trajanje i raspored po danima za izabrani početak.</summary>
    public async Task<PlanDto> GetPlanAsync(int craftsmanId, int serviceId, decimal? quantity, DateTime startsAt, int? placeId)
    {
        var service = await GetServiceAsync(craftsmanId, serviceId);
        var estimate = Estimate(service, quantity);
        var plan = await PlanAsync(service, clock.ToLocal(startsAt), estimate.Minutes, placeId);
        return new PlanDto(estimate.Minutes, estimate.Price, plan[^1].End,
            plan.Select(b => new SegmentDto(b.Start, b.End)).ToList());
    }

    public async Task<CraftsmanService> GetServiceAsync(int craftsmanId, int serviceId) =>
        await db.Services.AsNoTracking().SingleOrDefaultAsync(s =>
            s.Id == serviceId && s.CraftsmanId == craftsmanId && s.IsActive && s.Craftsman.IsActive && s.Craftsman.User.BlockedAtUtc == null)
        ?? throw AppException.NotFound("Majstor ili usluga nije pronađena.");

    /// <summary>
    /// Odbija samo grad koji je na spisku, a majstor ga nije izabrao. Sela i naselja nisu na spisku,
    /// pa za njih odlučuje daljina.
    /// </summary>
    public async Task EnsureWorksInAsync(int craftsmanId, string? city)
    {
        if (string.IsNullOrWhiteSpace(city)) return;
        var search = Helpers.ToSearchText(city);
        var craftsman = await db.Craftsmen.AsNoTracking().Include(c => c.Cities).SingleAsync(c => c.Id == craftsmanId);
        if (craftsman.Cities.Count == 0 || craftsman.CitySearch == search || craftsman.Cities.Any(c => c.Search == search))
            return;
        if (await db.Cities.AnyAsync(c => c.Search == search))
            throw new AppException(StatusCodes.Status409Conflict,
                $"Majstor ne radi u mestu {city.Trim()}. Radi u: {string.Join(", ", craftsman.Cities.Select(c => c.Name).Prepend(craftsman.City).Distinct())}.", "city");
    }

    /// <summary>Za posao bez usluge i termina proverava samo da li majstor prima zahteve i dolazi na tu adresu.</summary>
    public async Task EnsureReachableAsync(int craftsmanId, string? city, int? placeId)
    {
        if (!await db.Craftsmen.AnyAsync(c => c.Id == craftsmanId && c.IsActive && c.User.BlockedAtUtc == null))
            throw AppException.NotFound("Majstor nije pronađen.");
        await EnsureWorksInAsync(craftsmanId, city);
        await LoadAsync(craftsmanId, clock.Now, placeId);
    }

    public static Estimate Estimate(CraftsmanService service, decimal? quantity)
    {
        if (service.Unit is not null && quantity is null or <= 0)
            throw AppException.BadRequest("Unesite količinu veću od nule.");
        var estimate = WorkPlanner.Calculate(service, quantity ?? 0);
        if (estimate.Minutes > WorkPlanner.MaxMinutes)
            throw AppException.BadRequest(
                $"Za toliki posao treba više od {WorkPlanner.MaxMinutes / 60} sati rada. Podelite ga na manje delove.");
        return estimate;
    }

    /// <summary>Raspored za zahtev klijenta: mora početi u radno vreme i biti slobodan.</summary>
    public async Task<List<Block>> PlanAsync(CraftsmanService service, DateTime start, int minutes, int? placeId)
    {
        EnsureFuture(start);
        var schedule = await LoadAsync(service.CraftsmanId, start.Date, placeId);
        if (schedule.TimeOff.Any(o => o.Start <= start && o.End > start)) throw Busy();
        var plan = WorkPlanner.Plan(start, minutes, service.CanSplit, schedule.Hours, schedule.TimeOff)
            ?? throw AppException.BadRequest("Izabrani termin je van radnog vremena majstora.");
        return EnsureFits(schedule, plan);
    }

    /// <summary>
    /// Raspored za predlog majstora. On sme da ponudi termin i van svog radnog vremena;
    /// takav posao mora da se završi istog dana.
    /// </summary>
    public async Task<List<Block>> PlanProposalAsync(int craftsmanId, bool canSplit, DateTime start, int minutes,
        int? placeId, bool ignoreTravel)
    {
        EnsureFuture(start);
        var schedule = await LoadAsync(craftsmanId, start.Date, placeId, ignoreTravel);
        if (schedule.TimeOff.Any(o => o.Start <= start && o.End > start)) throw Busy();
        var plan = canSplit ? WorkPlanner.Plan(start, minutes, true, schedule.Hours, schedule.TimeOff) : null;
        if (plan is null)
        {
            var end = start.AddMinutes(minutes);
            if (end > start.Date.AddDays(1))
                throw AppException.BadRequest("Posao koji traje više dana mora da počne u vaše radno vreme, bar sat pre kraja dana.");
            plan = [new Block(start, end)];
        }
        return EnsureFits(schedule, plan);
    }

    /// <summary>Ponovna provera već napravljenog rasporeda, neposredno pre potvrde.</summary>
    public async Task EnsureFreeAsync(int craftsmanId, IReadOnlyList<Block> plan, int? placeId, bool ignoreTravel)
    {
        EnsureFuture(plan[0].Start);
        EnsureFits(await LoadAsync(craftsmanId, plan[0].Start.Date, placeId, ignoreTravel), plan);
    }

    private static T EnsureFits<T>(Schedule schedule, T plan) where T : IReadOnlyCollection<Block> => schedule.Check(plan) switch
    {
        Fit.Free => plan,
        Fit.CannotArrive => throw new AppException(StatusCodes.Status409Conflict,
            "Prema proceni puta, majstor ne bi stigao na vreme sa jednog posla na drugi.", "travel"),
        _ => throw Busy()
    };

    private void EnsureFuture(DateTime start)
    {
        if (start <= clock.Now)
            throw AppException.BadRequest("Termin mora biti u budućnosti.");
    }

    private static AppException Busy() => AppException.Conflict("Majstor je zauzet u tom terminu.");

    private async Task<Schedule> LoadAsync(int craftsmanId, DateTime from, int? placeId, bool ignoreTravel = false)
    {
        var craftsman = await db.Craftsmen.AsNoTracking().Include(c => c.BasePlace).SingleAsync(c => c.Id == craftsmanId);
        var hours = await db.WorkingHours.AsNoTracking().Where(w => w.CraftsmanId == craftsmanId).ToListAsync();
        var timeOff = await db.TimeOffs.Where(t => t.CraftsmanId == craftsmanId && t.EndsAt > from)
            .Select(t => new Block(t.StartsAt, t.EndsAt)).ToListAsync();
        var booked = await db.WorkSegments.AsNoTracking()
            .Where(s => s.BookingRequest.CraftsmanId == craftsmanId && s.BookingRequest.Status == RequestStatus.Approved
                && !s.IsProposed && s.EndsAt > from)
            .Select(s => new { s.StartsAt, s.EndsAt, s.BookingRequest.Place }).ToListAsync();
        if (ignoreTravel)
            return new Schedule(hours, timeOff, booked.Select(b => new Job(b.StartsAt, b.EndsAt, default, default)).ToList());

        var place = placeId is null ? null : await db.Places.AsNoTracking().SingleOrDefaultAsync(p => p.Id == placeId)
            ?? throw AppException.BadRequest("Proverite adresu ponovo.");
        var legs = new Dictionary<(int From, int To), Leg>();
        if (place is not null)
        {
            var others = booked.Select(b => b.Place).Append(craftsman.BasePlace).OfType<Place>().DistinctBy(p => p.Id).ToList();
            legs = await travel.GetLegsAsync([place, .. others],
                others.SelectMany(o => new[] { (o.Id, place.Id), (place.Id, o.Id) }));

            if (craftsman is { BasePlaceId: { } baseId, MaxDistanceKm: { } max }
                && legs.TryGetValue((baseId, place.Id), out var fromBase) && fromBase.Km > max)
                throw new AppException(StatusCodes.Status409Conflict,
                    $"Majstor dolazi do {max} km, a ova adresa je udaljena oko {fromBase.Km:0} km.", "too-far");
        }

        TimeSpan Between(int? a, int? b)
        {
            if (a is null || b is null) return TimeSpan.FromMinutes(travelOptions.DefaultMinutes);
            if (a == b) return TimeSpan.Zero;
            return TimeSpan.FromMinutes(legs[(a.Value, b.Value)].Minutes + craftsman.TravelBufferMinutes);
        }
        return new Schedule(hours, timeOff, booked.Select(b => new Job(b.StartsAt, b.EndsAt,
            Between(b.Place?.Id, place?.Id), Between(place?.Id, b.Place?.Id))).ToList());
    }
}
