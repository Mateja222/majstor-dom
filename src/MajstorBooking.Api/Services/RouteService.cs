using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

/// <summary>Majstorov put: podešavanja, vožnje između poslova i linkovi za navigaciju.</summary>
public class RouteService(AppDbContext db, GeocodingService geocoding, TravelService travel)
{
    private record Stop(int RequestId, string ServiceName, string Address, Place? Place, DateTime StartsAt, DateTime EndsAt);

    public async Task<TravelSettingsDto> GetSettingsAsync(int userId) => ToDto(await GetOwnAsync(userId));

    public async Task<TravelSettingsDto> SaveSettingsAsync(int userId, SaveTravelSettingsDto dto)
    {
        var c = await GetOwnAsync(userId);
        var address = string.IsNullOrWhiteSpace(dto.BaseAddress) ? null : dto.BaseAddress.Trim();
        if (address is null && dto.MaxDistanceKm is not null)
            throw AppException.BadRequest("Za ograničenje daljine unesite adresu sa koje krećete.");

        var city = address is null ? null : string.IsNullOrWhiteSpace(dto.BaseCity) ? c.City : dto.BaseCity.Trim();

        c.BasePlaceId = address is null ? null : (await geocoding.FindAsync(address, city!)).Id;
        c.BaseAddress = address;
        c.BaseCity = city;
        c.MaxDistanceKm = dto.MaxDistanceKm;
        c.TravelBufferMinutes = dto.BufferMinutes;
        await db.SaveChangesAsync();
        return ToDto(await GetOwnAsync(userId));
    }

    public async Task<RequestTravelDto> GetForRequestAsync(int userId, int requestId)
    {
        var r = await db.Requests.AsNoTracking().Include(x => x.Place)
                .Include(x => x.Segments.Where(s => !s.IsProposed)).Include(x => x.Craftsman).ThenInclude(c => c.BasePlace)
                .SingleOrDefaultAsync(x => x.Id == requestId && x.Craftsman.UserId == userId)
            ?? throw AppException.NotFound("Zahtev nije pronađen.");

        // Posao kroz više dana ima prethodnika prvog, a sledbenika poslednjeg dana.
        // Dok nema tačnog termina (posao van ponude), nema ni susednih poslova.
        var stops = r.Segments.Count == 0 ? [] : (await GetStopsAsync(r.CraftsmanId, r.StartsAt.Date, r.EndsAt.Date.AddDays(1)))
            .Where(s => s.RequestId != r.Id).ToList();
        var previous = stops.LastOrDefault(s => s.EndsAt <= r.StartsAt && s.EndsAt.Date == r.StartsAt.Date);
        var next = stops.FirstOrDefault(s => s.StartsAt >= r.EndsAt && s.StartsAt.Date == r.EndsAt.Date);

        var home = r.Craftsman.BasePlace;
        var legs = r.Place is null ? [] : await travel.GetLegsAsync(
            new[] { r.Place, home, previous?.Place, next?.Place }.OfType<Place>(),
            new[] { (home?.Id, r.PlaceId), (previous?.Place?.Id, r.PlaceId), (r.PlaceId, next?.Place?.Id) }
                .Where(p => p.Item1 is not null && p.Item2 is not null).Select(p => (p.Item1!.Value, p.Item2!.Value)));

        NeighbourDto? Neighbour(Stop? s, bool before)
        {
            if (s is null) return null;
            var leg = Find(legs, before ? s.Place?.Id : r.PlaceId, before ? r.PlaceId : s.Place?.Id);
            return new NeighbourDto(s.RequestId, s.ServiceName, s.Address, before ? s.EndsAt : s.StartsAt, leg?.Minutes, leg?.Km);
        }
        var fromHome = Find(legs, home?.Id, r.PlaceId);
        return new RequestTravelDto(
            r.Place is null ? null : new PlaceDto(r.Place.Id, r.Place.Label, r.Place.IsApproximate),
            fromHome?.Minutes, fromHome?.Km, Neighbour(previous, true), Neighbour(next, false),
            MapUrl(previous?.Address ?? HomeAddress(r.Craftsman), [r.Address]));
    }

