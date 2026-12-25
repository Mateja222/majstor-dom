using MajstorBooking.Api.Common;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MajstorBooking.Api.Controllers;

/// <summary>Majstor uređuje svoj profil, usluge, radno vreme i kalendar.</summary>
[ApiController, Route("api/me/craftsman"), Tags("3. Moj profil (majstor)")]
[Authorize(Roles = nameof(UserRole.Craftsman))]
public class MyCraftsmanProfileController(
    CraftsmanProfileService craftsmen, BookingService bookings, RouteService routes) : ControllerBase
{
    [HttpGet]
    public Task<CraftsmanDetailsDto> Get() => craftsmen.GetMineAsync(User.UserId());

    [HttpPut]
    public Task<CraftsmanDetailsDto> Update(UpdateCraftsmanDto dto) => craftsmen.UpdateAsync(User.UserId(), dto);

    /// <summary>Profilna slika (JPG, PNG ili WebP).</summary>
    [HttpPut("avatar"), RequestSizeLimit(PhotoStorage.MaxRequestBytes)]
    public Task<AvatarDto> SetAvatar(IFormFile file) => craftsmen.SetAvatarAsync(User.UserId(), file);

    [HttpDelete("avatar")]
    public async Task<IActionResult> DeleteAvatar()
    {
        await craftsmen.DeleteAvatarAsync(User.UserId());
        return NoContent();
    }

    /// <summary>Dodaje sliku u galeriju radova.</summary>
    [HttpPost("photos"), RequestSizeLimit(PhotoStorage.MaxRequestBytes)]
    public Task<PhotoDto> AddPhoto(IFormFile file) => craftsmen.AddPhotoAsync(User.UserId(), file);

    [HttpPut("photos/{id:int}")]
    public Task<PhotoDto> SetCaption(int id, SaveCaptionDto dto) =>
        craftsmen.SetCaptionAsync(User.UserId(), id, dto.Caption);

    [HttpDelete("photos/{id:int}")]
    public async Task<IActionResult> DeletePhoto(int id)
    {
        await craftsmen.DeletePhotoAsync(User.UserId(), id);
        return NoContent();
    }

    /// <summary>Zamenjuje ceo izbor gradova u kojima majstor radi.</summary>
    [HttpPut("cities")]
    public Task<List<CityOptionDto>> SetCities(List<int> cityIds) => craftsmen.SetCitiesAsync(User.UserId(), cityIds);

    [HttpGet("travel")]
    public Task<TravelSettingsDto> Travel() => routes.GetSettingsAsync(User.UserId());

    /// <summary>Polazna adresa, najveća daljina i dodatno vreme između poslova.</summary>
    [HttpPut("travel")]
    public Task<TravelSettingsDto> SetTravel(SaveTravelSettingsDto dto) => routes.SaveSettingsAsync(User.UserId(), dto);

    [HttpPost("services")]
    public Task<ServiceDto> AddService(SaveServiceDto dto) => craftsmen.AddServiceAsync(User.UserId(), dto);

    [HttpPut("services/{id:int}")]
    public Task<ServiceDto> UpdateService(int id, SaveServiceDto dto) =>
        craftsmen.UpdateServiceAsync(User.UserId(), id, dto);

    [HttpDelete("services/{id:int}")]
    public async Task<IActionResult> DeleteService(int id)
    {
        await craftsmen.DeleteServiceAsync(User.UserId(), id);
        return NoContent();
    }

    /// <summary>Postavlja radno vreme za celu nedelju. Dan koji nije na listi je neradan.</summary>
    [HttpPut("working-hours")]
    public Task<List<WorkingHoursDto>> SetWorkingHours(List<WorkingHoursDto> dto) =>
        craftsmen.SetWorkingHoursAsync(User.UserId(), dto);

    [HttpPost("time-off")]
    public Task<TimeOffDto> AddTimeOff(CreateTimeOffDto dto) => craftsmen.AddTimeOffAsync(User.UserId(), dto);

    [HttpDelete("time-off/{id:int}")]
    public async Task<IActionResult> DeleteTimeOff(int id)
    {
        await craftsmen.DeleteTimeOffAsync(User.UserId(), id);
        return NoContent();
    }

    /// <summary>Radno vreme, odsustva i zahtevi u periodu (najviše tri meseca).</summary>
    [HttpGet("calendar")]
    public Task<CalendarDto> Calendar(DateOnly from, DateOnly to) => bookings.GetCalendarAsync(User.UserId(), from, to);
}
