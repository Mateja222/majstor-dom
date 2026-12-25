using System.ComponentModel.DataAnnotations;
using MajstorBooking.Api.Domain;

namespace MajstorBooking.Api.Dtos;

public record ProfessionDto(int Id, string Name, int CraftsmenCount);

public record CityDto(string Name, int CraftsmenCount);

public record CityOptionDto(int Id, string Name);

public record PhotoDto(int Id, string Url, string? Caption);

public record SaveCaptionDto([StringLength(150)] string? Caption);

public record AvatarDto(string? AvatarUrl);

public record CraftsmanListItemDto(int Id, string FullName, string Profession, string City, int YearsOfExperience,
    string? Bio, string? AvatarUrl, List<string> Services,
    List<string> Cities, double? Rating, int ReviewCount, bool IsVerified);

public record CraftsmanDetailsDto(
    int Id, string FullName, int ProfessionId, string Profession, string City, string? Bio,
    int YearsOfExperience, bool IsActive, bool IsVerified,
    string? ServiceArea, string? Warranty, string? AvatarUrl,
    DateTime MemberSinceUtc, int CompletedJobs,
    List<CityOptionDto> Cities, double? Rating, List<int> RatingCounts,
    List<ServiceDto> Services, List<WorkingHoursDto> WorkingHours, List<PhotoDto> Photos);

public record PagedDto<T>(List<T> Items, int Total, int Page, int PageSize);

public record UpdateCraftsmanDto(
    [Required, StringLength(100)] string FullName,
    [Required, Phone, StringLength(30)] string Phone,
    int ProfessionId,
    [Required, StringLength(100)] string City,
    [StringLength(2000)] string? Bio,
    [Range(0, 70)] int YearsOfExperience,
    bool IsActive = true,
    [StringLength(150)] string? ServiceArea = null,
    [StringLength(150)] string? Warranty = null);

public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal? PriceFrom,
    PricingUnit? Unit, decimal? PricePerUnit, decimal? MinutesPerUnit, string? QuantityHint, bool CanSplit);

public record SaveServiceDto(
    [Required, StringLength(150)] string Name,
    [StringLength(1000)] string? Description,
    int DurationMinutes,
    [Range(0, 10_000_000)] decimal? PriceFrom,
    PricingUnit? Unit = null,
    [Range(0, 10_000_000)] decimal? PricePerUnit = null,
    decimal? MinutesPerUnit = null,
    [StringLength(150)] string? QuantityHint = null,
    bool CanSplit = false);

public record WorkingHoursDto(DayOfWeek Day, TimeOnly Start, TimeOnly End);

public record CreateTimeOffDto(DateTime StartsAt, DateTime EndsAt, [StringLength(200)] string? Reason);

public record TimeOffDto(int Id, DateTime StartsAt, DateTime EndsAt, string? Reason);

public record AvailableDayDto(DateOnly Date, List<TimeOnly> StartTimes);

public record SegmentDto(DateTime StartsAt, DateTime EndsAt);

public record PlanDto(int DurationMinutes, decimal? EstimatedPrice, DateTime EndsAt, List<SegmentDto> Segments);

public record AvailabilityDto(int ServiceId, int DurationMinutes, decimal? EstimatedPrice, List<AvailableDayDto> Days);

public record CalendarDto(
    List<WorkingHoursDto> WorkingHours, List<TimeOffDto> TimeOffs, List<BookingRequestDto> Requests,
    List<DriveDto> Drives, List<DayRouteDto> Routes);

public record TravelSettingsDto(string? BaseAddress, string BaseCity, PlaceDto? BasePlace, int? MaxDistanceKm, int BufferMinutes);

public record SaveTravelSettingsDto(
    [StringLength(200)] string? BaseAddress,
    [StringLength(100)] string? BaseCity,
    [Range(1, 1000, ErrorMessage = "Daljina mora biti između 1 i 1000 km.")] int? MaxDistanceKm,
    [Range(0, 180, ErrorMessage = "Dodatno vreme može biti najviše 3 sata.")] int BufferMinutes);
