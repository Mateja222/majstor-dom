using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

/// <summary>Poslovi administratora. Privatni razgovori i slike uz zahteve mu nisu dostupni.</summary>
public class AdminService(AppDbContext db, LocalClock clock)
{
    public async Task<AdminSummaryDto> GetSummaryAsync() => new(
        await db.Users.CountAsync(u => u.Role == UserRole.Client),
        await db.Users.CountAsync(u => u.Role == UserRole.Craftsman),
        await db.Users.CountAsync(u => u.BlockedAtUtc != null),
        await db.Requests.CountAsync(r => r.Status == RequestStatus.Pending || r.Status == RequestStatus.InDiscussion),
        await db.Requests.CountAsync(r => r.Status == RequestStatus.Approved),
        await db.Requests.CountAsync(r => r.Status == RequestStatus.Completed),
        await db.Reviews.CountAsync(),
        await db.Reviews.CountAsync(r => r.Reports.Any(p => !p.IsResolved)));

    // ---------- korisnici ----------

    public async Task<PagedDto<AdminUserDto>> ListUsersAsync(string? search, UserRole? role, bool blocked, int page, int pageSize)
    {
        var query = db.Users.AsNoTracking().Where(u => u.Role != UserRole.Admin);
        if (role is not null) query = query.Where(u => u.Role == role);
        if (blocked) query = query.Where(u => u.BlockedAtUtc != null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            // SQLite ne ume da poredi naša slova bez kvačica, pa se imena porede ovde.
            var text = Helpers.ToSearchText(search);
            var ids = (await query.Select(u => new { u.Id, u.FullName, u.Email, u.Phone }).ToListAsync())
                .Where(u => Helpers.ToSearchText(u.FullName).Contains(text) || u.Email.Contains(text) || u.Phone.Contains(text))
                .Select(u => u.Id).ToList();
            query = query.Where(u => ids.Contains(u.Id));
        }
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(u => u.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new AdminUserDto(u.Id, u.FullName, u.Email, u.Phone, u.Role, u.CreatedAtUtc, u.BlockedAtUtc, u.BlockReason,
                u.Craftsman == null ? null : u.Craftsman.Id,
                u.Craftsman == null ? null : u.Craftsman.Profession.Name,
                u.Craftsman == null ? null : u.Craftsman.City,
                u.Craftsman != null && u.Craftsman.IsVerified,
                db.Requests.Count(r => r.ClientId == u.Id || r.Craftsman.UserId == u.Id)))
            .ToListAsync();
        return new PagedDto<AdminUserDto>(items, total, page, pageSize);
    }

    /// <summary>Blokira nalog i otkazuje njegove otvorene i buduće poslove, da druga strana ne čeka uzalud.</summary>
    public async Task BlockAsync(int userId, string reason)
    {
        var user = await FindUserAsync(userId);
        if (user.BlockedAtUtc is not null)
            throw AppException.Conflict("Nalog je već blokiran.");
        user.BlockedAtUtc = clock.UtcNow;
        user.BlockReason = reason.Trim();

        var now = clock.Now;
        var requests = await db.Requests.Include(r => r.Segments)
            .Where(r => (r.ClientId == userId || r.Craftsman.UserId == userId)
                && (r.Status == RequestStatus.Pending || r.Status == RequestStatus.InDiscussion
                    || (r.Status == RequestStatus.Approved && r.StartsAt > now)))
            .ToListAsync();
        foreach (var r in requests)
        {
            BookingService.Close(r, RequestStatus.Cancelled,
                user.Role == UserRole.Client ? "Nalog klijenta je ugašen." : "Nalog majstora je ugašen.");
            r.Version = Guid.NewGuid();
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Vraća pristup. Otkazani zahtevi ostaju otkazani.</summary>
    public async Task UnblockAsync(int userId)
    {
        var user = await FindUserAsync(userId);
        user.BlockedAtUtc = null;
        user.BlockReason = null;
        await db.SaveChangesAsync();
    }

    public async Task SetVerifiedAsync(int userId, bool verified)
    {
        var c = await db.Craftsmen.SingleOrDefaultAsync(x => x.UserId == userId)
            ?? throw AppException.NotFound("Majstor nije pronađen.");
        c.IsVerified = verified;
        await db.SaveChangesAsync();
    }

    private async Task<User> FindUserAsync(int id)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id) ?? throw AppException.NotFound("Korisnik nije pronađen.");
        return user.Role == UserRole.Admin ? throw AppException.Conflict("Administrator se ne može blokirati.") : user;
    }

