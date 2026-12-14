using AquaWatch.Core.Enums;
using AquaWatch.Core.Services;

namespace AquaWatch.UI.Services;

/// <summary>
/// Keeps the current screen and tells subscribers when it changes (Observer). The main view model subscribes to
/// <see cref="Navigated"/> and swaps the visible view model.
/// </summary>
public sealed class NavigationService : INavigationService
{
    /// <inheritdoc />
    public AppView CurrentView { get; private set; } = AppView.Dashboard;

    /// <inheritdoc />
    public event EventHandler<AppView>? Navigated;

    /// <inheritdoc />
    public void NavigateTo(AppView view)
    {
        if (view == CurrentView)
        {
            return;
        }

        CurrentView = view;
        Navigated?.Invoke(this, view);
    }
}
