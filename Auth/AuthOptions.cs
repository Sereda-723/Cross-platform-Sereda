using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace FuelQualitySereda.Auth;

public sealed class AuthOptions
{
    public const string Issuer = "FuelQualitySereda";
    public const string Audience = "Lab2Clients";
    public SecurityKey SigningKey { get; } =
        new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

    public object CreateToken(bool isAdmin)
    {
        var role = isAdmin ? "admin" : "guest";
        var expiresAtUtc = DateTime.UtcNow.AddHours(1);
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[] { new Claim("sub", "lab-user"), new Claim("role", role) },
            expires: expiresAtUtc,
            signingCredentials: new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256));

        return new
        {
            token = new JwtSecurityTokenHandler().WriteToken(token),
            role,
            expiresAtUtc
        };
    }
}
