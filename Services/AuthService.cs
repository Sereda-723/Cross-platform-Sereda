using FuelQualitySereda.Auth;

namespace FuelQualitySereda.Services;

public class AuthService(
    AuthOptions auth,
    IConfiguration configuration)
{
    public object? Login(string username, string password)
    {
        foreach (var role in new[] { "admin", "guest" })
        {
            var expectedPassword =
                configuration[$"DemoAccounts:{role}"];

            if (username.Trim() == role &&
                !string.IsNullOrEmpty(expectedPassword) &&
                password == expectedPassword)
            {
                return auth.CreateToken(role == "admin");
            }
        }

        return null;
    }

    public object GetGuestToken()
    {
        return auth.CreateToken(false);
    }

    public object GetAdminToken()
    {
        return auth.CreateToken(true);
    }
}