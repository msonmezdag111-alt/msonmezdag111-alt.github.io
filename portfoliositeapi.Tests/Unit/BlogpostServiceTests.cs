using Portfoliositeapi.DTOs;
using portfoliositeapi.Models;
using portfoliositeapi.Services;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Unit;

/// <summary>
/// Unit tests voor de CRUD-logica in BlogpostService. Elke test krijgt een eigen, lege database.
/// </summary>
public class BlogpostServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly BlogpostService _service;

    public BlogpostServiceTests()
    {
        _service = new BlogpostService(_database.Context);
    }

    public void Dispose() => _database.Dispose();

    private async Task<Blogpost> VoegBlogpostToeAsync(string titel)
    {
        var blogpost = new Blogpost { Titel = titel, Inhoud = "Inhoud van " + titel };
        _database.Context.Blogposts.Add(blogpost);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();
        return blogpost;
    }

    [Fact]
    public async Task GetAll_LegeDatabase_GeeftLegeLijst()
    {
        // Arrange: lege database uit de constructor

        // Act
        var resultaat = await _service.GetAll();

        // Assert
        Assert.Empty(resultaat);
    }

    [Fact]
    public async Task GetAll_MetBlogposts_GeeftAlleBlogpostsAlsDto()
    {
        // Arrange
        await VoegBlogpostToeAsync("Eerste post");
        await VoegBlogpostToeAsync("Tweede post");

        // Act
        var resultaat = await _service.GetAll();

        // Assert
        Assert.Equal(2, resultaat.Count);
        Assert.Contains(resultaat, b => b.Titel == "Eerste post" && b.Inhoud == "Inhoud van Eerste post");
        Assert.Contains(resultaat, b => b.Titel == "Tweede post");
    }

    [Fact]
    public async Task GetById_BestaandId_GeeftBlogpost()
    {
        // Arrange
        var bestaand = await VoegBlogpostToeAsync("Over mij");

        // Act
        var resultaat = await _service.GetById(bestaand.Id);

        // Assert
        Assert.NotNull(resultaat);
        Assert.Equal(bestaand.Id, resultaat.Id);
        Assert.Equal("Over mij", resultaat.Titel);
        Assert.Equal("Inhoud van Over mij", resultaat.Inhoud);
    }

    [Fact]
    public async Task GetById_OnbekendId_GeeftNull()
    {
        // Arrange
        const int onbekendId = 999;

        // Act
        var resultaat = await _service.GetById(onbekendId);

        // Assert
        Assert.Null(resultaat);
    }

    [Fact]
    public async Task Create_GeldigeDto_SlaatBlogpostOpEnGeeftDtoMetId()
    {
        // Arrange
        var dto = new CreateBlogpostDto { Titel = "Nieuwe post", Inhoud = "Tekst" };

        // Act
        var resultaat = await _service.Create(dto);

        // Assert
        Assert.True(resultaat.Id > 0);
        Assert.Equal("Nieuwe post", resultaat.Titel);

        await using var controle = _database.NieuweContext();
        var opgeslagen = await controle.Blogposts.FindAsync(resultaat.Id);
        Assert.NotNull(opgeslagen);
        Assert.Equal("Tekst", opgeslagen.Inhoud);
    }

    [Fact]
    public async Task Update_BestaandId_WijzigtTitelEnInhoud()
    {
        // Arrange
        var bestaand = await VoegBlogpostToeAsync("Oud");
        var dto = new UpdateBlogpostDto { Titel = "Nieuw", Inhoud = "Nieuwe inhoud" };

        // Act
        var resultaat = await _service.Update(bestaand.Id, dto);

        // Assert
        Assert.NotNull(resultaat);
        Assert.Equal("Nieuw", resultaat.Titel);

        await using var controle = _database.NieuweContext();
        var opgeslagen = await controle.Blogposts.FindAsync(bestaand.Id);
        Assert.NotNull(opgeslagen);
        Assert.Equal("Nieuw", opgeslagen.Titel);
        Assert.Equal("Nieuwe inhoud", opgeslagen.Inhoud);
    }

    [Fact]
    public async Task Update_OnbekendId_GeeftNull()
    {
        // Arrange
        var dto = new UpdateBlogpostDto { Titel = "X", Inhoud = "Y" };

        // Act
        var resultaat = await _service.Update(999, dto);

        // Assert
        Assert.Null(resultaat);
        await using var controle = _database.NieuweContext();
        Assert.Empty(controle.Blogposts);
    }

    [Fact]
    public async Task Delete_BestaandId_VerwijdertBlogpostEnGeeftTrue()
    {
        // Arrange
        var bestaand = await VoegBlogpostToeAsync("Weg ermee");

        // Act
        var resultaat = await _service.Delete(bestaand.Id);

        // Assert
        Assert.True(resultaat);
        await using var controle = _database.NieuweContext();
        Assert.Null(await controle.Blogposts.FindAsync(bestaand.Id));
    }

    [Fact]
    public async Task Delete_OnbekendId_GeeftFalse()
    {
        // Arrange
        await VoegBlogpostToeAsync("Blijft staan");

        // Act
        var resultaat = await _service.Delete(999);

        // Assert
        Assert.False(resultaat);
        await using var controle = _database.NieuweContext();
        Assert.Single(controle.Blogposts);
    }
}
