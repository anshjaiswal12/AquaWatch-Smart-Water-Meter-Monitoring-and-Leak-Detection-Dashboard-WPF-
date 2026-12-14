using CommunityToolkit.Mvvm.ComponentModel;

namespace AquaWatch.UI.ViewModels;

/// <summary>Shared state for every view model: whether work is running and the last error to show the user.</summary>
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;
}
