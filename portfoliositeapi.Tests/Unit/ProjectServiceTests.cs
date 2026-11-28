using portfoliositeapi.DTOs;
using portfoliositeapi.Models;
using portfoliositeapi.Services;
using portfoliositeapi.Tests.Helpers;

namespace portfoliositeapi.Tests.Unit;

/// <summary>
/// Unit tests voor de CRUD-logica in ProjectService. Elke test krijgt een eigen, lege database.
/// </summary>
public class ProjectServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly ProjectService _service;

    public ProjectServiceTests()
    {
        _service = new ProjectService(_database.Context);
    }

    public void Dispose() => _database.Dispose();

    private async Task<Project> VoegProjectToeAsync(string titel)
    {
        var project = new Project
        {
            Titel = titel,
            Beschrijving = "Beschrijving",
            Categorie = "Web",
            GitHubUrl = "https://github.com/voorbeeld/repo",
            Datum = "2026-11"
        };
        _database.Context.Projects.Add(project);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();
        return project;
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
    public async Task GetAll_MetProjecten_GeeftAlleProjectenAlsDto()
    {
        // Arrange
        await VoegProjectToeAsync("Project A");
        await VoegProjectToeAsync("Project B");

        // Act
        var resultaat = await _service.GetAll();

        // Assert
        Assert.Equal(2, resultaat.Count);
        Assert.Contains(resultaat, p => p.Titel == "Project A");
        Assert.Contains(resultaat, p => p.Titel == "Project B");
    }

    [Fact]
    public async Task GetById_BestaandId_GeeftProjectMetAlleVelden()
    {
        // Arrange
        var bestaand = await VoegProjectToeAsync("Portfolio");

        // Act
        var resultaat = await _service.GetById(bestaand.Id);

        // Assert
        Assert.NotNull(resultaat);
        Assert.Equal(bestaand.Id, resultaat.Id);
        Assert.Equal("Portfolio", resultaat.Titel);
        Assert.Equal("Beschrijving", resultaat.Beschrijving);
        Assert.Equal("Web", resultaat.Categorie);
        Assert.Equal("https://github.com/voorbeeld/repo", resultaat.GitHubUrl);
        Assert.Equal("2026-11", resultaat.Datum);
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
    public async Task Create_GeldigeDto_SlaatProjectOpEnGeeftDtoMetId()
    {
        // Arrange
        var dto = new CreateProjectDto
        {
            Titel = "Nieuw",
            Beschrijving = "Nieuwe beschrijving",
            Categorie = "Game",
            GitHubUrl = "https://github.com/voorbeeld/nieuw"
        };

        // Act
        var resultaat = await _service.Create(dto);

        // Assert
        Assert.True(resultaat.Id > 0);
        Assert.Equal("Nieuw", resultaat.Titel);
        Assert.Equal("", resultaat.Datum); // Create zet de datum leeg

        await using var controle = _database.NieuweContext();
        var opgeslagen = await controle.Projects.FindAsync(resultaat.Id);
        Assert.NotNull(opgeslagen);
        Assert.Equal("Game", opgeslagen.Categorie);
        Assert.Equal("https://github.com/voorbeeld/nieuw", opgeslagen.GitHubUrl);
    }

    [Fact]
    public async Task Update_BestaandId_WijzigtAlleVeldenEnGeeftDto()
    {
        // Arrange
        var bestaand = await VoegProjectToeAsync("Oud");
        var dto = new UpdateProjectDto
        {
            Titel = "Gewijzigd",
            Beschrijving = "Andere beschrijving",
            Categorie = "Mobiel",
            GitHubUrl = "https://github.com/voorbeeld/gewijzigd",
            Datum = "2026-12"
        };

        // Act
        var resultaat = await _service.Update(bestaand.Id, dto);

        // Assert
        Assert.NotNull(resultaat);
        Assert.Equal("Gewijzigd", resultaat.Titel);

        await using var controle = _database.NieuweContext();
        var opgeslagen = await controle.Projects.FindAsync(bestaand.Id);
        Assert.NotNull(opgeslagen);
        Assert.Equal("Gewijzigd", opgeslagen.Titel);
        Assert.Equal("Andere beschrijving", opgeslagen.Beschrijving);
        Assert.Equal("Mobiel", opgeslagen.Categorie);
        Assert.Equal("https://github.com/voorbeeld/gewijzigd", opgeslagen.GitHubUrl);
        Assert.Equal("2026-12", opgeslagen.Datum);
    }

    [Fact]
    public async Task Update_OnbekendId_GeeftNullEnMaaktNietsAan()
    {
        // Arrange
        var dto = new UpdateProjectDto { Titel = "Bestaat niet" };

        // Act
        var resultaat = await _service.Update(999, dto);

        // Assert
        Assert.Null(resultaat);
        await using var controle = _database.NieuweContext();
        Assert.Empty(controle.Projects);
    }

    [Fact]
    public async Task Delete_BestaandId_VerwijdertProjectEnGeeftTrue()
    {
        // Arrange
        var bestaand = await VoegProjectToeAsync("Weg ermee");

        // Act
        var resultaat = await _service.Delete(bestaand.Id);

        // Assert
        Assert.True(resultaat);
        await using var controle = _database.NieuweContext();
        Assert.Null(await controle.Projects.FindAsync(bestaand.Id));
    }

    [Fact]
    public async Task Delete_OnbekendId_GeeftFalseEnLaatAndereProjectenStaan()
    {
        // Arrange
        await VoegProjectToeAsync("Blijft staan");

        // Act
        var resultaat = await _service.Delete(999);

        // Assert
        Assert.False(resultaat);
        await using var controle = _database.NieuweContext();
        Assert.Single(controle.Projects);
    }
}
