using FuelQualitySereda.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FuelQuality.Testing;

// Runs the real application pipeline against a disposable test database.
// This project is excluded from the application build and publication.
public static class TestHost
{
    public static async Task Main(string[] args)
    {
        using var factory = new ApiFactory();
        using var backend = factory.CreateClient();
        var builder = WebApplication.CreateBuilder(args);
        var app = builder.Build();
        app.Run(async context =>
        {
            using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method),
                context.Request.Path + context.Request.QueryString);
            if (context.Request.ContentLength > 0)
                request.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
                if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                    request.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            using var response = await backend.SendAsync(request, context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers.Concat(response.Content.Headers))
                context.Response.Headers[header.Key] = header.Value.ToArray();
            context.Response.Headers.Remove("transfer-encoding");
            if (context.Request.Method != "HEAD" && context.Response.StatusCode is not (204 or 304))
                await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        });
        await app.RunAsync();
    }
}

public sealed class ApiFactory : WebApplicationFactory<global::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "FuelQualitySereda.csproj"))) root = root.Parent;
        builder.UseContentRoot(root!.FullName).UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["DemoAccounts:admin"] = Environment.GetEnvironmentVariable("FUEL_E2E_ADMIN_PASSWORD")
                    ?? throw new InvalidOperationException("Set FUEL_E2E_ADMIN_PASSWORD for the test host."),
                ["DemoAccounts:guest"] = Environment.GetEnvironmentVariable("FUEL_E2E_GUEST_PASSWORD")
                    ?? throw new InvalidOperationException("Set FUEL_E2E_GUEST_PASSWORD for the test host.")
            }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<FuelQualitySeredaContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FuelQualitySeredaContext>>();
            services.AddDbContext<FuelQualitySeredaContext>(options => options.UseInMemoryDatabase("browser-tests"));
        });
    }
}
