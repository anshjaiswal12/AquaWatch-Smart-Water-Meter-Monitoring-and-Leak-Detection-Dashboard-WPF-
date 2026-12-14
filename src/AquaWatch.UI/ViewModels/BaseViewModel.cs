using CommunityToolkit.Mvvm.ComponentModel;

namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Shared state for every view model: whether work is running, the last error to show the user, and validation support
/// (<see cref="ObservableValidator"/>), which lets forms use data annotations.
/// </summary>
public abstract partial class BaseViewModel : ObservableValidator
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;
}
