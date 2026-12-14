using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AquaWatch.Data.Design;

/// <summary>
/// Lets <c>dotnet ef</c> create the context at design time. The connection string comes from the environment, never from source code.
/// </summary>
public sealed class AquaWatchDbContextFactory : IDesignTimeDbContextFactory<AquaWatchDbContext>
{
    /// <summary>Environment variable that holds the connection string.</summary>
    public const string ConnectionStringVariable = "ConnectionStrings__AquaWatch";

    /// <inheritdoc />
    public AquaWatchDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Set the {ConnectionStringVariable} environment variable before running dotnet ef. " +
                "Example (PowerShell): $env:ConnectionStrings__AquaWatch = \"Server=(localdb)\\MSSQLLocalDB;Database=AquaWatch;Integrated Security=true;TrustServerCertificate=true\"");
        }

        var options = new DbContextOptionsBuilder<AquaWatchDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AquaWatchDbContext(options);
    }
}
