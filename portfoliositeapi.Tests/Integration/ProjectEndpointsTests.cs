using System.Net;
using System.Net.Http.Json;
using portfoliositeapi.Auth;
using portfoliositeapi.DTOs;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Integration;

/// <summary>
/// Integratietests voor /projects: echte HTTP-verzoeken, echte Identity-login en echte autorisatie.
/// </summary>
public class ProjectEndpointsTests : IClassFixture<PortfolioApiFactory>
{
    private const int OnbekendId = 999_999;
    private readonly PortfolioApiFactory _factory;

    public ProjectEndpointsTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static CreateProjectDto NieuwProject() => new()
    {
        Titel = "Nieuw via API",
        Beschrijving = "Aangemaakt in een test",
        Categorie = "Web",
        GitHubUrl = "https://github.com/voorbeeld/nieuw"
    };

    private static UpdateProjectDto GewijzigdProject() => new()
    {
        Titel = "Gewijzigd via API",
        Beschrijving = "Aangepast in een test",
        Categorie = "Game",
        GitHubUrl = "https://github.com/voorbeeld/gewijzigd",
        Datum = "2026-12"
    };

    private static Task<HttpResponseMessage> StuurSchrijfverzoekAsync(HttpClient client, string methode, int id)
    {
        return methode switch
        {
            "POST" => client.PostAsJsonAsync("/projects", NieuwProject()),
            "PUT" => client.PutAsJsonAsync($"/projects/{id}", GewijzigdProject()),
            "DELETE" => client.DeleteAsync($"/projects/{id}"),
            _ => throw new ArgumentOutOfRangeException(nameof(methode))
        };
    }

    // ---------- Lezen: iedereen ----------

    [Theory]
    [InlineData(PortfolioApiFactory.Anoniem)]
    [InlineData(Roles.Gast)]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task GetAll_IedereGebruiker_Geeft200MetProjecten(string rol)
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Zichtbaar voor " + rol);
        var client = await _factory.MaakClientAlsAsync(rol);

        // Act
        var response = await client.GetAsync("/projects");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var projecten = await response.Content.ReadFromJsonAsync<List<ProjectDto>>();
        Assert.NotNull(projecten);
        Assert.Contains(projecten, p => p.Id == id && p.Titel == "Zichtbaar voor " + rol);
    }

    [Fact]
    public async Task GetById_BestaandId_ZonderAanmelding_Geeft200MetProject()
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Detailproject");
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await client.GetAsync($"/projects/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var project = await response.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.NotNull(project);
        Assert.Equal(id, project.Id);
        Assert.Equal("Detailproject", project.Titel);
    }

    [Fact]
    public async Task GetById_OnbekendId_Geeft404()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await client.GetAsync($"/projects/{OnbekendId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- Schrijven geweigerd ----------

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Schrijfverzoek_ZonderAanmelding_Geeft401EnWijzigtNiets(string methode)
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Origineel");
        var aantalVoor = await _factory.TelProjectenAsync();
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await StuurSchrijfverzoekAsync(client, methode, id);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(aantalVoor, await _factory.TelProjectenAsync());
        var project = await _factory.ZoekProjectAsync(id);
        Assert.NotNull(project);
        Assert.Equal("Origineel", project.Titel);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Schrijfverzoek_AlsGast_Geeft403EnWijzigtNiets(string methode)
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Origineel");
        var aantalVoor = await _factory.TelProjectenAsync();
        var client = await _factory.MaakClientAlsAsync(Roles.Gast);

        // Act
        var response = await StuurSchrijfverzoekAsync(client, methode, id);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(aantalVoor, await _factory.TelProjectenAsync());
        var project = await _factory.ZoekProjectAsync(id);
        Assert.NotNull(project);
        Assert.Equal("Origineel", project.Titel);
    }

    // ---------- Schrijven toegestaan (Editor en Admin) ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Post_AlsEditorOfAdmin_Geeft201EnSlaatProjectOp(string rol)
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(rol);
        var dto = NieuwProject();

        // Act
        var response = await client.PostAsJsonAsync("/projects", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var aangemaakt = await response.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.NotNull(aangemaakt);
        Assert.Equal($"/projects/{aangemaakt.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(dto.Titel, aangemaakt.Titel);

        var opgeslagen = await _factory.ZoekProjectAsync(aangemaakt.Id);
        Assert.NotNull(opgeslagen);
        Assert.Equal(dto.GitHubUrl, opgeslagen.GitHubUrl);
    }

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Put_BestaandId_AlsEditorOfAdmin_Geeft200EnWijzigtProject(string rol)
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Te wijzigen");
        var client = await _factory.MaakClientAlsAsync(rol);
        var dto = GewijzigdProject();

        // Act
        var response = await client.PutAsJsonAsync($"/projects/{id}", dto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gewijzigd = await response.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.NotNull(gewijzigd);
        Assert.Equal(dto.Titel, gewijzigd.Titel);

        var opgeslagen = await _factory.ZoekProjectAsync(id);
        Assert.NotNull(opgeslagen);
        Assert.Equal(dto.Titel, opgeslagen.Titel);
        Assert.Equal(dto.Categorie, opgeslagen.Categorie);
        Assert.Equal(dto.Datum, opgeslagen.Datum);
    }

    [Fact]
    public async Task Put_OnbekendId_AlsEditor_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);

        // Act
        var response = await client.PutAsJsonAsync($"/projects/{OnbekendId}", GewijzigdProject());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Delete_BestaandId_AlsEditorOfAdmin_Geeft204EnVerwijdertProject(string rol)
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Te verwijderen");
        var client = await _factory.MaakClientAlsAsync(rol);

        // Act
        var response = await client.DeleteAsync($"/projects/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await _factory.ZoekProjectAsync(id));
    }

    [Fact]
    public async Task Delete_OnbekendId_AlsEditor_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);

        // Act
        var response = await client.DeleteAsync($"/projects/{OnbekendId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_LegeTitelEnBeschrijving_AlsEditor_Geeft400MetVeldfouten()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);
        var dto = new CreateProjectDto { Titel = "", Beschrijving = " ", Categorie = "Web", GitHubUrl = "geen-url" };

        // Act
        var response = await client.PostAsJsonAsync("/projects", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"titel\"", body);
        Assert.Contains("\"beschrijving\"", body);
        Assert.Contains("\"gitHubUrl\"", body);
    }

    [Fact]
    public async Task Put_LegeTitel_AlsEditor_Geeft400EnWijzigtNiets()
    {
        // Arrange
        var id = await _factory.VoegProjectToeAsync("Blijft staan");
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);
        var dto = GewijzigdProject();
        dto.Titel = "";

        // Act
        var response = await client.PutAsJsonAsync($"/projects/{id}", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var opgeslagen = await _factory.ZoekProjectAsync(id);
        Assert.NotNull(opgeslagen);
        Assert.Equal("Blijft staan", opgeslagen.Titel);
    }
}
