using FuelQualitySereda.Auth;
using FuelQualitySereda.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(AuthOptions auth, IConfiguration configuration) : ControllerBase
{
    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        foreach (var role in new[] { "admin", "guest" })
        {
            var password = configuration[$"DemoAccounts:{role}"];
            if (request.Username.Trim() == role && !string.IsNullOrEmpty(password) &&
                request.Password == password)
                return Ok(auth.CreateToken(role == "admin"));
        }
        return Unauthorized(new { message = "Неверный логин или пароль." });
    }

    [HttpGet("token")]
    public IActionResult GuestToken() => Ok(auth.CreateToken(false));

    [HttpGet("token/secret")]
    public IActionResult AdminToken() => Ok(auth.CreateToken(true));
}
