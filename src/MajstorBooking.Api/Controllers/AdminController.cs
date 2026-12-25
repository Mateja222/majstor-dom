using System.ComponentModel.DataAnnotations;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MajstorBooking.Api.Controllers;

[ApiController, Route("api/admin"), Tags("5. Administracija"), Authorize(Roles = nameof(UserRole.Admin))]
public class AdminController(AdminService admin) : ControllerBase
{
    [HttpGet("summary")]
    public Task<AdminSummaryDto> Summary() => admin.GetSummaryAsync();

    [HttpGet("users")]
    public Task<PagedDto<AdminUserDto>> Users(string? search, UserRole? role, bool blocked = false,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 20) =>
        admin.ListUsersAsync(search, role, blocked, page, pageSize);

    /// <summary>Odmah odjavljuje korisnika i otkazuje njegove otvorene i buduće poslove.</summary>
    [HttpPost("users/{id:int}/block")]
    public async Task<IActionResult> Block(int id, BlockUserDto dto)
    {
        await admin.BlockAsync(id, dto.Reason);
        return NoContent();
    }

    [HttpPost("users/{id:int}/unblock")]
    public async Task<IActionResult> Unblock(int id)
    {
        await admin.UnblockAsync(id);
        return NoContent();
    }

    /// <summary>Oznaka „Proveren” na profilu majstora.</summary>
    [HttpPut("users/{id:int}/verified")]
    public async Task<IActionResult> SetVerified(int id, SetVerifiedDto dto)
    {
        await admin.SetVerifiedAsync(id, dto.IsVerified);
        return NoContent();
    }

    [HttpGet("reviews")]
    public Task<PagedDto<AdminReviewDto>> Reviews(bool reported = false,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 20) =>
        admin.ListReviewsAsync(reported, page, pageSize);

    [HttpDelete("reviews/{id:int}")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        await admin.DeleteReviewAsync(id);
        return NoContent();
    }

    /// <summary>Recenzija je u redu; prijave se zatvaraju.</summary>
    [HttpPost("reviews/{id:int}/keep")]
    public async Task<IActionResult> KeepReview(int id)
    {
        await admin.KeepReviewAsync(id);
        return NoContent();
    }

    [HttpGet("professions")]
    public Task<List<ProfessionDto>> Professions() => admin.ListProfessionsAsync();

    [HttpPost("professions")]
    public Task<ProfessionDto> AddProfession(SaveProfessionDto dto) => admin.SaveProfessionAsync(null, dto.Name);

    [HttpPut("professions/{id:int}")]
    public Task<ProfessionDto> RenameProfession(int id, SaveProfessionDto dto) => admin.SaveProfessionAsync(id, dto.Name);

    [HttpDelete("professions/{id:int}")]
    public async Task<IActionResult> DeleteProfession(int id)
    {
        await admin.DeleteProfessionAsync(id);
        return NoContent();
    }
}
