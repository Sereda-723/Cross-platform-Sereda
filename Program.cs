using System.Text.Json.Serialization;
using FuelQualitySereda.Auth;
using FuelQualitySereda.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using FuelQualitySereda.Services;


var builder = WebApplication.CreateBuilder(args);
var auth = new AuthOptions();
builder.Services.AddSingleton(auth);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<FuelQualitySeredaContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FuelQualitySeredaContext")));

builder.Services.AddScoped<FuelGradeService>();
builder.Services.AddScoped<GasStationService>();
builder.Services.AddScoped<QualityCheckService>();
builder.Services.AddScoped<ReportsService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<AssessmentCalculator>();
builder.Services.AddScoped<AssessmentService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = AuthOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = AuthOptions.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = auth.SigningKey,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = "sub",
        RoleClaimType = "role"
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FuelQualitySeredaContext>();
    if (db.Database.IsRelational()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
    await SeedData.InitializeAsync(db);
    await AssessmentDemoData.InitializeAsync(db, scope.ServiceProvider.GetRequiredService<AssessmentCalculator>());
}
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
// Unknown API routes must keep returning 404 instead of the Angular index page.
app.MapFallbackToFile("{*path:nonfile}", "index.html").WithMetadata(new Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute());
app.Map("/api/{**path}", () => Results.NotFound());
app.Run();

public partial class Program { }
