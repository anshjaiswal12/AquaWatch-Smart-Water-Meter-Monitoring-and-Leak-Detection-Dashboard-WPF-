using System.Windows.Threading;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Services;
using AquaWatch.UI.Models;
using AquaWatch.UI.Navigation;
using AquaWatch.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Shell view model: the visible screen, navigation, the theme toggle, the status bar (feed state), the alerts badge and the toast.
/// </summary>
public sealed partial class MainViewModel : BaseViewModel
{
    private static readonly TimeSpan ToastDuration = TimeSpan.FromSeconds(6);

    private readonly INavigationService _navigation;
    private readonly IViewModelFactory _viewModels;
    private readonly IThemeService _themes;
    private readonly IFeedStatusMonitor _feed;
    private readonly IAlertNotifier _alerts;
    private readonly DispatcherTimer _toastTimer;

    [ObservableProperty]
    private BaseViewModel? _currentViewModel;

    [ObservableProperty]
    private AppView _selectedView;

    [ObservableProperty]
    private ApiConnectionState _connectionState = ApiConnectionState.Unknown;

    [ObservableProperty]
    private DateTime? _lastSyncUtc;

    [ObservableProperty]
    private string? _toastText;

    [ObservableProperty]
    private bool _isToastVisible;

    /// <summary>Creates the shell and shows the starting screen.</summary>
    public MainViewModel(
        INavigationService navigation,
        IViewModelFactory viewModels,
        IThemeService themes,
        IFeedStatusMonitor feed,
        IAlertNotifier alerts)
    {
        _navigation = navigation;
        _viewModels = viewModels;
        _themes = themes;
        _feed = feed;
        _alerts = alerts;

        ConnectionState = feed.State;
        LastSyncUtc = feed.LastSyncUtc;
        feed.Changed += (_, _) =>
        {
            ConnectionState = _feed.State;
            LastSyncUtc = _feed.LastSyncUtc;
        };

        _themes.ThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeButtonText));
        _alerts.UnreadChanged += (_, _) => OnPropertyChanged(nameof(AlertsNavLabel));
        _alerts.AlertArrived += (_, alert) => ShowToast(alert);

        _toastTimer = new DispatcherTimer { Interval = ToastDuration };
        _toastTimer.Tick += (_, _) => HideToast();

        _navigation.Navigated += OnNavigated;
        ShowView(_navigation.CurrentView);
    }

    /// <summary>Text for the status bar: when data was last synced from the feed.</summary>
    public string LastSyncText => LastSyncUtc is { } synced
        ? $"Last sync: {synced:yyyy-MM-dd HH:mm:ss} UTC"
        : "Last sync: never";

    /// <summary>Label for the theme toggle: names the theme it switches to.</summary>
    public string ThemeButtonText => _themes.Current == AppTheme.Dark ? "Light theme" : "Dark theme";

    /// <summary>Label for the Alerts button, with the count of alerts not yet seen.</summary>
    public string AlertsNavLabel => _alerts.UnreadCount > 0 ? $"Alerts ({_alerts.UnreadCount})" : "Alerts";

    partial void OnLastSyncUtcChanged(DateTime? value) => OnPropertyChanged(nameof(LastSyncText));

    [RelayCommand]
    private void Navigate(AppView view) => _navigation.NavigateTo(view);

    [RelayCommand]
    private void ToggleTheme() =>
        _themes.Change(_themes.Current == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);

    [RelayCommand]
    private void DismissToast() => HideToast();

    private void OnNavigated(object? sender, AppView view) => ShowView(view);

    private void ShowView(AppView view)
    {
        SelectedView = view;

        if (view == AppView.Alerts)
        {
            _alerts.MarkAllSeen();
        }

        var viewModel = _viewModels.Create(view);
        CurrentViewModel = viewModel;

        // Screens that load data are refreshed each time they are shown. The load runs in the background; errors are shown on the screen.
        if (viewModel is IActivatable activatable)
        {
            _ = activatable.ActivateAsync();
        }
    }

    private void ShowToast(Alert alert)
    {
        ToastText = $"New {alert.Severity.ToString().ToLowerInvariant()} alert: {alert.Message}";
        IsToastVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void HideToast()
    {
        _toastTimer.Stop();
        IsToastVisible = false;
    }
}
