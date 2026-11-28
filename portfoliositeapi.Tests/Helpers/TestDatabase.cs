using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Portfoliositeapi.Data;

namespace portfoliositeapi.Tests.Helpers;

/// <summary>
/// Een lege SQLite-database in het geheugen, per test opnieuw aangemaakt.
/// SQLite is relationeel (net als SQL Server), dus constraints worden echt gecontroleerd.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(_options);
        Context.Database.EnsureCreated();
    }

    /// <summary>De context die de service onder test gebruikt.</summary>
    public AppDbContext Context { get; }

    /// <summary>Een losse context om te controleren wat er echt in de database staat.</summary>
    public AppDbContext NieuweContext() => new(_options);

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
