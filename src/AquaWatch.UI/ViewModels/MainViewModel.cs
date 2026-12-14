using AquaWatch.Core.Enums;
using AquaWatch.Core.Services;
using AquaWatch.UI.Models;
using AquaWatch.UI.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AquaWatch.UI.ViewModels;

/// <summary>Shell view model: owns the visible screen, the navigation commands, and the status bar state.</summary>
public sealed partial class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigation;
    private readonly IViewModelFactory _viewModels;

    [ObservableProperty]
    private BaseViewModel? _currentViewModel;

    [ObservableProperty]
    private ApiConnectionState _connectionState = ApiConnectionState.Unknown;

    [ObservableProperty]
    private DateTime? _lastSyncUtc;

    /// <summary>Creates the shell and shows the starting screen.</summary>
    public MainViewModel(INavigationService navigation, IViewModelFactory viewModels)
    {
        _navigation = navigation;
        _viewModels = viewModels;
        _navigation.Navigated += OnNavigated;
        ShowView(_navigation.CurrentView);
    }

    /// <summary>Text for the status bar: when data was last synced from the feed.</summary>
    public string LastSyncText => LastSyncUtc is { } synced
        ? $"Last sync: {synced:yyyy-MM-dd HH:mm:ss} UTC"
        : "Last sync: never";

    partial void OnLastSyncUtcChanged(DateTime? value) => OnPropertyChanged(nameof(LastSyncText));

    [RelayCommand]
    private void Navigate(AppView view) => _navigation.NavigateTo(view);

    private void OnNavigated(object? sender, AppView view) => ShowView(view);

    private void ShowView(AppView view) => CurrentViewModel = _viewModels.Create(view);
}
