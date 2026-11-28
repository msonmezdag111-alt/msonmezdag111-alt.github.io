using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using portfoliositeapi.Auth;
using Portfoliositeapi.Data;
using portfoliositeapi.Services;
using portfoliositeapi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity met EF Core als opslag (tabellen in dezelfde AppDbContext).
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>();

// Het Identity-cookie geschikt maken voor een API en een latere SPA.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "portfolio.auth";
    options.Cookie.HttpOnly = true;                           // niet leesbaar vanuit JavaScript
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // alleen via HTTPS
    options.Cookie.SameSite = SameSiteMode.None;              // SPA op een andere origin kan het cookie meesturen
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    // Een API stuurt geen redirect naar een loginpagina, maar een statuscode.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Policies Gast, Editor en Admin (zie Auth/Policies.cs).
builder.Services.AddAuthorizationBuilder().AddPortfolioPolicies();

// CORS voor de latere React-SPA. Origins staan in appsettings(.Development).json.
var spaOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Spa", policy => policy
        .WithOrigins(spaOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()); // nodig om het authenticatiecookie mee te sturen
});

// Services registreren
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<BlogpostService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("Spa");
app.UseAuthentication();
app.UseAuthorization();

// ENDPOINTS
new Endpoints(app);
new AuthEndpoints(app);
new AdminEndpoints(app);

app.Run();

// Nodig zodat het testproject WebApplicationFactory<Program> kan gebruiken.
public partial class Program { }
