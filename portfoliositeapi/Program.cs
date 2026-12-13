using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using portfoliositeapi.Auth;
using Portfoliositeapi.Data;
using portfoliositeapi.Services;
using portfoliositeapi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// De connection string komt uit configuratie: lokaal uit appsettings.json of docker-compose,
// op Azure uit een Container Apps-secret (env var ConnectionStrings__DefaultConnection).
// EnableRetryOnFailure: Azure SQL kan kort onbereikbaar zijn (bijv. als de gratis database ontwaakt).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()));

// ASP.NET Core Identity met EF Core als opslag (tabellen in dezelfde AppDbContext).
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>();

// Cookies zijn standaard alleen via HTTPS (Secure). Alleen voor de lokale Docker Compose-test
// over http://localhost zet je Security:AllowHttpCookies op true. Op Azure staat dit nooit aan.
var cookieSecurePolicy = builder.Configuration.GetValue<bool>("Security:AllowHttpCookies")
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

// Het Identity-cookie geschikt maken voor een API en de SPA.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "portfolio.auth";
    options.Cookie.HttpOnly = true;                    // niet leesbaar vanuit JavaScript
    options.Cookie.SecurePolicy = cookieSecurePolicy;  // alleen via HTTPS
    // Frontend en API staan voor de browser op hetzelfde domein (nginx of de Vite-proxy stuurt /api door),
    // dus het cookie hoeft niet cross-site mee. Strict is daarom mogelijk en veiliger dan None.
    options.Cookie.SameSite = SameSiteMode.Strict;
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

// CSRF-bescherming. De SPA haalt een token op via GET /antiforgery/token en stuurt het
// bij elk schrijvend verzoek mee in de header X-XSRF-TOKEN. Het bijbehorende cookie is HttpOnly.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "portfolio.csrf";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// Policies Gast, Editor en Admin (zie Auth/Policies.cs).
builder.Services.AddAuthorizationBuilder().AddPortfolioPolicies();

// CORS voor de Vite-ontwikkelserver. In productie is CORS niet nodig: nginx serveert
// de frontend en stuurt /api door, dus alles komt van één origin.
var spaOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Spa", policy => policy
        .WithOrigins(spaOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()); // nodig om het authenticatiecookie mee te sturen
});

// Achter nginx en de Azure-ingress: het oorspronkelijke protocol (https) en IP-adres
// staan in X-Forwarded-Proto en X-Forwarded-For. De proxy-IP's in Azure wisselen,
// daarom vertrouwen we de headers zonder vaste lijst. De API is alleen via die proxies bereikbaar.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Services registreren
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<BlogpostService>();

var app = builder.Build();

// Als eerste: daarna is Request.IsHttps true voor verzoeken die via HTTPS binnenkwamen.
app.UseForwardedHeaders();

// Lokaal met Docker Compose: migraties automatisch toepassen. Op Azure staat dit uit;
// daar pas je de migraties eenmalig handmatig toe (zie docs/AZURE_STAPPEN.md).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// Optioneel een eerste Admin aanmaken uit configuratie (secrets), zodat er op een nieuwe
// database meteen een beheerder is. Zonder deze twee instellingen gebeurt er niets.
var adminEmail = app.Configuration["Seed:AdminEmail"];
var adminWachtwoord = app.Configuration["Seed:AdminPassword"];
if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrEmpty(adminWachtwoord))
{
    using var scope = app.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    if (await userManager.FindByEmailAsync(adminEmail) is null)
    {
        var admin = new IdentityUser { UserName = adminEmail, Email = adminEmail };
        var result = await userManager.CreateAsync(admin, adminWachtwoord);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, Roles.Admin);
        else
            app.Logger.LogWarning("Admin-account niet aangemaakt: {Fouten}",
                string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseCors("Spa");
app.UseAuthentication();
app.UseAuthorization();

// CSRF-controle voor alle schrijvende verzoeken (POST, PUT, PATCH, DELETE), ook login en registratie.
// Staat na UseAuthorization: een niet-aangemelde of te lage rol krijgt dus eerst 401/403.
app.Use(async (context, next) =>
{
    var methode = context.Request.Method;
    var schrijvend = HttpMethods.IsPost(methode) || HttpMethods.IsPut(methode)
                     || HttpMethods.IsPatch(methode) || HttpMethods.IsDelete(methode);

    if (schrijvend)
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await antiforgery.IsRequestValidAsync(context))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "csrf",
                message = "Ongeldig of ontbrekend CSRF-token. Vernieuw de pagina en probeer het opnieuw."
            });
            return;
        }
    }

    await next();
});

// GET /antiforgery/token: geeft het CSRF-token terug en zet het HttpOnly-cookie portfolio.csrf.
// Het token hoort bij de huidige gebruiker, dus de frontend haalt een nieuw token op na login en logout.
app.MapGet("/antiforgery/token", (HttpContext context, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { token = tokens.RequestToken });
}).WithTags("Auth");

// ENDPOINTS
new Endpoints(app);
new AuthEndpoints(app);
new AdminEndpoints(app);

app.Run();

// Nodig zodat het testproject WebApplicationFactory<Program> kan gebruiken.
public partial class Program { }
