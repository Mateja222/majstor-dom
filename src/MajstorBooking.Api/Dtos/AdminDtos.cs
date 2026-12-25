using System.ComponentModel.DataAnnotations;
using MajstorBooking.Api.Domain;

namespace MajstorBooking.Api.Dtos;

public record AdminSummaryDto(int Clients, int Craftsmen, int Blocked, int OpenRequests, int ApprovedRequests,
    int CompletedRequests, int Reviews, int ReportedReviews);

public record AdminUserDto(int Id, string FullName, string Email, string Phone, UserRole Role, DateTime CreatedAtUtc,
    DateTime? BlockedAtUtc, string? BlockReason,
    int? CraftsmanId, string? Profession, string? City, bool IsVerified, int RequestCount);

public record BlockUserDto([Required, StringLength(500)] string Reason);

public record SetVerifiedDto(bool IsVerified);

public record AdminReviewDto(int Id, int CraftsmanId, string CraftsmanName, string ClientName, string ServiceName,
    int Rating, string? Comment, string? Reply, DateTime CreatedAtUtc, List<AdminReportDto> Reports);

public record AdminReportDto(string UserName, string Reason, DateTime CreatedAtUtc);

public record SaveProfessionDto([Required, StringLength(100)] string Name);
