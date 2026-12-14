using AquaWatch.Core.Models;

namespace AquaWatch.UI.Services;

/// <summary>
/// Turns anomaly alerts into UI notifications: a count of alerts not yet seen, and an event for each new alert (the toast).
/// Events are raised on the UI thread.
/// </summary>
public interface IAlertNotifier
{
    /// <summary>Alerts raised since the user last opened the Alerts screen.</summary>
    int UnreadCount { get; }

    /// <summary>Raised for each new alert.</summary>
    event EventHandler<Alert>? AlertArrived;

    /// <summary>Raised when <see cref="UnreadCount"/> changes.</summary>
    event EventHandler? UnreadChanged;

    /// <summary>Clears the unread count. Called when the user opens the Alerts screen.</summary>
    void MarkAllSeen();
}
