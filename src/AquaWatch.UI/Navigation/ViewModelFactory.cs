using AquaWatch.Core.Enums;
using AquaWatch.UI.ViewModels;

namespace AquaWatch.UI.Navigation;

/// <summary>
/// Factory pattern: picks a view model from a screen name. The view models are singletons, so a selection or scroll position
/// survives when the user goes to another screen and back.
/// </summary>
public sealed class ViewModelFactory(
    DashboardViewModel dashboard,
    MetersViewModel meters,
    AlertsViewModel alerts,
    ReportsViewModel reports) : IViewModelFactory
{
    /// <inheritdoc />
    public BaseViewModel Create(AppView view) => view switch
    {
        AppView.Dashboard => dashboard,
        AppView.Meters => meters,
        AppView.Alerts => alerts,
        AppView.Reports => reports,
        _ => throw new ArgumentOutOfRangeException(nameof(view), view, "No view model for this screen."),
    };
}
