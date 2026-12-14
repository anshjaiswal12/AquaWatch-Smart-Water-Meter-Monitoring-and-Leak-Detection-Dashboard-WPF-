using AquaWatch.Core.Repositories;
using AquaWatch.Data.Persistence;
using AquaWatch.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AquaWatch.Data.DependencyInjection;

/// <summary>Registers the data layer. This is the one place that connects repository interfaces to EF Core classes (Dependency Injection).</summary>
public static class DataServiceCollectionExtensions
{
    /// <summary>Registers the data layer on SQL Server.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="connectionString">SQL Server connection string, read from configuration by the caller.</param>
    public static IServiceCollection AddDataLayer(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        return services.AddDataLayer(options => options.UseSqlServer(connectionString));
    }

    /// <summary>
    /// Registers the data layer with any EF Core provider. Tests use this overload with SQLite in-memory.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configureProvider">Chooses the EF Core database provider.</param>
    public static IServiceCollection AddDataLayer(this IServiceCollection services, Action<DbContextOptionsBuilder> configureProvider)
    {
        // Repositories are stateless (they only hold the singleton factory), so singletons are safe here and avoid captive-dependency errors.
        services.AddDbContextFactory<AquaWatchDbContext>(configureProvider);
        services.AddSingleton<IZoneRepository, ZoneRepository>();
        services.AddSingleton<IMeterRepository, MeterRepository>();
        services.AddSingleton<IReadingRepository, ReadingRepository>();
        services.AddSingleton<IAlertRepository, AlertRepository>();
        return services;
    }
}
