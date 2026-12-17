using FuelQualitySereda.Contracts;
using FuelQualitySereda.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(
    AuthService service) : ControllerBase
{
    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        var token = service.Login(
            request.Username,
            request.Password);

        return token is null
            ? Unauthorized(new
            {
                message = "Неверный логин или пароль."
            })
            : Ok(token);
    }

    [HttpGet("token")]
    public IActionResult GuestToken()
    {
        return Ok(service.GetGuestToken());
    }

    [HttpGet("token/secret")]
    public IActionResult AdminToken()
    {
        return Ok(service.GetAdminToken());
    }
}