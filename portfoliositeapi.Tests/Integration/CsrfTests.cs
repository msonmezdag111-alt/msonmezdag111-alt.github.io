using System.Net;
using System.Net.Http.Json;
using portfoliositeapi.Auth;
using portfoliositeapi.DTOs;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Integration;

/// <summary>
/// Controleert dat schrijvende verzoeken zonder geldig CSRF-token worden geweigerd.
/// </summary>
public class CsrfTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public CsrfTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_ZonderCsrfToken_Geeft400()
    {
        // Arrange
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Editor);
        var client = _factory.MaakClientZonderCsrf();

        // Act
        var response = await client.PostAsJsonAsync("/auth/login", new LoginDto { Email = email, Wachtwoord = wachtwoord });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Verwijderen_AlsEditorMetVerkeerdToken_Geeft400EnBlijftBestaan()
    {
        // Arrange: aanmelden met een geldig token, daarna een verzonnen token meesturen
        var id = await _factory.VoegProjectToeAsync("Mag niet verdwijnen");
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/projects/{id}");
        request.Headers.Add("X-XSRF-TOKEN", "verzonnen-token");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(await _factory.ZoekProjectAsync(id));
    }
}
