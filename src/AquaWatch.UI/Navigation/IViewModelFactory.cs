using AquaWatch.Core.Enums;
using AquaWatch.UI.ViewModels;

namespace AquaWatch.UI.Navigation;

/// <summary>Maps a screen to its view model. Abstracted so the shell does not depend on each concrete view model.</summary>
public interface IViewModelFactory
{
    /// <summary>Returns the view model for a screen. The same instance is returned each time, so screen state survives navigation.</summary>
    BaseViewModel Create(AppView view);
}
