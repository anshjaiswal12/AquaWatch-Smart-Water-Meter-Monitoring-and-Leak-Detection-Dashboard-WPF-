using System.IO;
using AquaWatch.Core.Anomaly;
using AquaWatch.Core.Options;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.Core.Time;
using AquaWatch.Data.DependencyInjection;
using AquaWatch.UI.Navigation;
using AquaWatch.UI.Services;
using AquaWatch.UI.ViewModels;
using AquaWatch.UI.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AquaWatch.UI.Composition;

/// <summary>
/// The composition root for the desktop app. Every concrete type is chosen here, and everything else receives its
/// dependencies through constructors (Dependency Inversion). Nothing outside this method calls <c>new</c> on a service.
/// </summary>
public static class UiServiceCollectionExtensions
{
    /// <summary>Registers options, the data layer, anomaly detection, navigation, services and view models.</summary>
    public static IServiceCollection AddAquaWatchUi(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AquaWatch")
            ?? throw new InvalidOperationException("ConnectionStrings:AquaWatch is not configured.");

        // Options pattern: each section is bound once. Plain option objects are then passed to classes that must not depend on Microsoft.Extensions.Options.
        services.Configure<MeterFeedOptions>(configuration.GetSection(MeterFeedOptions.SectionName));
        services.Configure<AnomalyDetectionOptions>(configuration.GetSection(AnomalyDetectionOptions.SectionName));
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<AnomalyDetectionOptions>>().Value);

        services.AddSingleton<IClock, SystemClock>();
        services.AddDataLayer(connectionString);

        // Strategy: each rule is one registration. Adding a rule means adding one line here.
        services.AddSingleton<IAnomalyRule>(sp => new NightTimeContinuousFlowRule(sp.GetRequiredService<AnomalyDetectionOptions>()));
        services.AddSingleton<IAnomalyRule>(sp => new UsageSpikeRule(sp.GetRequiredService<AnomalyDetectionOptions>()));
        services.AddSingleton<IAnomalyDetectionService, AnomalyDetectionService>();

        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<IMeterEditorService, WpfMeterEditorService>();
        services.AddSingleton<IThemeSettingsStore>(_ => new ThemeSettingsStore(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AquaWatch", "settings.json")));
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<DatabaseInitializer>();

        services.AddSingleton<IViewModelFactory, ViewModelFactory>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<MetersViewModel>();
        services.AddSingleton<AlertsViewModel>();
        services.AddSingleton<ReportsViewModel>();
        services.AddSingleton<MainViewModel>();

        services.AddSingleton<MainWindow>();
        return services;
    }
}
