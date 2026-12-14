using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.Core.Time;
using AquaWatch.UI.Models;
using AquaWatch.UI.Navigation;
using AquaWatch.UI.Services;
using AquaWatch.UI.ViewModels;
using Moq;
using Xunit;

namespace AquaWatch.UI.Tests.ViewModels;

/// <summary>Runs on Windows and CI only (the UI test project targets net8.0-windows).</summary>
public sealed class AlertsViewModelTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Mock<IMeterRepository> _meters = new();
    private readonly Mock<IZoneRepository> _zones = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly Mock<IMeterSelection> _selection = new();
    private readonly Mock<IAlertNotifier> _notifier = new();
    private readonly Mock<IClock> _clock = new();

    private static readonly Alert OpenAlert = new()
    {
        Id = 1,
        MeterId = 5,
        Type = AlertType.UsageSpike,
        Severity = AlertSeverity.Critical,
        Message = "Spike",
        DetectedAtUtc = new DateTime(2026, 1, 11, 6, 0, 0, DateTimeKind.Utc),
    };

    public AlertsViewModelTests()
    {
        _meters.Setup(m => m.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Meter { Id = 5, SerialNumber = "AQ-1005", Zone = new Zone { Id = 2, Name = "Hillcrest" } }]);
        _zones.Setup(z => z.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([new Zone { Id = 2, Name = "Hillcrest" }]);
        _alerts.Setup(a => a.GetFilteredAsync(It.IsAny<AlertFilter>(), It.IsAny<CancellationToken>())).ReturnsAsync([OpenAlert]);
        _clock.SetupGet(c => c.UtcNow).Returns(new DateTime(2026, 1, 11, 7, 0, 0, DateTimeKind.Utc));
    }

    private AlertsViewModel Build() => new(
        _alerts.Object, _meters.Object, _zones.Object, _dialogs.Object,
        _navigation.Object, _selection.Object, _notifier.Object, _clock.Object);

    [Fact]
    public async Task Activate_ShowsMeterSerialAndZoneForEachAlert()
    {
        var viewModel = Build();

        await viewModel.ActivateAsync();

        var row = Assert.Single(viewModel.Alerts);
        Assert.Equal("AQ-1005", row.MeterSerial);
        Assert.Equal("Hillcrest", row.ZoneName);
        Assert.Equal("1 shown, 1 open", viewModel.SummaryText);
    }

    [Fact]
    public async Task AcknowledgeAll_WhenTheUserDeclines_ChangesNothing()
    {
        _dialogs.Setup(d => d.ConfirmAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
        var viewModel = Build();
        await viewModel.ActivateAsync();

        await viewModel.AcknowledgeAllCommand.ExecuteAsync(null);

        _alerts.Verify(a => a.AcknowledgeMatchingAsync(It.IsAny<AlertFilter>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AcknowledgeAll_WhenConfirmed_UsesTheOpenFilterOfTheGrid()
    {
        _dialogs.Setup(d => d.ConfirmAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);
        _alerts.Setup(a => a.AcknowledgeMatchingAsync(It.IsAny<AlertFilter>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var viewModel = Build();
        await viewModel.ActivateAsync();

        await viewModel.AcknowledgeAllCommand.ExecuteAsync(null);

        _alerts.Verify(a => a.AcknowledgeMatchingAsync(
            It.Is<AlertFilter>(f => f.IsAcknowledged == false),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GoToMeter_RequestsTheMeterAndNavigatesToMeters()
    {
        var viewModel = Build();
        await viewModel.ActivateAsync();
        viewModel.SelectedAlert = viewModel.Alerts[0];

        viewModel.GoToMeterCommand.Execute(null);

        _selection.Verify(s => s.Request(5), Times.Once);
        _navigation.Verify(n => n.NavigateTo(AppView.Meters), Times.Once);
    }
}