    public async Task<(List<DriveDto> Drives, List<DayRouteDto> Routes)> GetCalendarAsync(int craftsmanId, DateTime from, DateTime to)
    {
        var c = await db.Craftsmen.AsNoTracking().Include(x => x.BasePlace).SingleAsync(x => x.Id == craftsmanId);
        var days = (await GetStopsAsync(craftsmanId, from, to)).GroupBy(s => DateOnly.FromDateTime(s.StartsAt)).ToList();

        // Pauza deli isti posao na dva dela; među njima nema vožnje.
        var moves = days.SelectMany(d => d.Zip(d.Skip(1))).Where(m => m.First.RequestId != m.Second.RequestId).ToList();
        var starts = c.BasePlace is null ? [] : days.Select(d => d.First()).Where(s => s.Place is not null).ToList();
        var legs = await travel.GetLegsAsync(
            moves.SelectMany(m => new[] { m.First.Place, m.Second.Place }).Concat(starts.Select(s => s.Place)).Append(c.BasePlace).OfType<Place>(),
            moves.Where(m => m.First.Place is not null && m.Second.Place is not null)
                .Select(m => (m.First.Place!.Id, m.Second.Place!.Id))
                .Concat(starts.Select(s => (c.BasePlaceId!.Value, s.Place!.Id))));

        var drives = moves.Select(m => (m, leg: Find(legs, m.First.Place?.Id, m.Second.Place?.Id)))
            .Where(x => x.leg is not null)
            .Select(x => new DriveDto(x.m.First.RequestId, x.m.Second.RequestId, x.m.First.EndsAt, x.leg!.Minutes, x.leg.Km)).ToList();

        var routes = days.Select(d =>
        {
            var stops = d.DistinctBy(s => s.RequestId).ToList();
            var home = Find(legs, c.BasePlaceId, d.First().Place?.Id);
            var today = drives.Where(x => DateOnly.FromDateTime(x.StartsAt) == d.Key).ToList();
            return new DayRouteDto(d.Key, stops.Count, today.Sum(x => x.Minutes) + (home?.Minutes ?? 0),
                Math.Round(today.Sum(x => x.Km) + (home?.Km ?? 0), 1), MapUrl(HomeAddress(c), stops.Select(s => s.Address).ToList()));
        }).ToList();
        return (drives, routes);
    }

    private async Task<List<Stop>> GetStopsAsync(int craftsmanId, DateTime from, DateTime to) =>
        await db.WorkSegments.AsNoTracking()
            .Where(s => s.BookingRequest.CraftsmanId == craftsmanId && !s.IsProposed && s.StartsAt < to && s.EndsAt > from
                && (s.BookingRequest.Status == RequestStatus.Approved || s.BookingRequest.Status == RequestStatus.Completed))
            .OrderBy(s => s.StartsAt)
            .Select(s => new Stop(s.BookingRequestId, s.BookingRequest.Service!.Name ?? s.BookingRequest.CustomTitle!, s.BookingRequest.Address,
                s.BookingRequest.Place, s.StartsAt, s.EndsAt))
            .ToListAsync();

    private static Leg? Find(Dictionary<(int From, int To), Leg> legs, int? from, int? to)
    {
        if (from is null || to is null) return null;
        return from == to ? new Leg(0, 0) : legs.GetValueOrDefault((from.Value, to.Value));
    }

    private static string? HomeAddress(CraftsmanProfile c) => c.BaseAddress is null ? null : $"{c.BaseAddress}, {c.BaseCity}";

    /// <summary>Običan link koji otvara Google mape; ne traži ključ. Bez polaska kreće od trenutne lokacije.</summary>
    private static string MapUrl(string? origin, IReadOnlyList<string> stops)
    {
        var url = $"https://www.google.com/maps/dir/?api=1&travelmode=driving&destination={Uri.EscapeDataString(stops[^1])}";
        if (origin is not null) url += $"&origin={Uri.EscapeDataString(origin)}";
        if (stops.Count > 1) url += $"&waypoints={Uri.EscapeDataString(string.Join('|', stops.SkipLast(1)))}";
        return url;
    }

    private async Task<CraftsmanProfile> GetOwnAsync(int userId) =>
        await db.Craftsmen.Include(c => c.BasePlace).SingleOrDefaultAsync(c => c.UserId == userId)
        ?? throw AppException.NotFound("Profil majstora nije pronađen.");

    private static TravelSettingsDto ToDto(CraftsmanProfile c) => new(c.BaseAddress, c.BaseCity ?? c.City,
        c.BasePlace is null ? null : new PlaceDto(c.BasePlace.Id, c.BasePlace.Label, c.BasePlace.IsApproximate),
        c.MaxDistanceKm, c.TravelBufferMinutes);
}
