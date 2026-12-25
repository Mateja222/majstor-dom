using MajstorBooking.Api.Common;
using MajstorBooking.Api.Dtos;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MajstorBooking.Api.Controllers;

[ApiController, Route("api/auth"), Tags("1. Nalozi")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register/client"), EnableRateLimiting("auth")]
    public Task<AuthResultDto> RegisterClient(RegisterClientDto dto) => auth.RegisterClientAsync(dto);

    [HttpPost("register/craftsman"), EnableRateLimiting("auth")]
    public Task<AuthResultDto> RegisterCraftsman(RegisterCraftsmanDto dto) => auth.RegisterCraftsmanAsync(dto);

    [HttpPost("login"), EnableRateLimiting("auth")]
    public Task<AuthResultDto> Login(LoginDto dto) => auth.LoginAsync(dto);

    [HttpGet("me"), Authorize]
    public Task<UserDto> Me() => auth.GetMeAsync(User.UserId());
}
