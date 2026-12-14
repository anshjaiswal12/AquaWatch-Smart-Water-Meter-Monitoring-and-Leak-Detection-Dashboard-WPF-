using AquaWatch.Core.Models;
using AquaWatch.Core.Services;

namespace AquaWatch.UI.Services;

/// <summary>
/// Listens to <see cref="IAnomalyDetectionService.AlertRaised"/> (raised on the sync thread) and re-raises each alert on the UI thread (Observer).
/// </summary>
public sealed class AlertNotifier : IAlertNotifier, IDisposable
{
    private readonly IAnomalyDetectionService _anomalies;
    private readonly IUiThread _ui;

    /// <summary>Subscribes to the anomaly service. Resolve this before the first sync starts, or early alerts are missed.</summary>
    public AlertNotifier(IAnomalyDetectionService anomalies, IUiThread ui)
    {
        _anomalies = anomalies;
        _ui = ui;
        _anomalies.AlertRaised += OnAlertRaised;
    }

    /// <inheritdoc />
    public int UnreadCount { get; private set; }

    /// <inheritdoc />
    public event EventHandler<Alert>? AlertArrived;

    /// <inheritdoc />
    public event EventHandler? UnreadChanged;

    /// <inheritdoc />
    public void MarkAllSeen()
    {
        if (UnreadCount == 0)
        {
            return;
        }

        UnreadCount = 0;
        UnreadChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose() => _anomalies.AlertRaised -= OnAlertRaised;

    private void OnAlertRaised(object? sender, Alert alert) =>
        _ui.Post(() =>
        {
            UnreadCount++;
            UnreadChanged?.Invoke(this, EventArgs.Empty);
            AlertArrived?.Invoke(this, alert);
        });
}
