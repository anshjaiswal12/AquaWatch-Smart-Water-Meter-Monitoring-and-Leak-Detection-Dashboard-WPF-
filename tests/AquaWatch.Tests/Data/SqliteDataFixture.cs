using AquaWatch.Core.Repositories;
using AquaWatch.Data.DependencyInjection;
using AquaWatch.Data.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AquaWatch.Tests.Data;

/// <summary>
/// A fresh SQLite in-memory database per test, with the real repositories resolved from DI.
/// SQLite is used instead of the EF InMemory provider because it enforces keys, unique indexes, and foreign keys like a relational database.
/// </summary>
public sealed class SqliteDataFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SqliteDataFixture()
    {
        _connection.Open();

        var services = new ServiceCollection();
        services.AddDataLayer(options => options.UseSqlite(_connection));
        Provider = services.BuildServiceProvider();

        using (var pragma = _connection.CreateCommand())
        {
            // SQLite leaves foreign keys off by default; cascade and restrict behavior only mean something with them on.
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();
        }

        using var db = Provider.GetRequiredService<IDbContextFactory<AquaWatchDbContext>>().CreateDbContext();
        db.Database.EnsureCreated();
    }

    public ServiceProvider Provider { get; }

    public IZoneRepository Zones => Provider.GetRequiredService<IZoneRepository>();

    public IMeterRepository Meters => Provider.GetRequiredService<IMeterRepository>();

    public IReadingRepository Readings => Provider.GetRequiredService<IReadingRepository>();

    public IAlertRepository Alerts => Provider.GetRequiredService<IAlertRepository>();

    public void Dispose()
    {
        Provider.Dispose();
        _connection.Dispose();
    }
}
