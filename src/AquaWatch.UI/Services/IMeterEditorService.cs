using AquaWatch.Core.Models;

namespace AquaWatch.UI.Services;

/// <summary>Shows the add or edit form for a meter and reports whether it was saved.</summary>
public interface IMeterEditorService
{
    /// <summary>Opens the form. Pass null to add a new meter. Returns true when the meter was saved.</summary>
    Task<bool> EditAsync(Meter? existing, IReadOnlyList<Zone> zones);
}
