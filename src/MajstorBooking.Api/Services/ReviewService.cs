using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

/// <summary>
/// Recenzija je vezana za urađen posao, pa nema ocena od ljudi kojima majstor nije dolazio.
/// Jedan posao ima jednu recenziju i jedan odgovor majstora.
/// </summary>
public class ReviewService(AppDbContext db, LocalClock clock)
{
    /// <summary>Naslov koji je klijent sam napisao ostaje između njega i majstora.</summary>
    private const string CustomJob = "Posao po dogovoru";

    public async Task<PagedDto<PublicReviewDto>> ListAsync(int craftsmanId, int page, int pageSize)
    {
        var query = db.Reviews.AsNoTracking().Where(r => r.CraftsmanId == craftsmanId && r.Craftsman.IsActive && r.Craftsman.User.BlockedAtUtc == null);
        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new
            {
                r.Id, r.Rating, r.Comment, r.CreatedAtUtc, r.Reply,
                Author = r.BookingRequest.Client.FullName, Service = r.BookingRequest.Service!.Name
            }).ToListAsync();
        return new PagedDto<PublicReviewDto>(rows.Select(r => new PublicReviewDto(
            r.Id, ShortName(r.Author), r.Service ?? CustomJob, r.Rating, r.Comment, r.CreatedAtUtc, r.Reply)).ToList(), total, page, pageSize);
    }

    public async Task<ReviewDto> SaveAsync(int userId, int requestId, SaveReviewDto dto)
    {
        var request = await db.Requests.Include(r => r.Review)
                .SingleOrDefaultAsync(r => r.Id == requestId && r.ClientId == userId)
            ?? throw NotFound();

        // Klijent ne zavisi od toga da li je majstor označio posao kao završen.
        var done = request.Status == RequestStatus.Completed
            || (request.Status == RequestStatus.Approved && request.EndsAt <= clock.Now);
        if (!done)
            throw AppException.Conflict("Majstora možete da ocenite kad posao bude završen.");
        if (request.IsReviewRemoved)
            throw AppException.Conflict("Administrator je uklonio recenziju za ovaj posao, pa se nova ne može objaviti.");
        if (request.Review?.Reply is not null)
            throw AppException.Conflict("Majstor je odgovorio na recenziju, pa se više ne može menjati.");

        var review = request.Review ??= new Review
        {
            BookingRequestId = request.Id, CraftsmanId = request.CraftsmanId, CreatedAtUtc = clock.UtcNow
        };
        // Izmenjen tekst sme ponovo da se prijavi.
        if (review.Id != 0)
            db.ReviewReports.RemoveRange(db.ReviewReports.Where(r => r.ReviewId == review.Id && r.IsResolved));
        review.Rating = dto.Rating;
        review.Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim();
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e is not DbUpdateConcurrencyException)
        {
            // Dvostruki klik: drugu recenziju za isti posao zaustavlja jedinstveni indeks.
            throw AppException.Conflict("Recenzija za ovaj posao je već sačuvana.");
        }
        return ToDto(review);
    }

    public async Task DeleteAsync(int userId, int requestId)
    {
        var review = await db.Reviews.SingleOrDefaultAsync(r =>
            r.BookingRequestId == requestId && r.BookingRequest.ClientId == userId) ?? throw NotFound();
        db.Reviews.Remove(review);
        await db.SaveChangesAsync();
    }

    public async Task<ReviewDto> ReplyAsync(int userId, int requestId, string text)
    {
        var review = await db.Reviews.SingleOrDefaultAsync(r =>
            r.BookingRequestId == requestId && r.Craftsman.UserId == userId) ?? throw NotFound();
        if (review.Reply is not null)
            throw AppException.Conflict("Već ste odgovorili na ovu recenziju.");
        review.Reply = text.Trim();
        await db.SaveChangesAsync();
        return ToDto(review);
    }

    public async Task ReportAsync(int userId, int reviewId, string reason)
    {
        if (!await db.Reviews.AnyAsync(r => r.Id == reviewId)) throw NotFound();
        if (await db.Reviews.AnyAsync(r => r.Id == reviewId && r.BookingRequest.ClientId == userId))
            throw AppException.Conflict("Ovo je vaša recenzija. Možete da je obrišete na stranici zahteva.");
        if (!await db.ReviewReports.AnyAsync(r => r.ReviewId == reviewId && r.UserId == userId))
        {
            db.ReviewReports.Add(new ReviewReport
            {
                ReviewId = reviewId, UserId = userId, Reason = reason.Trim(), CreatedAtUtc = clock.UtcNow
            });
            try
            {
                await db.SaveChangesAsync();
                return;
            }
            catch (DbUpdateException) { /* dvostruki klik: prijava je već upisana */ }
        }
        throw AppException.Conflict("Već ste prijavili ovu recenziju.");
    }

    /// <summary>"Ana Anić" -> "Ana A.", jer recenzije vide svi.</summary>
    private static string ShortName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length < 2 ? fullName : $"{parts[0]} {parts[^1][0]}.";
    }

    private static ReviewDto ToDto(Review r) => new(r.Rating, r.Comment, r.CreatedAtUtc, r.Reply);

    private static AppException NotFound() => AppException.NotFound("Recenzija ili zahtev nije pronađen.");
}
