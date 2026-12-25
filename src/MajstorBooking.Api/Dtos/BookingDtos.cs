using System.ComponentModel.DataAnnotations;
using MajstorBooking.Api.Domain;

namespace MajstorBooking.Api.Dtos;

public record CreateRequestDto(
    int CraftsmanId,
    int ServiceId,
    DateTime StartsAt,
    [Required, StringLength(200)] string Address,
    [Required, StringLength(2000)] string Description,
    [Range(0.01, 100_000, ErrorMessage = "Količina mora biti između 0,01 i 100.000.")] decimal? Quantity = null,
    [StringLength(100)] string? City = null,
    int? PlaceId = null);

/// <summary>Posao kog nema u ponudi: klijent ga opisuje, a majstor šalje ponudu sa terminom i cenom.</summary>
public record CreateCustomRequestDto(
    int CraftsmanId,
    [Required, StringLength(150)] string Title,
    [Required, StringLength(2000)] string Description,
    DateOnly PreferredDate,
    [Required, StringLength(200)] string Address,
    [StringLength(100)] string? City = null,
    int? PlaceId = null);

public record BookingRequestDto(
    int Id, RequestStatus Status, string? StatusReason,
    int CraftsmanId, string CraftsmanName, string? CraftsmanPhone,
    int ClientId, string ClientName, string? ClientPhone,
    int? ServiceId, string ServiceName, bool IsCustom,
    DateTime StartsAt, DateTime EndsAt,
    DateTime? ProposedStartsAt, DateTime? ProposedEndsAt, decimal? ProposedPrice,
    string Address, string Description,
    decimal? Quantity, PricingUnit? Unit, decimal? EstimatedPrice, bool IsPriceAgreed,
    List<SegmentDto> Segments, List<SegmentDto> ProposedSegments,
    ReviewDto? Review, bool IsReviewRemoved,
    List<int> PhotoIds,
    DateTime CreatedAtUtc, int UnreadMessages)
{
    /// <summary>Čisto vreme rada, bez pauza i noći između dana.</summary>
    public int DurationMinutes => (int)Segments.Sum(s => (s.EndsAt - s.StartsAt).TotalMinutes);
}

public record RejectDto([StringLength(500)] string? Reason);

public record CancelDto([StringLength(500)] string? Reason);

public record ProposeTimeDto(
    DateTime StartsAt,
    [Range(15, 12_000, ErrorMessage = "Trajanje mora biti između 15 minuta i 200 sati.")] int? DurationMinutes,
    [StringLength(2000)] string? Message,
    [Range(0, 10_000_000, ErrorMessage = "Cena mora biti između 0 i 10.000.000 dinara.")] decimal? Price = null,
    bool IgnoreTravel = false);

public record FindPlaceDto([Required, StringLength(200)] string Address, [Required, StringLength(100)] string City);

public record PlaceDto(int Id, string Label, bool IsApproximate);

/// <summary>Susedni odobren posao istog dana i vožnja do njega.</summary>
public record NeighbourDto(int RequestId, string ServiceName, string Address, DateTime At, int? Minutes, double? Km);

public record RequestTravelDto(PlaceDto? Place, int? BaseMinutes, double? BaseKm,
    NeighbourDto? Previous, NeighbourDto? Next, string MapUrl);

/// <summary>Vožnja između dva uzastopna posla u kalendaru.</summary>
public record DriveDto(int FromRequestId, int ToRequestId, DateTime StartsAt, int Minutes, double Km);

public record DayRouteDto(DateOnly Date, int Stops, int Minutes, double Km, string MapUrl);

public record SaveReviewDto(
    [Range(1, 5, ErrorMessage = "Izaberite ocenu od 1 do 5.")] int Rating,
    [StringLength(1000)] string? Comment);

public record ReplyDto([Required, StringLength(1000)] string Text);

public record ReviewDto(int Rating, string? Comment, DateTime CreatedAtUtc, string? Reply);

public record RequestPhotoDto(int Id);

public record ReportReviewDto([Required, StringLength(500)] string Reason);

/// <summary>Javni prikaz: bez punog imena klijenta i bez veze ka zahtevu.</summary>
public record PublicReviewDto(int Id, string Author, string ServiceName, int Rating, string? Comment,
    DateTime CreatedAtUtc, string? Reply);

public record SendMessageDto([Required, StringLength(2000)] string Text);

public record MessageDto(int Id, int SenderId, string SenderName, string Text, DateTime SentAtUtc, DateTime? ReadAtUtc);
