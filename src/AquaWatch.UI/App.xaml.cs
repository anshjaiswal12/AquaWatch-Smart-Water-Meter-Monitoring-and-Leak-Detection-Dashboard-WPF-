using System.IO;
using System.Windows;
using System.Windows.Threading;
using AquaWatch.UI.Composition;
using AquaWatch.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace AquaWatch.UI;

/// <summary>
/// WPF entry point and composition root host. The generic host builds the DI container, reads configuration, and runs logging.
/// Startup: build host, start host, apply migrations, resolve the main window, show it.
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    /// <summary>
    /// Runs at startup. It is <c>async void</c> only because WPF calls <c>OnStartup</c> as an event; every exception is caught here.
    /// </summary>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            _host = BuildHost();

            // The database must be ready before hosted services start, so the feed worker's first sync finds its tables.
            var initializer = _host.Services.GetRequiredService<Services.DatabaseInitializer>();
            if (!await initializer.InitializeAsync())
            {
                Shutdown(1);
                return;
            }

            // Resolve the alert notifier before the first sync, so alerts from that sync are counted and shown.
            _host.Services.GetRequiredService<Services.IAlertNotifier>();

            await _host.StartAsync();

            // Restore the saved theme before any window is shown, so the first frame already uses it.
            var themes = _host.Services.GetRequiredService<Services.IThemeService>();
            themes.Apply(themes.Current);

            var window = _host.Services.GetRequiredService<MainWindow>();
            window.DataContext = _host.Services.GetRequiredService<MainViewModel>();
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "AquaWatch failed to start");
            MessageBox.Show(
                "AquaWatch could not start. Details were written to the log file.",
                "AquaWatch",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            // Shutdown is synchronous here, and this only runs once the window has closed.
            _host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            _host.Dispose();
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static IHost BuildHost()
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AquaWatch",
            "logs");

        return Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .UseSerilog((_, configuration) => configuration
                .MinimumLevel.Information()
                .WriteTo.File(
                    Path.Combine(logDirectory, "aquawatch-.log"),
                    rollingInterval: Serilog.RollingInterval.Day))
            .ConfigureServices((context, services) => services.AddAquaWatchUi(context.Configuration))
            .Build();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _host?.Services.GetService<ILogger<App>>()?.LogError(e.Exception, "Unhandled UI exception");
        MessageBox.Show(
            "Something went wrong. The error has been logged. AquaWatch will keep running where it can.",
            "AquaWatch",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Log.Fatal(e.ExceptionObject as Exception, "Unhandled exception outside the UI thread");
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _host?.Services.GetService<ILogger<App>>()?.LogError(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }
}
