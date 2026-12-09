using System.Net;
using System.Net.Http.Json;
using portfoliositeapi.Auth;
using Portfoliositeapi.DTOs;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Integration;

/// <summary>
/// Integratietests voor /blogposts: echte HTTP-verzoeken, echte Identity-login en echte autorisatie.
/// </summary>
public class BlogpostEndpointsTests : IClassFixture<PortfolioApiFactory>
{
    private const int OnbekendId = 999_999;
    private readonly PortfolioApiFactory _factory;

    public BlogpostEndpointsTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static CreateBlogpostDto NieuweBlogpost() => new()
    {
        Titel = "Nieuw via API",
        Inhoud = "Aangemaakt in een test"
    };

    private static UpdateBlogpostDto GewijzigdeBlogpost() => new()
    {
        Titel = "Gewijzigd via API",
        Inhoud = "Aangepast in een test"
    };

    private static Task<HttpResponseMessage> StuurSchrijfverzoekAsync(HttpClient client, string methode, int id)
    {
        return methode switch
        {
            "POST" => client.PostAsJsonAsync("/blogposts", NieuweBlogpost()),
            "PUT" => client.PutAsJsonAsync($"/blogposts/{id}", GewijzigdeBlogpost()),
            "DELETE" => client.DeleteAsync($"/blogposts/{id}"),
            _ => throw new ArgumentOutOfRangeException(nameof(methode))
        };
    }

    // ---------- Lezen: iedereen ----------

    [Theory]
    [InlineData(PortfolioApiFactory.Anoniem)]
    [InlineData(Roles.Gast)]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task GetAll_IedereGebruiker_Geeft200MetBlogposts(string rol)
    {
        // Arrange
        var id = await _factory.VoegBlogpostToeAsync("Zichtbaar voor " + rol);
        var client = await _factory.MaakClientAlsAsync(rol);

        // Act
        var response = await client.GetAsync("/blogposts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var blogposts = await response.Content.ReadFromJsonAsync<List<BlogpostDto>>();
        Assert.NotNull(blogposts);
        Assert.Contains(blogposts, p => p.Id == id && p.Titel == "Zichtbaar voor " + rol);
    }

    [Fact]
    public async Task GetById_BestaandId_ZonderAanmelding_Geeft200MetBlogpost()
    {
        // Arrange
        var id = await _factory.VoegBlogpostToeAsync("Detailblogpost");
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await client.GetAsync($"/blogposts/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var blogpost = await response.Content.ReadFromJsonAsync<BlogpostDto>();
        Assert.NotNull(blogpost);
        Assert.Equal(id, blogpost.Id);
        Assert.Equal("Detailblogpost", blogpost.Titel);
    }

    [Fact]
    public async Task GetById_OnbekendId_Geeft404()
    {
        // Arrange
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await client.GetAsync($"/blogposts/{OnbekendId}");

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
        var id = await _factory.VoegBlogpostToeAsync("Origineel");
        var aantalVoor = await _factory.TelBlogpostsAsync();
        var client = _factory.MaakAnoniemeClient();

        // Act
        var response = await StuurSchrijfverzoekAsync(client, methode, id);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(aantalVoor, await _factory.TelBlogpostsAsync());
        var blogpost = await _factory.ZoekBlogpostAsync(id);
        Assert.NotNull(blogpost);
        Assert.Equal("Origineel", blogpost.Titel);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Schrijfverzoek_AlsGast_Geeft403EnWijzigtNiets(string methode)
    {
        // Arrange
        var id = await _factory.VoegBlogpostToeAsync("Origineel");
        var aantalVoor = await _factory.TelBlogpostsAsync();
        var client = await _factory.MaakClientAlsAsync(Roles.Gast);

        // Act
        var response = await StuurSchrijfverzoekAsync(client, methode, id);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(aantalVoor, await _factory.TelBlogpostsAsync());
        var blogpost = await _factory.ZoekBlogpostAsync(id);
        Assert.NotNull(blogpost);
        Assert.Equal("Origineel", blogpost.Titel);
    }

    // ---------- Schrijven toegestaan (Editor en Admin) ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Post_AlsEditorOfAdmin_Geeft201EnSlaatBlogpostOp(string rol)
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(rol);
        var dto = NieuweBlogpost();

        // Act
        var response = await client.PostAsJsonAsync("/blogposts", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var aangemaakt = await response.Content.ReadFromJsonAsync<BlogpostDto>();
        Assert.NotNull(aangemaakt);
        Assert.Equal($"/blogposts/{aangemaakt.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(dto.Titel, aangemaakt.Titel);

        var opgeslagen = await _factory.ZoekBlogpostAsync(aangemaakt.Id);
        Assert.NotNull(opgeslagen);
        Assert.Equal(dto.Inhoud, opgeslagen.Inhoud);
    }

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Put_BestaandId_AlsEditorOfAdmin_Geeft200EnWijzigtBlogpost(string rol)
    {
        // Arrange
        var id = await _factory.VoegBlogpostToeAsync("Te wijzigen");
        var client = await _factory.MaakClientAlsAsync(rol);
        var dto = GewijzigdeBlogpost();

        // Act
        var response = await client.PutAsJsonAsync($"/blogposts/{id}", dto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gewijzigd = await response.Content.ReadFromJsonAsync<BlogpostDto>();
        Assert.NotNull(gewijzigd);
        Assert.Equal(dto.Titel, gewijzigd.Titel);

        var opgeslagen = await _factory.ZoekBlogpostAsync(id);
        Assert.NotNull(opgeslagen);
        Assert.Equal(dto.Titel, opgeslagen.Titel);
        Assert.Equal(dto.Inhoud, opgeslagen.Inhoud);
    }

    [Fact]
    public async Task Put_OnbekendId_AlsEditor_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);

        // Act
        var response = await client.PutAsJsonAsync($"/blogposts/{OnbekendId}", GewijzigdeBlogpost());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Delete_BestaandId_AlsEditorOfAdmin_Geeft204EnVerwijdertBlogpost(string rol)
    {
        // Arrange
        var id = await _factory.VoegBlogpostToeAsync("Te verwijderen");
        var client = await _factory.MaakClientAlsAsync(rol);

        // Act
        var response = await client.DeleteAsync($"/blogposts/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await _factory.ZoekBlogpostAsync(id));
    }

    [Fact]
    public async Task Delete_OnbekendId_AlsEditor_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);

        // Act
        var response = await client.DeleteAsync($"/blogposts/{OnbekendId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_LegeTitelEnInhoud_AlsEditor_Geeft400MetVeldfouten()
    {
        // Arrange
        var client = await _factory.MaakClientAlsAsync(Roles.Editor);
        var dto = new CreateBlogpostDto { Titel = "", Inhoud = "" };

        // Act
        var response = await client.PostAsJsonAsync("/blogposts", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"titel\"", body);
        Assert.Contains("\"inhoud\"", body);
    }
}
