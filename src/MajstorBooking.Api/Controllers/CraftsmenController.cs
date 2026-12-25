using System.ComponentModel.DataAnnotations;
using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Dtos;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Controllers;

/// <summary>Javni deo: pretraga majstora i slobodni termini, bez prijave.</summary>
[ApiController, Route("api"), Tags("2. Pretraga majstora")]
public class CraftsmenController(CraftsmanProfileService craftsmen, AvailabilityService availability,
    ReviewService reviews, GeocodingService geocoding, AppDbContext db)
    : ControllerBase
{
    [HttpGet("professions")]
    public Task<List<ProfessionDto>> Professions() =>
        db.Professions.OrderBy(p => p.Id).Select(p => new ProfessionDto(
            p.Id, p.Name, db.Craftsmen.Count(c => c.IsActive && c.User.BlockedAtUtc == null && c.ProfessionId == p.Id))).ToListAsync();

    /// <summary>Gradovi u kojima ima aktivnih majstora.</summary>
    [HttpGet("cities")]
    public Task<List<CityDto>> Cities() => craftsmen.GetActiveCitiesAsync();

    /// <summary>Ceo spisak mesta iz kojeg majstor bira gde radi.</summary>
    [HttpGet("cities/all")]
    public Task<List<CityOptionDto>> AllCities() =>
        db.Cities.OrderBy(c => c.Search).Select(c => new CityOptionDto(c.Id, c.Name)).ToListAsync();

    [HttpGet("craftsmen")]
    public Task<PagedDto<CraftsmanListItemDto>> Search(int? professionId, string? city, bool byRating = false,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 20) =>
        craftsmen.SearchAsync(professionId, city, byRating, page, pageSize);

    [HttpGet("craftsmen/{id:int}")]
    public Task<CraftsmanDetailsDto> Get(int id) => craftsmen.GetPublicAsync(id);

    [HttpGet("craftsmen/{id:int}/reviews")]
    public Task<PagedDto<PublicReviewDto>> Reviews(int id, [Range(1, 100_000)] int page = 1, [Range(1, 50)] int pageSize = 10) =>
        reviews.ListAsync(id, page, pageSize);

    /// <summary>Prijava neprimerene recenzije administratoru.</summary>
    [HttpPost("reviews/{id:int}/report"), Authorize]
    public async Task<IActionResult> ReportReview(int id, ReportReviewDto dto)
    {
        await reviews.ReportAsync(User.UserId(), id, dto.Reason);
        return NoContent();
    }

    /// <summary>Slobodni počeci termina za izabranu uslugu, po danima.</summary>
    [HttpGet("craftsmen/{id:int}/availability")]
    public Task<AvailabilityDto> Availability(int id, [Required] int serviceId, DateOnly? from,
        [Range(0.01, 100_000)] decimal? quantity, int? placeId, [Range(1, 31)] int days = 7) =>
        availability.GetAvailabilityAsync(id, serviceId, quantity, from, days, placeId);

    /// <summary>Okvirna cena, trajanje i raspored po danima za izabrani početak.</summary>
    [HttpGet("craftsmen/{id:int}/plan")]
    public Task<PlanDto> Plan(int id, [Required] int serviceId, [Required] DateTime startsAt,
        [Range(0.01, 100_000)] decimal? quantity, int? placeId) =>
        availability.GetPlanAsync(id, serviceId, quantity, startsAt, placeId);

    /// <summary>Nalazi adresu na mapi. Vraćeni ID se šalje uz termine i zahtev.</summary>
    [HttpPost("places/find"), EnableRateLimiting("geo")]
    public async Task<PlaceDto> FindPlace(FindPlaceDto dto)
    {
        var p = await geocoding.FindAsync(dto.Address, dto.City);
        return new PlaceDto(p.Id, p.Label, p.IsApproximate);
    }
}
