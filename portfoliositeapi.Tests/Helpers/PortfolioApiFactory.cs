using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using portfoliositeapi.DTOs;
using portfoliositeapi.Models;
using Portfoliositeapi.Data;

namespace portfoliositeapi.Tests.Helpers;

/// <summary>
/// Start de echte API in het geheugen (TestServer) met een SQLite in-memory database
/// in plaats van SQL Server. Identity, cookies en autorisatie werken precies zoals in productie.
/// Wachtwoorden worden tijdens de test gegenereerd en staan dus niet in de repository.
/// </summary>
public class PortfolioApiFactory : WebApplicationFactory<Program>
{
    public const string Anoniem = "Anoniem";

    private readonly SqliteConnection _connection;

    public PortfolioApiFactory()
    {
        // De in-memory database bestaat zolang deze verbinding open is.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // Tabellen + seed-rollen (Gast, Editor, Admin) aanmaken.
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // De SQL Server-registratie uit Program.cs vervangen door SQLite.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }

    // ---------- Clients ----------

    /// <summary>
    /// Client zonder aanmelding. HTTPS, omdat de cookies Secure zijn.
    /// Haalt net als de React-app vóór elk schrijvend verzoek een CSRF-token op
    /// en stuurt het mee in de header X-XSRF-TOKEN.
    /// </summary>
    public HttpClient MaakAnoniemeClient()
    {
        return CreateDefaultClient(new Uri("https://localhost"), new CsrfHandler(), new CookieContainerHandler());
    }

    /// <summary>Client die géén CSRF-token meestuurt, om te testen dat de API zo'n verzoek weigert.</summary>
    public HttpClient MaakClientZonderCsrf()
    {
        return CreateDefaultClient(new Uri("https://localhost"), new CookieContainerHandler());
    }

    /// <summary>
    /// Client die via de echte /auth/login-route is aangemeld als gebruiker met de gegeven rol.
    /// Met <see cref="Anoniem"/> krijg je een client zonder aanmelding.
    /// </summary>
    public async Task<HttpClient> MaakClientAlsAsync(string rol)
    {
        var client = MaakAnoniemeClient();

        if (rol == Anoniem)
            return client;

        var (email, wachtwoord) = await MaakGebruikerAsync(rol);
        var response = await LogInAsync(client, email, wachtwoord);
        response.EnsureSuccessStatusCode();

        return client;
    }

    public static Task<HttpResponseMessage> LogInAsync(HttpClient client, string email, string wachtwoord)
    {
        return client.PostAsJsonAsync("/auth/login", new LoginDto { Email = email, Wachtwoord = wachtwoord });
    }

    // ---------- Gebruikers ----------

    public static string NieuwEmail(string prefix = "gebruiker") => $"{prefix}-{Guid.NewGuid():N}@test.local";

    /// <summary>Willekeurig wachtwoord dat aan de Identity-eisen voldoet.</summary>
    public static string NieuwWachtwoord() => $"Tt-{Guid.NewGuid():N}!1";

    /// <summary>Maakt rechtstreeks via UserManager een gebruiker met de opgegeven rollen.</summary>
    public async Task<(string Email, string Wachtwoord)> MaakGebruikerAsync(params string[] rollen)
    {
        var email = NieuwEmail(rollen.FirstOrDefault()?.ToLowerInvariant() ?? "gebruiker");
        var wachtwoord = NieuwWachtwoord();

        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var user = new IdentityUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, wachtwoord);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));

        foreach (var rol in rollen)
            await userManager.AddToRoleAsync(user, rol);

        return (email, wachtwoord);
    }

    /// <summary>Kent een rol toe in de database, zoals het lokale script in de README doet.</summary>
    public async Task VoegRolToeAsync(string email, string rol)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email)
                   ?? throw new InvalidOperationException($"Gebruiker {email} bestaat niet.");
        await userManager.AddToRoleAsync(user, rol);
    }

    public async Task<IList<string>> RollenVanAsync(string email)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        return user == null ? [] : await userManager.GetRolesAsync(user);
    }

    // ---------- Testdata ----------

    public async Task<int> VoegProjectToeAsync(string titel = "Testproject")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var project = new Project
        {
            Titel = titel,
            Beschrijving = "Beschrijving van " + titel,
            Categorie = "Web",
            GitHubUrl = "https://github.com/voorbeeld/" + Guid.NewGuid().ToString("N"),
            Datum = "2026-11"
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project.Id;
    }

    public async Task<Project?> ZoekProjectAsync(int id)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<int> TelProjectenAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Projects.CountAsync();
    }

    public async Task<int> VoegBlogpostToeAsync(string titel = "Testblogpost")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var blogpost = new Blogpost { Titel = titel, Inhoud = "Inhoud van " + titel };
        db.Blogposts.Add(blogpost);
        await db.SaveChangesAsync();
        return blogpost.Id;
    }

    public async Task<Blogpost?> ZoekBlogpostAsync(int id)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Blogposts.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<int> TelBlogpostsAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Blogposts.CountAsync();
    }
}
