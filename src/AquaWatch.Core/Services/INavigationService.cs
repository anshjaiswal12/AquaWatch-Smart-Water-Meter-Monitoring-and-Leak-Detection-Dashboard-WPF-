using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Services;

/// <summary>Switches the visible screen. The WPF implementation is added in Step 5.</summary>
public interface INavigationService
{
    /// <summary>The screen that is currently shown.</summary>
    AppView CurrentView { get; }

    /// <summary>Raised after the visible screen changes (Observer pattern).</summary>
    event EventHandler<AppView>? Navigated;

    /// <summary>Shows the requested screen.</summary>
    void NavigateTo(AppView view);
}