    // ---------- recenzije ----------

    public async Task<PagedDto<AdminReviewDto>> ListReviewsAsync(bool reported, int page, int pageSize)
    {
        var query = db.Reviews.AsNoTracking();
        if (reported) query = query.Where(r => r.Reports.Any(p => !p.IsResolved));
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(r => r.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new AdminReviewDto(r.Id, r.CraftsmanId, r.Craftsman.User.FullName, r.BookingRequest.Client.FullName,
                r.BookingRequest.Service!.Name ?? r.BookingRequest.CustomTitle!, r.Rating, r.Comment, r.Reply, r.CreatedAtUtc,
                r.Reports.Where(p => !p.IsResolved).OrderBy(p => p.Id)
                    .Select(p => new AdminReportDto(p.User.FullName, p.Reason, p.CreatedAtUtc)).ToList()))
            .ToListAsync();
        return new PagedDto<AdminReviewDto>(items, total, page, pageSize);
    }

    /// <summary>Uklanja recenziju zajedno sa odgovorom. Klijent za isti posao ne može da objavi novu.</summary>
    public async Task DeleteReviewAsync(int id)
    {
        var review = await db.Reviews.Include(r => r.BookingRequest).SingleOrDefaultAsync(r => r.Id == id) ?? throw ReviewNotFound();
        review.BookingRequest.IsReviewRemoved = true;
        db.Reviews.Remove(review);
        await db.SaveChangesAsync();
    }

    public async Task KeepReviewAsync(int id)
    {
        if (!await db.Reviews.AnyAsync(r => r.Id == id)) throw ReviewNotFound();
        await db.ReviewReports.Where(p => p.ReviewId == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsResolved, true));
    }

    private static AppException ReviewNotFound() => AppException.NotFound("Recenzija nije pronađena.");

    // ---------- profesije ----------

    public async Task<ProfessionDto> SaveProfessionAsync(int? id, string name)
    {
        name = name.Trim();
        var search = Helpers.ToSearchText(name);
        var all = await db.Professions.ToListAsync();
        if (all.Any(p => p.Id != id && Helpers.ToSearchText(p.Name) == search))
            throw AppException.Conflict("Ta profesija već postoji.");
        var profession = id is null ? db.Professions.Add(new Profession { Name = name }).Entity
            : all.SingleOrDefault(p => p.Id == id) ?? throw ProfessionNotFound();
        profession.Name = name;
        await db.SaveChangesAsync();
        return new ProfessionDto(profession.Id, profession.Name, await db.Craftsmen.CountAsync(c => c.ProfessionId == profession.Id));
    }

    /// <summary>Za administratora se broje svi majstori, i oni koji se trenutno ne vide na sajtu.</summary>
    public Task<List<ProfessionDto>> ListProfessionsAsync() =>
        db.Professions.OrderBy(p => p.Id)
            .Select(p => new ProfessionDto(p.Id, p.Name, db.Craftsmen.Count(c => c.ProfessionId == p.Id))).ToListAsync();

    public async Task DeleteProfessionAsync(int id)
    {
        var profession = await db.Professions.SingleOrDefaultAsync(p => p.Id == id) ?? throw ProfessionNotFound();
        if (await db.Craftsmen.AnyAsync(c => c.ProfessionId == id))
            throw AppException.Conflict("Ovu profesiju imaju majstori, pa ne može da se obriše. Možete da joj promenite naziv.");
        db.Professions.Remove(profession);
        await db.SaveChangesAsync();
    }

    private static AppException ProfessionNotFound() => AppException.NotFound("Profesija nije pronađena.");
}
