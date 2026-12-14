using AquaWatch.Core.Models;

namespace AquaWatch.Core.Services;

/// <summary>
/// Runs every registered <see cref="IAnomalyRule"/> over a meter's recent readings and returns the alerts that should be raised.
/// It does not know about the UI: other parts of the app receive its results through events or returned values.
/// </summary>
public interface IAnomalyDetectionService
{
    /// <summary>
    /// Returns new, unsaved alerts for the meter. Returns nothing when an open alert of the same type already falls inside the cool-down.
    /// </summary>
    /// <param name="meter">The meter being evaluated.</param>
    /// <param name="recentReadings">Its readings, oldest first.</param>
    Task<IReadOnlyList<Alert>> DetectAsync(Meter meter, IReadOnlyList<Reading> recentReadings, CancellationToken cancellationToken = default);
}
