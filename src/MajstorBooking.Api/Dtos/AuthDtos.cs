using System.ComponentModel.DataAnnotations;
using MajstorBooking.Api.Domain;

namespace MajstorBooking.Api.Dtos;

public record RegisterClientDto(
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "Lozinka mora imati najmanje 8 karaktera.")] string Password,
    [Required, StringLength(100)] string FullName,
    [Required, Phone, StringLength(30)] string Phone);

public record RegisterCraftsmanDto(
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "Lozinka mora imati najmanje 8 karaktera.")] string Password,
    [Required, StringLength(100)] string FullName,
    [Required, Phone, StringLength(30)] string Phone,
    int ProfessionId,
    [Required, StringLength(100)] string City,
    [StringLength(2000)] string? Bio,
    [Range(0, 70)] int YearsOfExperience = 0);

public record LoginDto([Required] string Email, [Required] string Password);

public record UserDto(int Id, string Email, string FullName, string Phone, UserRole Role, int? CraftsmanId);

public record AuthResultDto(string Token, DateTime ExpiresAtUtc, UserDto User);
