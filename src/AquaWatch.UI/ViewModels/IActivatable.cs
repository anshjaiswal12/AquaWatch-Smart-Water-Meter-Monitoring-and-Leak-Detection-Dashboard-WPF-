namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Implemented by view models that load data when their screen is shown. The shell calls <see cref="ActivateAsync"/>
/// each time the user navigates there, so the screen never shows stale data.
/// </summary>
public interface IActivatable
{
    /// <summary>Loads or refreshes the screen's data.</summary>
    Task ActivateAsync(CancellationToken cancellationToken = default);
}
