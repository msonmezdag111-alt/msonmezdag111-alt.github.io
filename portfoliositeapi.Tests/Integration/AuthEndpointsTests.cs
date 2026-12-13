using System.Net;
using System.Net.Http.Json;
using portfoliositeapi.Auth;
using portfoliositeapi.DTOs;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Integration;

/// <summary>
/// Integratietests voor registratie, login (cookie), /auth/me en logout.
/// </summary>
public class AuthEndpointsTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public AuthEndpointsTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static CreateProjectDto Project() => new()
    {
        Titel = "Auth-test",
        Beschrijving = "Test",
        Categorie = "Web",
        GitHubUrl = "https://github.com/voorbeeld/auth"
    };

    // ---------- Registratie ----------

    [Fact]
    public async Task Register_GeldigeGegevens_Geeft201EnAlleenRolGast()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();
        var dto = new RegisterDto
        {
            Email = PortfolioApiFactory.NieuwEmail("nieuw"),
            Wachtwoord = PortfolioApiFactory.NieuwWachtwoord()
        };

        // Act
        var response = await client.PostAsJsonAsync("/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var gebruiker = await response.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.NotNull(gebruiker);
        Assert.Equal(dto.Email, gebruiker.Email);
        Assert.Equal(Roles.Gast, Assert.Single(gebruiker.Rollen));

        var rollenInDatabase = await _factory.RollenVanAsync(dto.Email);
        Assert.Equal(Roles.Gast, Assert.Single(rollenInDatabase));
    }

    [Fact]
    public async Task Register_BestaandEmailadres_Geeft400()
    {
        // Arrange
        var (email, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.MaakAnoniemeClient();
        var dto = new RegisterDto { Email = email, Wachtwoord = PortfolioApiFactory.NieuwWachtwoord() };

        // Act
        var response = await client.PostAsJsonAsync("/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_TeZwakWachtwoord_Geeft400EnMaaktGeenGebruiker()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();
        var dto = new RegisterDto { Email = PortfolioApiFactory.NieuwEmail("zwak"), Wachtwoord = "abc" };

        // Act
        var response = await client.PostAsJsonAsync("/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await _factory.RollenVanAsync(dto.Email));
    }

    // ---------- Login ----------

    [Fact]
    public async Task Login_JuisteGegevens_Geeft200EnVeiligAuthenticatiecookie()
    {
        // Arrange
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await PortfolioApiFactory.LogInAsync(client, email, wachtwoord);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        var authCookie = Assert.Single(cookies!, c => c.StartsWith("portfolio.auth="));
        Assert.Contains("httponly", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", authCookie, StringComparison.OrdinalIgnoreCase);

        var gebruiker = await response.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.NotNull(gebruiker);
        Assert.Equal(email, gebruiker.Email);
        Assert.Contains(Roles.Gast, gebruiker.Rollen);
    }

    [Fact]
    public async Task Login_FoutWachtwoord_Geeft401ZonderCookie()
    {
        // Arrange
        var (email, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await PortfolioApiFactory.LogInAsync(client, email, PortfolioApiFactory.NieuwWachtwoord());

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_OnbekendeGebruiker_Geeft401()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await PortfolioApiFactory.LogInAsync(
            client, PortfolioApiFactory.NieuwEmail("bestaatniet"), PortfolioApiFactory.NieuwWachtwoord());

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_LegeGegevens_Geeft401()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await PortfolioApiFactory.LogInAsync(client, "", "");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- /auth/me en logout ----------

    [Fact]
    public async Task Me_ZonderAanmelding_Geeft401()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await client.GetAsync("/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_NaLogin_GeeftEmailEnRollenUitCookie()
    {
        // Arrange
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Editor);
        var client = _factory.MaakAnoniemeClient();
        await PortfolioApiFactory.LogInAsync(client, email, wachtwoord);

        // Act
        var response = await client.GetAsync("/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gebruiker = await response.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.NotNull(gebruiker);
        Assert.Equal(email, gebruiker.Email);
        Assert.Equal(Roles.Editor, Assert.Single(gebruiker.Rollen));
    }

    [Fact]
    public async Task Logout_NaLogin_Geeft204EnDaarnaIsSchrijven401()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);

        // Act
        var logout = await client.PostAsync("/auth/logout", null);
        var schrijven = await client.PostAsJsonAsync("/projects", Project());

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, schrijven.StatusCode);
    }

    // ---------- Volledige flow ----------

    [Fact]
    public async Task NieuweGebruiker_RegistrerenEnInloggen_MagLezenMaarNietSchrijven()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();
        var email = PortfolioApiFactory.NieuwEmail("flow");
        var wachtwoord = PortfolioApiFactory.NieuwWachtwoord();
        await client.PostAsJsonAsync("/auth/register", new RegisterDto { Email = email, Wachtwoord = wachtwoord });
        await PortfolioApiFactory.LogInAsync(client, email, wachtwoord);

        // Act
        var lezen = await client.GetAsync("/projects");
        var schrijven = await client.PostAsJsonAsync("/projects", Project());

        // Assert
        Assert.Equal(HttpStatusCode.OK, lezen.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, schrijven.StatusCode);
    }

    [Fact]
    public async Task RolWijziging_WordtPasActiefNaOpnieuwInloggen()
    {
        // Arrange: Gast logt in, daarna krijgt hij in de database de rol Editor
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.MaakAnoniemeClient();
        await PortfolioApiFactory.LogInAsync(client, email, wachtwoord);
        await _factory.VoegRolToeAsync(email, Roles.Editor);

        // Act 1: met het oude cookie schrijven
        var metOudCookie = await client.PostAsJsonAsync("/projects", Project());

        // Act 2: opnieuw inloggen en nog eens schrijven
        await client.PostAsync("/auth/logout", null);
        await PortfolioApiFactory.LogInAsync(client, email, wachtwoord);
        var naOpnieuwInloggen = await client.PostAsJsonAsync("/projects", Project());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, metOudCookie.StatusCode);
        Assert.Equal(HttpStatusCode.Created, naOpnieuwInloggen.StatusCode);
    }
}
