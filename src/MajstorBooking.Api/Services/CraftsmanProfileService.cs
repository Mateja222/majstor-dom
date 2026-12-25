using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

public class CraftsmanProfileService(AppDbContext db, LocalClock clock, PhotoStorage storage)
{
    private const int MaxPhotos = 20;

    public async Task<PagedDto<CraftsmanListItemDto>> SearchAsync(int? professionId, string? city, bool byRating, int page, int pageSize)
    {
        var query = db.Craftsmen.AsNoTracking().Where(c => c.IsActive && c.User.BlockedAtUtc == null);
        if (professionId is not null)
            query = query.Where(c => c.ProfessionId == professionId);
        if (!string.IsNullOrWhiteSpace(city))
        {
            var search = Helpers.ToSearchText(city);
            query = query.Where(c => c.CitySearch == search || c.Cities.Any(x => x.Search == search));
        }

        var total = await query.CountAsync();
        var ordered = byRating
            ? query.OrderByDescending(c => c.Reviews.Average(r => (double?)r.Rating) ?? 0).ThenByDescending(c => c.Reviews.Count)
                .ThenBy(c => c.User.FullName)
            : query.OrderBy(c => c.User.FullName);
        var items = await ordered.ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CraftsmanListItemDto(c.Id, c.User.FullName, c.Profession.Name, c.City, c.YearsOfExperience,
                c.Bio, c.AvatarFile == null ? null : PhotoStorage.UrlPrefix + c.AvatarFile,
                c.Services.Where(s => s.IsActive).OrderBy(s => s.Id).Select(s => s.Name).Take(3).ToList(),
                c.Cities.OrderBy(x => x.Id).Select(x => x.Name).ToList(),
                c.Reviews.Average(r => (double?)r.Rating), c.Reviews.Count, c.IsVerified))
            .ToListAsync();
        return new PagedDto<CraftsmanListItemDto>(items, total, page, pageSize);
    }

    public Task<CraftsmanDetailsDto> GetPublicAsync(int craftsmanId) =>
        GetDetailsAsync(db.Craftsmen.Where(c => c.Id == craftsmanId && c.IsActive && c.User.BlockedAtUtc == null));

    public Task<CraftsmanDetailsDto> GetMineAsync(int userId) =>
        GetDetailsAsync(db.Craftsmen.Where(c => c.UserId == userId));

    public async Task<CraftsmanDetailsDto> UpdateAsync(int userId, UpdateCraftsmanDto dto)
    {
        if (!await db.Professions.AnyAsync(p => p.Id == dto.ProfessionId))
            throw AppException.BadRequest("Izabrana profesija ne postoji.");

        var c = await GetOwnAsync(userId, q => q.Include(x => x.User));
        c.User.FullName = dto.FullName.Trim();
        c.User.Phone = dto.Phone.Trim();
        c.ProfessionId = dto.ProfessionId;
        c.City = dto.City.Trim();
        c.CitySearch = Helpers.ToSearchText(dto.City);
        c.Bio = dto.Bio;
        c.YearsOfExperience = dto.YearsOfExperience;
        c.ServiceArea = dto.ServiceArea;
        c.Warranty = dto.Warranty;
        c.IsActive = dto.IsActive;
        await db.SaveChangesAsync();
        return await GetMineAsync(userId);
    }

    /// <summary>Gradovi u kojima ima aktivnih majstora, bilo da su odande ili samo rade tamo.</summary>
    public async Task<List<CityDto>> GetActiveCitiesAsync()
    {
        var craftsmen = await db.Craftsmen.AsNoTracking().Where(c => c.IsActive && c.User.BlockedAtUtc == null)
            .Select(c => new { c.City, c.CitySearch, Cities = c.Cities.Select(x => new { x.Name, x.Search }).ToList() }).ToListAsync();
        return craftsmen
            .SelectMany(c => c.Cities.Select(x => (x.Name, x.Search)).Append((Name: c.City, Search: c.CitySearch)).DistinctBy(x => x.Search))
            .GroupBy(x => x.Search).OrderBy(g => g.Key)
            .Select(g => new CityDto(g.Min(x => x.Name)!, g.Count())).ToList();
    }

    public async Task<List<CityOptionDto>> SetCitiesAsync(int userId, List<int> cityIds)
    {
        var ids = cityIds.Distinct().ToList();
        var cities = await db.Cities.Where(c => ids.Contains(c.Id)).OrderBy(c => c.Search).ToListAsync();
        if (cities.Count != ids.Count)
            throw AppException.BadRequest("Neki od izabranih gradova ne postoji na spisku.");
        var craftsman = await GetOwnAsync(userId, q => q.Include(x => x.Cities));
        craftsman.Cities.Clear();
        craftsman.Cities.AddRange(cities);
        await db.SaveChangesAsync();
        return cities.Select(c => new CityOptionDto(c.Id, c.Name)).ToList();
    }

    public async Task<ServiceDto> AddServiceAsync(int userId, SaveServiceDto dto)
    {
        var c = await GetOwnAsync(userId);
        var s = new CraftsmanService { CraftsmanId = c.Id, Name = "" };
        Apply(s, dto);
        db.Services.Add(s);
        await db.SaveChangesAsync();
        return ToDto(s);
    }

    /// <summary>Izmena važi za nove zahteve; termini postojećih zahteva ostaju isti.</summary>
    public async Task<ServiceDto> UpdateServiceAsync(int userId, int serviceId, SaveServiceDto dto)
    {
        var s = await GetOwnServiceAsync(userId, serviceId);
        Apply(s, dto);
        await db.SaveChangesAsync();
        return ToDto(s);
    }

    /// <summary>Usluga se samo sakriva, jer stari zahtevi i dalje pokazuju na nju.</summary>
    public async Task DeleteServiceAsync(int userId, int serviceId)
    {
        var s = await GetOwnServiceAsync(userId, serviceId);
        s.IsActive = false;
        await db.SaveChangesAsync();
    }

    public async Task<AvatarDto> SetAvatarAsync(int userId, IFormFile file)
    {
        var c = await GetOwnAsync(userId);
        var old = c.AvatarFile;
        c.AvatarFile = await storage.SaveAsync(file);
        await db.SaveChangesAsync();
        storage.Delete(old);
        return new AvatarDto(PhotoStorage.UrlPrefix + c.AvatarFile);
    }

    public async Task DeleteAvatarAsync(int userId)
    {
        var c = await GetOwnAsync(userId);
        var old = c.AvatarFile;
        c.AvatarFile = null;
        await db.SaveChangesAsync();
        storage.Delete(old);
    }

    public async Task<PhotoDto> AddPhotoAsync(int userId, IFormFile file)
    {
        var c = await GetOwnAsync(userId);
        if (await db.WorkPhotos.CountAsync(p => p.CraftsmanId == c.Id) >= MaxPhotos)
            throw AppException.Conflict($"Možete imati najviše {MaxPhotos} slika. Obrišite neku stariju.");
        var photo = new WorkPhoto { CraftsmanId = c.Id, File = await storage.SaveAsync(file) };
        db.WorkPhotos.Add(photo);
        await db.SaveChangesAsync();
        return ToDto(photo);
    }

    public async Task<PhotoDto> SetCaptionAsync(int userId, int photoId, string? caption)
    {
        var photo = await GetOwnPhotoAsync(userId, photoId);
        photo.Caption = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim();
        await db.SaveChangesAsync();
        return ToDto(photo);
    }

    public async Task DeletePhotoAsync(int userId, int photoId)
    {
        var photo = await GetOwnPhotoAsync(userId, photoId);
        db.WorkPhotos.Remove(photo);
        await db.SaveChangesAsync();
        storage.Delete(photo.File);
    }

    /// <summary>Zamenjuje celu nedelju. Već odobreni termini ostaju da važe.</summary>
    public async Task<List<WorkingHoursDto>> SetWorkingHoursAsync(int userId, List<WorkingHoursDto> dto)
    {
        foreach (var day in dto.GroupBy(h => h.Day))
        {
            if (!Enum.IsDefined(day.Key))
                throw AppException.BadRequest("Nepoznat dan u nedelji.");
            var sorted = day.OrderBy(h => h.Start).ToList();
            if (sorted.Any(h => h.Start >= h.End))
                throw AppException.BadRequest("Početak radnog vremena mora biti pre kraja.");
            if (sorted.Zip(sorted.Skip(1)).Any(p => p.First.End > p.Second.Start))
                throw AppException.BadRequest("Intervali radnog vremena istog dana se preklapaju.");
        }

        var c = await GetOwnAsync(userId, q => q.Include(x => x.WorkingHours));
        c.WorkingHours.Clear();
        c.WorkingHours.AddRange(dto.Select(h => new WorkingHours { Day = h.Day, Start = h.Start, End = h.End }));
        await db.SaveChangesAsync();
        return ToDto(c.WorkingHours);
    }

    public async Task<TimeOffDto> AddTimeOffAsync(int userId, CreateTimeOffDto dto)
    {
        var start = clock.ToLocal(dto.StartsAt);
        var end = clock.ToLocal(dto.EndsAt);
        if (start >= end)
            throw AppException.BadRequest("Početak odsustva mora biti pre kraja.");
        if (end <= clock.Now)
            throw AppException.BadRequest("Odsustvo je već prošlo.");

        var c = await GetOwnAsync(userId);
        if (await db.WorkSegments.AnyAsync(s => s.BookingRequest.CraftsmanId == c.Id
                && s.BookingRequest.Status == RequestStatus.Approved && !s.IsProposed
                && s.StartsAt < end && s.EndsAt > start))
            throw AppException.Conflict("U tom periodu imate odobren termin. Prvo ga otkažite.");

        var t = new TimeOff { CraftsmanId = c.Id, StartsAt = start, EndsAt = end, Reason = dto.Reason };
        db.TimeOffs.Add(t);
        c.CalendarVersion = Guid.NewGuid();
        await db.SaveChangesAsync();
        return ToDto(t);
    }

    public async Task DeleteTimeOffAsync(int userId, int id)
    {
        var c = await GetOwnAsync(userId);
        var t = await db.TimeOffs.SingleOrDefaultAsync(x => x.Id == id && x.CraftsmanId == c.Id)
            ?? throw AppException.NotFound("Odsustvo nije pronađeno.");
        db.TimeOffs.Remove(t);
        await db.SaveChangesAsync();
    }

    private async Task<CraftsmanProfile> GetOwnAsync(int userId,
        Func<IQueryable<CraftsmanProfile>, IQueryable<CraftsmanProfile>>? include = null)
    {
        IQueryable<CraftsmanProfile> q = db.Craftsmen;
        if (include is not null) q = include(q);
        return await q.SingleOrDefaultAsync(c => c.UserId == userId)
            ?? throw AppException.NotFound("Profil majstora nije pronađen.");
    }

    private async Task<CraftsmanService> GetOwnServiceAsync(int userId, int serviceId) =>
        await db.Services.SingleOrDefaultAsync(s => s.Id == serviceId && s.Craftsman.UserId == userId && s.IsActive)
        ?? throw AppException.NotFound("Usluga nije pronađena.");

    private async Task<WorkPhoto> GetOwnPhotoAsync(int userId, int photoId)
    {
        var c = await GetOwnAsync(userId);
        return await db.WorkPhotos.SingleOrDefaultAsync(p => p.Id == photoId && p.CraftsmanId == c.Id)
            ?? throw AppException.NotFound("Slika nije pronađena.");
    }

    private async Task<CraftsmanDetailsDto> GetDetailsAsync(IQueryable<CraftsmanProfile> query)
    {
        var c = await query.AsNoTracking().AsSplitQuery()
                .Include(x => x.User).Include(x => x.Profession)
                .Include(x => x.Services.Where(s => s.IsActive)).Include(x => x.WorkingHours)
                .Include(x => x.Photos).Include(x => x.Cities)
                .OrderBy(x => x.Id).FirstOrDefaultAsync()
            ?? throw AppException.NotFound("Majstor nije pronađen.");
        var completed = await db.Requests.CountAsync(r => r.CraftsmanId == c.Id && r.Status == RequestStatus.Completed);
        var ratings = await db.Reviews.Where(r => r.CraftsmanId == c.Id).GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() }).ToListAsync();
        // Broj ocena od 1 do 5, tim redom.
        var counts = Enumerable.Range(1, 5).Select(n => ratings.SingleOrDefault(r => r.Rating == n)?.Count ?? 0).ToList();
        double? average = ratings.Count == 0 ? null : ratings.Sum(r => (double)r.Rating * r.Count) / ratings.Sum(r => r.Count);
        return new CraftsmanDetailsDto(c.Id, c.User.FullName, c.ProfessionId, c.Profession.Name, c.City, c.Bio,
            c.YearsOfExperience, c.IsActive, c.IsVerified,
            c.ServiceArea, c.Warranty, c.AvatarFile is null ? null : PhotoStorage.UrlPrefix + c.AvatarFile,
            c.User.CreatedAtUtc, completed,
            c.Cities.OrderBy(x => x.Search).Select(x => new CityOptionDto(x.Id, x.Name)).ToList(), average, counts,
            c.Services.OrderBy(s => s.Id).Select(ToDto).ToList(), ToDto(c.WorkingHours),
            c.Photos.OrderByDescending(p => p.Id).Select(ToDto).ToList());
    }

    private static void Apply(CraftsmanService s, SaveServiceDto dto)
    {
        var perUnit = dto.Unit is not null;
        if (perUnit && !Enum.IsDefined(dto.Unit!.Value))
            throw AppException.BadRequest("Nepoznata jedinica mere.");
        if (perUnit && dto.MinutesPerUnit is null or <= 0 or > 6000)
            throw AppException.BadRequest("Unesite koliko minuta treba po jedinici mere.");
        // Priprema sme biti nula, a posao koji ne može da se deli mora stati u jedan dan.
        var (min, max) = (perUnit ? 0 : 15, dto.CanSplit && !perUnit ? WorkPlanner.MaxMinutes : 720);
        if (dto.DurationMinutes < min || dto.DurationMinutes > max)
            throw AppException.BadRequest(perUnit
                ? "Priprema može trajati najviše 12 sati."
                : $"Trajanje mora biti između 15 minuta i {max / 60} sati.");

        s.Unit = dto.Unit;
        s.PricePerUnit = perUnit ? dto.PricePerUnit : null;
        s.MinutesPerUnit = perUnit ? dto.MinutesPerUnit : null;
        s.QuantityHint = perUnit && !string.IsNullOrWhiteSpace(dto.QuantityHint) ? dto.QuantityHint.Trim() : null;
        s.CanSplit = dto.CanSplit;
        s.Name = dto.Name.Trim();
        s.Description = dto.Description;
        s.DurationMinutes = dto.DurationMinutes;
        s.PriceFrom = dto.PriceFrom;
    }

    private static ServiceDto ToDto(CraftsmanService s) =>
        new(s.Id, s.Name, s.Description, s.DurationMinutes, s.PriceFrom,
            s.Unit, s.PricePerUnit, s.MinutesPerUnit, s.QuantityHint, s.CanSplit);

    private static PhotoDto ToDto(WorkPhoto p) => new(p.Id, PhotoStorage.UrlPrefix + p.File, p.Caption);

    public static TimeOffDto ToDto(TimeOff t) => new(t.Id, t.StartsAt, t.EndsAt, t.Reason);

    /// <summary>Nedelja počinje ponedeljkom.</summary>
    public static List<WorkingHoursDto> ToDto(IEnumerable<WorkingHours> hours) =>
        hours.OrderBy(h => ((int)h.Day + 6) % 7).ThenBy(h => h.Start)
            .Select(h => new WorkingHoursDto(h.Day, h.Start, h.End)).ToList();
}
