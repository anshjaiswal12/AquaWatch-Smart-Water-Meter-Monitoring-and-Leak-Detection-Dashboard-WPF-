using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Services;
using AquaWatch.UI.Services;
using Moq;
using Xunit;

namespace AquaWatch.UI.Tests.Services;

/// <summary>Runs on Windows and CI only (the UI test project targets net8.0-windows).</summary>
public sealed class AlertNotifierTests
{
    /// <summary>Runs posted work immediately, so the test can check the result without a dispatcher.</summary>
    private sealed class InlineUiThread : IUiThread
    {
        public void Post(Action action) => action();
    }

    private static Alert NewAlert() => new()
    {
        MeterId = 1,
        Type = AlertType.NightTimeContinuousFlow,
        Severity = AlertSeverity.High,
        Message = "Night flow",
        DetectedAtUtc = new DateTime(2026, 1, 11, 2, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public void RaisedAlert_IncrementsTheUnreadCountAndRaisesArrived()
    {
        var anomalies = new Mock<IAnomalyDetectionService>();
        var notifier = new AlertNotifier(anomalies.Object, new InlineUiThread());
        var arrived = 0;
        notifier.AlertArrived += (_, _) => arrived++;

        anomalies.Raise(a => a.AlertRaised += null, this, NewAlert());

        Assert.Equal(1, notifier.UnreadCount);
        Assert.Equal(1, arrived);
    }

    [Fact]
    public void MarkAllSeen_ResetsTheCount()
    {
        var anomalies = new Mock<IAnomalyDetectionService>();
        var notifier = new AlertNotifier(anomalies.Object, new InlineUiThread());
        anomalies.Raise(a => a.AlertRaised += null, this, NewAlert());
        anomalies.Raise(a => a.AlertRaised += null, this, NewAlert());

        notifier.MarkAllSeen();

        Assert.Equal(0, notifier.UnreadCount);
    }
}
