using AquaWatch.UI.Models;

namespace AquaWatch.UI.Services;

/// <summary>
/// Holds the feed connection state for the whole app. The background worker writes to it; the status bar and dashboard read it.
/// All events are raised on the UI thread, so subscribers can touch bound properties directly.
/// </summary>
public interface IFeedStatusMonitor
{
    /// <summary>Current connection state.</summary>
    ApiConnectionState State { get; }

    /// <summary>When the last successful sync finished, in UTC. Null before the first success.</summary>
    DateTime? LastSyncUtc { get; }

    /// <summary>Raised when <see cref="State"/> or <see cref="LastSyncUtc"/> changes.</summary>
    event EventHandler? Changed;

    /// <summary>Raised after each successful sync, so the dashboard can reload its numbers.</summary>
    event EventHandler? SyncCompleted;

    /// <summary>Records a successful sync.</summary>
    void ReportSuccess(DateTime syncedAtUtc);

    /// <summary>
    /// Records a failed sync. The state is <see cref="ApiConnectionState.Retrying"/> until <paramref name="consecutiveFailures"/>
    /// reaches <paramref name="offlineAfter"/>, and <see cref="ApiConnectionState.Offline"/> from then on.
    /// </summary>
    void ReportFailure(int consecutiveFailures, int offlineAfter);
}
