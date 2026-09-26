using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ArmWrestlingSereda.Data;
using ArmWrestlingSereda.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
var builder = WebApplication.CreateBuilder(args);

var signingSecret = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(signingSecret) || Encoding.UTF8.GetByteCount(signingSecret) < 32)
    throw new InvalidOperationException("Укажите Jwt:Key (минимум 32 байта) через user-secrets или переменную окружения.");
if (string.IsNullOrEmpty(builder.Configuration["DemoAuth:AdminPassword"]) ||
    string.IsNullOrEmpty(builder.Configuration["DemoAuth:ViewerPassword"]))
    throw new InvalidOperationException("Укажите DemoAuth:AdminPassword и DemoAuth:ViewerPassword.");

builder.Services.AddDbContext<ArmWrestlingSeredaContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ArmWrestlingSeredaContext") ?? throw new InvalidOperationException("Connection string 'ArmWrestlingSeredaContext' not found.")));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "ArmWrestlingSereda",
            ValidateAudience = true,
            ValidAudience = "ArmWrestlingClients",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    services.GetRequiredService<ArmWrestlingSeredaContext>().Database.Migrate();
    SeedData.Initialize(services);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
