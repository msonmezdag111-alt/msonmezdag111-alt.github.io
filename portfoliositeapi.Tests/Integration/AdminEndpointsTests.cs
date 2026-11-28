using System.Net;
using System.Net.Http.Json;
using portfoliositeapi.Auth;
using Portfoliositeapi.DTOs;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Integration;

/// <summary>
/// Integratietests voor de beheerroute POST /admin/gebruikers/{email}/editor (uitbreiding).
/// </summary>
public class AdminEndpointsTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public AdminEndpointsTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static string EditorRoute(string email) => $"/admin/gebruikers/{Uri.EscapeDataString(email)}/editor";

    [Fact]
    public async Task MaakEditor_AlsAdmin_Geeft204EnGastWordtEditor()
    {
        // Arrange
        var (gastEmail, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var admin = await _factory.MaakClientAlsAsync(Roles.Admin);

        // Act
        var response = await admin.PostAsync(EditorRoute(gastEmail), null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var rollen = await _factory.RollenVanAsync(gastEmail);
        Assert.Contains(Roles.Editor, rollen);
    }

    [Fact]
    public async Task MaakEditor_GebruikerLogtOpnieuwIn_MagDaarnaSchrijven()
    {
        // Arrange
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var admin = await _factory.MaakClientAlsAsync(Roles.Admin);
        await admin.PostAsync(EditorRoute(email), null);
        var gebruiker = _factory.MaakAnoniemeClient();

        // Act
        await PortfolioApiFactory.LogInAsync(gebruiker, email, wachtwoord);
        var response = await gebruiker.PostAsJsonAsync("/blogposts", new CreateBlogpostDto
        {
            Titel = "Eerste post als Editor",
            Inhoud = "Gelukt"
        });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task MaakEditor_GebruikerIsAlEditor_Geeft204()
    {
        // Arrange
        var (editorEmail, _) = await _factory.MaakGebruikerAsync(Roles.Editor);
        var admin = await _factory.MaakClientAlsAsync(Roles.Admin);

        // Act
        var response = await admin.PostAsync(EditorRoute(editorEmail), null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(Roles.Editor, Assert.Single(await _factory.RollenVanAsync(editorEmail)));
    }

    [Fact]
    public async Task MaakEditor_OnbekendeGebruiker_Geeft404()
    {
        // Arrange
        var admin = await _factory.MaakClientAlsAsync(Roles.Admin);

        // Act
        var response = await admin.PostAsync(EditorRoute(PortfolioApiFactory.NieuwEmail("onbekend")), null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Gast)]
    [InlineData(Roles.Editor)]
    public async Task MaakEditor_ZonderAdminRol_Geeft403(string rol)
    {
        // Arrange
        var (gastEmail, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = await _factory.MaakClientAlsAsync(rol);

        // Act
        var response = await client.PostAsync(EditorRoute(gastEmail), null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(Roles.Editor, await _factory.RollenVanAsync(gastEmail));
    }

    [Fact]
    public async Task MaakEditor_ZonderAanmelding_Geeft401()
    {
        // Arrange
        var (gastEmail, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await client.PostAsync(EditorRoute(gastEmail), null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
