namespace AquaWatch.UI.Services;

/// <summary>
/// Carries a "show this meter" request from another screen (Alerts → Go to meter) to the Meters screen, which takes it when it is shown.
/// </summary>
public interface IMeterSelection
{
    /// <summary>Asks the Meters screen to select this meter the next time it is shown.</summary>
    void Request(int meterId);

    /// <summary>Returns and clears the pending request, or null when there is none.</summary>
    int? TakeRequest();
}
