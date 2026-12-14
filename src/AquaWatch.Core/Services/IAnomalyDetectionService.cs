using AquaWatch.Core.Models;

namespace AquaWatch.Core.Services;

/// <summary>
/// Runs every registered <see cref="IAnomalyRule"/> over a meter's recent readings, saves the alerts that should be raised,
/// and announces each one through <see cref="AlertRaised"/>. It does not know about the UI: subscribers (the UI, in Step 9) react to the event.
/// </summary>
public interface IAnomalyDetectionService
{
    /// <summary>
    /// Raised once for each alert that was saved. Handlers run on the thread that called <see cref="DetectAsync"/>,
    /// so a UI subscriber must marshal to the dispatcher.
    /// </summary>
    event EventHandler<Alert>? AlertRaised;

    /// <summary>
    /// Evaluates the meter and saves new alerts. An alert is skipped when an unacknowledged alert of the same type already exists within the cool-down.
    /// </summary>
    /// <param name="meter">The meter being evaluated.</param>
    /// <param name="recentReadings">Its readings, oldest first.</param>
    /// <returns>The alerts that were saved in this call.</returns>
    Task<IReadOnlyList<Alert>> DetectAsync(Meter meter, IReadOnlyList<Reading> recentReadings, CancellationToken cancellationToken = default);
}
