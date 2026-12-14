using AquaWatch.Core.Anomaly;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Options;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.Core.Time;
using Moq;
using Xunit;

namespace AquaWatch.Tests.Anomaly;

public sealed class AnomalyDetectionServiceTests
{
    private static readonly DateTime Now = new(2026, 1, 10, 3, 0, 0, DateTimeKind.Utc);
    private static readonly Meter Meter = new() { Id = 7, SerialNumber = "AQ-1003", ZoneId = 1 };

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now;
    }

    private static Mock<IAlertRepository> Repository(bool existingAlert = false)
    {
        var repository = new Mock<IAlertRepository>();
        repository.Setup(r => r.ExistsUnacknowledgedSinceAsync(
                It.IsAny<int>(), It.IsAny<AlertType>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingAlert);
        repository.Setup(r => r.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Alert alert, CancellationToken _) => alert);
        return repository;
    }

    private static Mock<IAnomalyRule> StubRule(AlertType type, params AnomalyFinding[] findings)
    {
        var rule = new Mock<IAnomalyRule>();
        rule.SetupGet(r => r.Type).Returns(type);
        rule.Setup(r => r.Evaluate(It.IsAny<IReadOnlyList<Reading>>())).Returns(findings);
        return rule;
    }

    private static AnomalyDetectionService Service(IEnumerable<IAnomalyRule> rules, IAlertRepository repository, AnomalyDetectionOptions? options = null) =>
        new(rules, repository, new FixedClock(Now), options ?? new AnomalyDetectionOptions { TimeZoneId = "UTC" });

    [Fact]
    public async Task DetectAsync_RealNightRule_SavesOneNightAlert()
    {
        var options = new AnomalyDetectionOptions { TimeZoneId = "UTC" };
        var repository = Repository();
        var readings = ReadingBuilder.Series(Now.Date.AddHours(1), 4, flow: 5, volume: 25);
        var service = Service([new NightTimeContinuousFlowRule(options)], repository.Object, options);

        var saved = await service.DetectAsync(Meter, readings);

        var alert = Assert.Single(saved);
        Assert.Equal(AlertType.NightTimeContinuousFlow, alert.Type);
        Assert.Equal(Meter.Id, alert.MeterId);
        Assert.Equal(Now, alert.DetectedAtUtc);
        Assert.Contains("AQ-1003", alert.Message);
    }

    [Fact]
    public async Task DetectAsync_TwoRulesFire_SavesOneAlertPerType()
    {
        var night = StubRule(AlertType.NightTimeContinuousFlow, new AnomalyFinding(AlertType.NightTimeContinuousFlow, Now, Now, 1.6, 3));
        var spike = StubRule(AlertType.UsageSpike, new AnomalyFinding(AlertType.UsageSpike, Now, Now, 7, 1));
        var repository = Repository();
        var service = Service([night.Object, spike.Object], repository.Object);

        var saved = await service.DetectAsync(Meter, []);

        Assert.Equal(2, saved.Count);
        Assert.Contains(saved, a => a.Type == AlertType.NightTimeContinuousFlow);
        Assert.Contains(saved, a => a.Type == AlertType.UsageSpike);
    }

    [Fact]
    public async Task DetectAsync_UnacknowledgedAlertWithinCoolDown_SavesNothing()
    {
        var night = StubRule(AlertType.NightTimeContinuousFlow, new AnomalyFinding(AlertType.NightTimeContinuousFlow, Now, Now, 1.6, 3));
        var repository = Repository(existingAlert: true);
        var service = Service([night.Object], repository.Object);

        var saved = await service.DetectAsync(Meter, []);

        Assert.Empty(saved);
        repository.Verify(r => r.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DetectAsync_CoolDownWindow_StartsCoolDownMinutesBeforeNow()
    {
        var options = new AnomalyDetectionOptions { CoolDownMinutes = 45, TimeZoneId = "UTC" };
        var night = StubRule(AlertType.NightTimeContinuousFlow, new AnomalyFinding(AlertType.NightTimeContinuousFlow, Now, Now, 1.6, 3));
        var repository = Repository();
        var service = Service([night.Object], repository.Object, options);

        await service.DetectAsync(Meter, []);

        repository.Verify(r => r.ExistsUnacknowledgedSinceAsync(
            Meter.Id, AlertType.NightTimeContinuousFlow, Now.AddMinutes(-45), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DetectAsync_EventRaisedOncePerSavedAlert_NotForSuppressedOnes()
    {
        var night = StubRule(AlertType.NightTimeContinuousFlow, new AnomalyFinding(AlertType.NightTimeContinuousFlow, Now, Now, 1.6, 3));
        var spike = StubRule(AlertType.UsageSpike, new AnomalyFinding(AlertType.UsageSpike, Now, Now, 7, 1));
        var repository = Repository();
        repository.Setup(r => r.ExistsUnacknowledgedSinceAsync(
                It.IsAny<int>(), AlertType.UsageSpike, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = Service([night.Object, spike.Object], repository.Object);
        var raised = new List<Alert>();
        service.AlertRaised += (_, alert) => raised.Add(alert);

        await service.DetectAsync(Meter, []);

        var only = Assert.Single(raised);
        Assert.Equal(AlertType.NightTimeContinuousFlow, only.Type);
    }

    [Fact]
    public async Task DetectAsync_SeveralFindingsOfOneType_SavesOnlyTheMostSevere()
    {
        var spike = StubRule(
            AlertType.UsageSpike,
            new AnomalyFinding(AlertType.UsageSpike, Now, Now, 4, 1),
            new AnomalyFinding(AlertType.UsageSpike, Now, Now, 10, 1));
        var repository = Repository();
        var service = Service([spike.Object], repository.Object);

        var saved = await service.DetectAsync(Meter, []);

        var alert = Assert.Single(saved);
        Assert.Equal(AlertSeverity.Critical, alert.Severity);
        repository.Verify(r => r.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DetectAsync_NoRulesFire_SavesNothing()
    {
        var quiet = StubRule(AlertType.UsageSpike);
        var repository = Repository();
        var service = Service([quiet.Object], repository.Object);

        Assert.Empty(await service.DetectAsync(Meter, []));
    }
}
