using AquaWatch.Core.Enums;
using AquaWatch.Core.Services;
using AquaWatch.UI.Models;
using AquaWatch.UI.Navigation;
using AquaWatch.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AquaWatch.UI.ViewModels;

/// <summary>Shell view model: owns the visible screen, the navigation commands, the theme toggle and the status bar state.</summary>
public sealed partial class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigation;
    private readonly IViewModelFactory _viewModels;
    private readonly IThemeService _themes;
    private readonly IFeedStatusMonitor _feed;

    [ObservableProperty]
    private BaseViewModel? _currentViewModel;

    [ObservableProperty]
    private AppView _selectedView;

    [ObservableProperty]
    private ApiConnectionState _connectionState = ApiConnectionState.Unknown;

    [ObservableProperty]
    private DateTime? _lastSyncUtc;

    /// <summary>Creates the shell and shows the starting screen.</summary>
    public MainViewModel(INavigationService navigation, IViewModelFactory viewModels, IThemeService themes, IFeedStatusMonitor feed)
    {
        _navigation = navigation;
        _viewModels = viewModels;
        _themes = themes;
        _feed = feed;

        ConnectionState = feed.State;
        LastSyncUtc = feed.LastSyncUtc;
        feed.Changed += (_, _) =>
        {
            ConnectionState = _feed.State;
            LastSyncUtc = _feed.LastSyncUtc;
        };
        _navigation.Navigated += OnNavigated;
        _themes.ThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeButtonText));
        ShowView(_navigation.CurrentView);
    }

    /// <summary>Text for the status bar: when data was last synced from the feed.</summary>
    public string LastSyncText => LastSyncUtc is { } synced
        ? $"Last sync: {synced:yyyy-MM-dd HH:mm:ss} UTC"
        : "Last sync: never";

    /// <summary>Label for the theme toggle: names the theme it switches to.</summary>
    public string ThemeButtonText => _themes.Current == AppTheme.Dark ? "Light theme" : "Dark theme";

    partial void OnLastSyncUtcChanged(DateTime? value) => OnPropertyChanged(nameof(LastSyncText));

    [RelayCommand]
    private void Navigate(AppView view) => _navigation.NavigateTo(view);

    [RelayCommand]
    private void ToggleTheme() =>
        _themes.Change(_themes.Current == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);

    private void OnNavigated(object? sender, AppView view) => ShowView(view);

    private void ShowView(AppView view)
    {
        SelectedView = view;
        var viewModel = _viewModels.Create(view);
        CurrentViewModel = viewModel;

        // Screens that load data are refreshed each time they are shown. The load runs in the background; errors are shown on the screen.
        if (viewModel is IActivatable activatable)
        {
            _ = activatable.ActivateAsync();
        }
    }
}
