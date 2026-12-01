using FuelQualitySereda.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(AuthOptions auth) : ControllerBase
{
    [HttpGet("token")]
    public IActionResult GuestToken() => Ok(auth.CreateToken(false));

    [HttpGet("token/secret")]
    public IActionResult AdminToken() => Ok(auth.CreateToken(true));
}
