using System.Data.Common;
using AquaWatch.Core.Services;
using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AquaWatch.UI.Services;

/// <summary>Applies pending EF Core migrations at startup and reports clearly when the database cannot be reached.</summary>
public sealed class DatabaseInitializer(
    IDbContextFactory<AquaWatchDbContext> contextFactory,
    IDialogService dialogs,
    ILogger<DatabaseInitializer> logger)
{
    /// <summary>Runs migrations. Returns false when the database is unreachable, after showing a message.</summary>
    public async Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            await db.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Database schema is up to date");
            return true;
        }
        catch (DbException exception)
        {
            logger.LogError(exception, "Database is unreachable or the migration failed");
            await dialogs.ShowErrorAsync(
                "Database unavailable",
                "AquaWatch could not reach its SQL Server database. Check ConnectionStrings:AquaWatch in appsettings.json and that SQL Server LocalDB is running. The app will now close.");
            return false;
        }
    }
}
