using System.Linq.Expressions;
using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

/// <summary>
/// Životni ciklus zahteva:
/// Pending -> InDiscussion -> Approved -> Completed, uz Rejected i Cancelled kao krajnja stanja.
/// Samo odobren zahtev zauzima kalendar.
/// </summary>
public class BookingService(AppDbContext db, AvailabilityService availability, RouteService routes, LocalClock clock,
    PhotoStorage storage)
{
    private const int MaxPhotos = 6;

    public async Task<BookingRequestDto> CreateAsync(int userId, CreateRequestDto dto)
    {
        var service = await availability.GetServiceAsync(dto.CraftsmanId, dto.ServiceId);
        var estimate = AvailabilityService.Estimate(service, dto.Quantity);
        await availability.EnsureWorksInAsync(dto.CraftsmanId, dto.City);
        await EnsurePlaceMatchesAsync(dto.PlaceId, dto.Address, dto.City);
        var plan = await availability.PlanAsync(service, clock.ToLocal(dto.StartsAt), estimate.Minutes, dto.PlaceId);

        var request = new BookingRequest
        {
            ClientId = userId, CraftsmanId = dto.CraftsmanId, ServiceId = service.Id,
            StartsAt = plan[0].Start, EndsAt = plan[^1].End, Segments = ToSegments(plan, proposed: false),
            Quantity = service.Unit is null ? null : dto.Quantity, Unit = service.Unit, EstimatedPrice = estimate.Price,
            PlaceId = dto.PlaceId,
            Address = FullAddress(dto.Address, dto.City),
            Description = dto.Description.Trim(),
            CreatedAtUtc = clock.UtcNow
        };
        db.Requests.Add(request);
        await db.SaveChangesAsync();
        return await GetAsync(userId, request.Id);
    }

    /// <summary>
    /// Posao kog nema u ponudi. Cena i trajanje nisu poznati, pa ga majstor ne odobrava odmah,
    /// nego šalje ponudu koju klijent prihvata.
    /// </summary>
    public async Task<BookingRequestDto> CreateCustomAsync(int userId, CreateCustomRequestDto dto)
    {
        var today = DateOnly.FromDateTime(clock.Now);
        if (dto.PreferredDate < today || dto.PreferredDate > today.AddYears(1))
            throw AppException.BadRequest("Željeni dan mora biti od danas do godinu dana unapred.");
        await EnsurePlaceMatchesAsync(dto.PlaceId, dto.Address, dto.City);
        await availability.EnsureReachableAsync(dto.CraftsmanId, dto.City, dto.PlaceId);

        var day = dto.PreferredDate.ToDateTime(TimeOnly.MinValue);
        var request = new BookingRequest
        {
            ClientId = userId, CraftsmanId = dto.CraftsmanId, CustomTitle = dto.Title.Trim(),
            StartsAt = day, EndsAt = day, PlaceId = dto.PlaceId,
            Address = FullAddress(dto.Address, dto.City), Description = dto.Description.Trim(),
            CreatedAtUtc = clock.UtcNow
        };
        db.Requests.Add(request);
        await db.SaveChangesAsync();
        return await GetAsync(userId, request.Id);
    }

    private async Task EnsurePlaceMatchesAsync(int? placeId, string address, string? city)
    {
        if (placeId is null) return;
        // Mesto mora da odgovara baš ovoj adresi, inače bi se put računao do pogrešnog mesta.
        var key = GeocodingService.Key(address, city ?? "");
        if (!await db.Places.AnyAsync(p => p.Id == placeId && p.Query == key))
            throw AppException.BadRequest("Adresa je promenjena. Proverite je ponovo.");
    }

    private static string FullAddress(string address, string? city) =>
        string.IsNullOrWhiteSpace(city) ? address.Trim() : $"{address.Trim()}, {city.Trim()}";

    public Task<List<BookingRequestDto>> ListAsync(int userId, RequestStatus? status) =>
        db.Requests.Where(IsParticipant(userId))
            .Where(r => status == null || r.Status == status)
            .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
            .Select(ToDto(userId)).ToListAsync();

    public async Task<BookingRequestDto> GetAsync(int userId, int id) =>
        await db.Requests.Where(IsParticipant(userId)).Where(r => r.Id == id)
            .Select(ToDto(userId)).SingleOrDefaultAsync()
        ?? throw NotFound();

    public async Task<CalendarDto> GetCalendarAsync(int userId, DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber > 92)
            throw AppException.BadRequest("Period mora biti ispravan i najviše tri meseca.");
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MinValue).AddDays(1);

        var c = await db.Craftsmen.AsNoTracking().Include(x => x.WorkingHours).SingleOrDefaultAsync(x => x.UserId == userId)
            ?? throw AppException.NotFound("Profil majstora nije pronađen.");
        var timeOffs = await db.TimeOffs.AsNoTracking()
            .Where(t => t.CraftsmanId == c.Id && t.StartsAt < end && t.EndsAt > start)
            .OrderBy(t => t.StartsAt).ToListAsync();
        var requests = await db.Requests
            .Where(r => r.CraftsmanId == c.Id && r.Segments.Any(s => !s.IsProposed && s.StartsAt < end && s.EndsAt > start)
                && r.Status != RequestStatus.Rejected && r.Status != RequestStatus.Cancelled)
            .OrderBy(r => r.StartsAt).Select(ToDto(userId)).ToListAsync();

        var (drives, days) = await routes.GetCalendarAsync(c.Id, start, end);
        return new CalendarDto(CraftsmanProfileService.ToDto(c.WorkingHours),
            timeOffs.Select(CraftsmanProfileService.ToDto).ToList(), requests, drives, days);
    }

    // ---------- akcije majstora ----------

    public async Task<BookingRequestDto> ApproveAsync(int userId, int id, bool ignoreTravel)
    {
        var r = await LoadAsCraftsmanAsync(userId, id);
        EnsureOpen(r);
        if (r.ProposedStartsAt is not null)
            throw AppException.Conflict("Predložili ste drugi termin; sada klijent treba da ga prihvati.");
        if (r.Segments.Count == 0)
            throw AppException.Conflict("Ovaj posao nema termin. Pošaljite klijentu ponudu sa terminom i trajanjem.");
        r.IgnoreTravel = ignoreTravel;
        await ConfirmAsync(r);
        return await SaveAsync(userId, r);
    }

    public async Task<BookingRequestDto> RejectAsync(int userId, int id, string? reason)
    {
        var r = await LoadAsCraftsmanAsync(userId, id);
        EnsureOpen(r);
        Close(r, RequestStatus.Rejected, reason);
        return await SaveAsync(userId, r);
    }

    public async Task<BookingRequestDto> ProposeTimeAsync(int userId, int id, ProposeTimeDto dto)
    {
        var r = await LoadAsCraftsmanAsync(userId, id);
        EnsureOpen(r);
        var start = clock.ToLocal(dto.StartsAt);
        var minutes = dto.DurationMinutes
            ?? (int)r.Segments.Where(s => !s.IsProposed).Sum(s => (s.EndsAt - s.StartsAt).TotalMinutes);
        if (minutes == 0)
            throw AppException.BadRequest("Unesite koliko će posao trajati.");
        // Posao van ponude sme da se nastavi sledećeg radnog dana.
        var plan = await availability.PlanProposalAsync(r.CraftsmanId, r.Service?.CanSplit ?? true, start, minutes, r.PlaceId, dto.IgnoreTravel);
        r.IgnoreTravel = dto.IgnoreTravel;

        ClearProposal(r);
        r.ProposedStartsAt = plan[0].Start;
        r.ProposedEndsAt = plan[^1].End;
        r.ProposedPrice = dto.Price;
        r.Segments.AddRange(ToSegments(plan, proposed: true));
        r.Status = RequestStatus.InDiscussion;
        if (!string.IsNullOrWhiteSpace(dto.Message))
            AddMessage(r, userId, dto.Message);
        return await SaveAsync(userId, r);
    }

    public async Task<BookingRequestDto> CompleteAsync(int userId, int id)
    {
        var r = await LoadAsCraftsmanAsync(userId, id);
        if (r.Status != RequestStatus.Approved)
            throw AppException.Conflict("Samo odobren posao može da se završi.");
        if (r.StartsAt > clock.Now)
            throw AppException.Conflict("Posao još nije počeo.");
        r.Status = RequestStatus.Completed;
        return await SaveAsync(userId, r);
    }

    // ---------- akcije klijenta ----------

    public async Task<BookingRequestDto> AcceptProposalAsync(int userId, int id)
    {
        var r = await LoadAsClientAsync(userId, id);
        EnsureOpen(r);
        if (r.ProposedStartsAt is null || r.ProposedEndsAt is null)
            throw AppException.Conflict("Majstor nije predložio drugi termin.");
        r.StartsAt = r.ProposedStartsAt.Value;
        r.EndsAt = r.ProposedEndsAt.Value;
        if (r.ProposedPrice is not null)
        {
            r.EstimatedPrice = r.ProposedPrice;
            r.IsPriceAgreed = true;
        }
        // Predloženi raspored postaje važeći.
        r.Segments.RemoveAll(s => !s.IsProposed);
        r.Segments.ForEach(s => s.IsProposed = false);
        await ConfirmAsync(r);
        return await SaveAsync(userId, r);
    }

    /// <summary>Klijent odbija predloženi termin, a razgovor ostaje otvoren.</summary>
    public async Task<BookingRequestDto> DeclineProposalAsync(int userId, int id)
    {
        var r = await LoadAsClientAsync(userId, id);
        EnsureOpen(r);
        if (r.ProposedStartsAt is null)
            throw AppException.Conflict("Majstor nije predložio drugi termin.");
        ClearProposal(r);
        return await SaveAsync(userId, r);
    }

    // ---------- zajedničko ----------

    public async Task<BookingRequestDto> CancelAsync(int userId, int id, string? reason)
    {
        var r = await LoadAsync(userId, id);
        var isClient = r.ClientId == userId;
        if (!isClient && r.Status != RequestStatus.Approved)
            throw AppException.Conflict("Majstor može da otkaže samo odobren termin; otvoren zahtev se odbija.");
        if (r.Status != RequestStatus.Approved)
            EnsureOpen(r);
        else if (r.StartsAt <= clock.Now)
            throw AppException.Conflict("Termin je već počeo i ne može se otkazati.");
        Close(r, RequestStatus.Cancelled, reason);
        return await SaveAsync(userId, r);
    }

    public async Task<List<MessageDto>> GetMessagesAsync(int userId, int id, int afterId)
    {
        if (!await db.Requests.Where(IsParticipant(userId)).AnyAsync(r => r.Id == id))
            throw NotFound();

        var messages = await db.Messages.AsNoTracking()
            .Where(m => m.BookingRequestId == id && m.Id > afterId).OrderBy(m => m.Id)
            .Select(m => new MessageDto(m.Id, m.SenderId, m.Sender.FullName, m.Text, m.SentAtUtc, m.ReadAtUtc))
            .ToListAsync();

        // Označava kao pročitano samo ono što je stvarno vraćeno.
        if (messages.Count > 0)
        {
            var lastId = messages[^1].Id;
            var now = clock.UtcNow;
            await db.Messages
                .Where(m => m.BookingRequestId == id && m.Id <= lastId && m.SenderId != userId && m.ReadAtUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReadAtUtc, now));
        }
        return messages;
    }

    public async Task<MessageDto> SendMessageAsync(int userId, int id, string text)
    {
        var r = await LoadAsync(userId, id);
        if (r.Status is RequestStatus.Rejected or RequestStatus.Cancelled or RequestStatus.Completed)
            throw AppException.Conflict("Zahtev je zatvoren, pa se poruke više ne mogu slati.");

        // Prva poruka majstora otvara razgovor.
        if (r.Status == RequestStatus.Pending && r.ClientId != userId)
        {
            r.Status = RequestStatus.InDiscussion;
            r.Version = Guid.NewGuid();
        }
        var m = AddMessage(r, userId, text);
        await db.SaveChangesAsync();
        var sender = await db.Users.Where(u => u.Id == userId).Select(u => u.FullName).SingleAsync();
        return new MessageDto(m.Id, userId, sender, m.Text, m.SentAtUtc, null);
    }

    // ---------- slike uz zahtev ----------

    public async Task<RequestPhotoDto> AddPhotoAsync(int userId, int id, IFormFile file)
    {
        var r = await LoadAsClientAsync(userId, id);
        EnsurePhotosEditable(r);
        if (await db.RequestPhotos.CountAsync(p => p.BookingRequestId == id) >= MaxPhotos)
            throw AppException.Conflict($"Uz zahtev može najviše {MaxPhotos} slika.");
        var photo = new RequestPhoto { BookingRequestId = id, File = await storage.SaveAsync(file, isPrivate: true) };
        db.RequestPhotos.Add(photo);
        await db.SaveChangesAsync();
        return new RequestPhotoDto(photo.Id);
    }

    public async Task DeletePhotoAsync(int userId, int id, int photoId)
    {
        var r = await LoadAsClientAsync(userId, id);
        EnsurePhotosEditable(r);
        var photo = await FindPhotoAsync(id, photoId);
        db.RequestPhotos.Remove(photo);
        await db.SaveChangesAsync();
        storage.Delete(photo.File, isPrivate: true);
    }

    /// <summary>Putanja i vrsta slike, samo za klijenta i majstora iz zahteva.</summary>
    public async Task<(string Path, string ContentType)> GetPhotoAsync(int userId, int id, int photoId)
    {
        if (!await db.Requests.Where(IsParticipant(userId)).AnyAsync(r => r.Id == id))
            throw NotFound();
        var photo = await FindPhotoAsync(id, photoId);
        var path = Path.Combine(storage.PrivateRoot, photo.File);
        return File.Exists(path) ? (path, PhotoStorage.ContentType(photo.File)) : throw AppException.NotFound("Slika nije pronađena.");
    }

    private async Task<RequestPhoto> FindPhotoAsync(int id, int photoId) =>
        await db.RequestPhotos.SingleOrDefaultAsync(p => p.Id == photoId && p.BookingRequestId == id)
        ?? throw AppException.NotFound("Slika nije pronađena.");

    private static void EnsurePhotosEditable(BookingRequest r)
    {
        if (r.Status is RequestStatus.Rejected or RequestStatus.Cancelled or RequestStatus.Completed)
            throw AppException.Conflict("Zahtev je zatvoren, pa se slike više ne mogu menjati.");
    }

    // ---------- pomoćne metode ----------

    private async Task ConfirmAsync(BookingRequest r)
    {
        await availability.EnsureFreeAsync(r.CraftsmanId, r.Segments.Where(s => !s.IsProposed)
            .OrderBy(s => s.StartsAt).Select(s => new Block(s.StartsAt, s.EndsAt)).ToList(), r.PlaceId, r.IgnoreTravel);
        r.Status = RequestStatus.Approved;
        r.ProposedStartsAt = r.ProposedEndsAt = null;
        r.ProposedPrice = null;
        r.Craftsman.CalendarVersion = Guid.NewGuid();
    }

    public static void Close(BookingRequest r, RequestStatus status, string? reason)
    {
        r.Status = status;
        r.StatusReason = reason;
        ClearProposal(r);
    }

    private static void ClearProposal(BookingRequest r)
    {
        r.ProposedStartsAt = r.ProposedEndsAt = null;
        r.ProposedPrice = null;
        r.Segments.RemoveAll(s => s.IsProposed);
    }

    private static List<WorkSegment> ToSegments(IEnumerable<Block> plan, bool proposed) =>
        plan.Select(b => new WorkSegment { StartsAt = b.Start, EndsAt = b.End, IsProposed = proposed }).ToList();

    private Message AddMessage(BookingRequest r, int senderId, string text)
    {
        var m = new Message { SenderId = senderId, Text = text.Trim(), SentAtUtc = clock.UtcNow };
        r.Messages.Add(m);
        return m;
    }

    private static void EnsureOpen(BookingRequest r)
    {
        if (r.Status is not (RequestStatus.Pending or RequestStatus.InDiscussion))
            throw AppException.Conflict("Zahtev je već obrađen.");
    }

    private async Task<BookingRequestDto> SaveAsync(int userId, BookingRequest r)
    {
        r.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
        return await GetAsync(userId, r.Id);
    }

    private async Task<BookingRequest> LoadAsync(int userId, int id) =>
        await db.Requests.Include(r => r.Craftsman).Include(r => r.Service).Include(r => r.Segments)
            .Where(IsParticipant(userId)).SingleOrDefaultAsync(r => r.Id == id)
        ?? throw NotFound();

    private async Task<BookingRequest> LoadAsCraftsmanAsync(int userId, int id)
    {
        var r = await LoadAsync(userId, id);
        return r.Craftsman.UserId == userId ? r : throw NotFound();
    }

    private async Task<BookingRequest> LoadAsClientAsync(int userId, int id)
    {
        var r = await LoadAsync(userId, id);
        return r.ClientId == userId ? r : throw NotFound();
    }

    /// <summary>Tuđi zahtev se ponaša kao da ne postoji.</summary>
    private static Expression<Func<BookingRequest, bool>> IsParticipant(int userId) =>
        r => r.ClientId == userId || r.Craftsman.UserId == userId;

    private static AppException NotFound() => AppException.NotFound("Zahtev nije pronađen.");

    /// <summary>Telefoni se otkrivaju tek kada je termin odobren.</summary>
    private static Expression<Func<BookingRequest, BookingRequestDto>> ToDto(int userId) => r => new BookingRequestDto(
        r.Id, r.Status, r.StatusReason,
        r.CraftsmanId, r.Craftsman.User.FullName,
        r.Status == RequestStatus.Approved || r.Status == RequestStatus.Completed ? r.Craftsman.User.Phone : null,
        r.ClientId, r.Client.FullName,
        r.Status == RequestStatus.Approved || r.Status == RequestStatus.Completed ? r.Client.Phone : null,
        r.ServiceId, r.Service!.Name ?? r.CustomTitle!, r.ServiceId == null,
        r.StartsAt, r.EndsAt, r.ProposedStartsAt, r.ProposedEndsAt, r.ProposedPrice,
        r.Address, r.Description, r.Quantity, r.Unit, r.EstimatedPrice, r.IsPriceAgreed,
        r.Segments.Where(s => !s.IsProposed).OrderBy(s => s.StartsAt).Select(s => new SegmentDto(s.StartsAt, s.EndsAt)).ToList(),
        r.Segments.Where(s => s.IsProposed).OrderBy(s => s.StartsAt).Select(s => new SegmentDto(s.StartsAt, s.EndsAt)).ToList(),
        r.Review == null ? null : new ReviewDto(r.Review.Rating, r.Review.Comment, r.Review.CreatedAtUtc, r.Review.Reply), r.IsReviewRemoved,
        r.Photos.OrderBy(p => p.Id).Select(p => p.Id).ToList(),
        r.CreatedAtUtc,
        r.Messages.Count(m => m.SenderId != userId && m.ReadAtUtc == null));
}
