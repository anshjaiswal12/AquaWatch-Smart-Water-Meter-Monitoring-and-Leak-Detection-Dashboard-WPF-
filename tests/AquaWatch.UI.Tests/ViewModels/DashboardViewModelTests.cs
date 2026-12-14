using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.UI.Models;
using AquaWatch.UI.Services;
using AquaWatch.UI.ViewModels;
using Moq;
using Xunit;

namespace AquaWatch.UI.Tests.ViewModels;

/// <summary>Runs on Windows and CI only (the UI test project targets net8.0-windows).</summary>
public sealed class DashboardViewModelTests
{
    private static (DashboardViewModel ViewModel, Mock<IReadingRepository> Readings, Mock<IAlertRepository> Alerts) Build()
    {
        var readings = new Mock<IReadingRepository>();
        var alerts = new Mock<IAlertRepository>();
        var status = new Mock<IFeedStatusMonitor>();
        var themes = new Mock<IThemeService>();
        themes.SetupGet(t => t.Current).Returns(AppTheme.Light);

        alerts.Setup(a => a.GetUnacknowledgedAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        return (new DashboardViewModel(readings.Object, alerts.Object, status.Object, themes.Object), readings, alerts);
    }

    [Fact]
    public async Task NoReadings_ShowsTheEmptyMessage()
    {
        var (viewModel, readings, _) = Build();
        readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await viewModel.ActivateAsync();

        Assert.False(viewModel.HasData);
        Assert.StartsWith("No readings yet", viewModel.EmptyMessage);
    }

    [Fact]
    public async Task WithReadings_ShowsTheSummaryInTheKpiCards()
    {
        var (viewModel, readings, _) = Build();
        var newest = new DateTime(2026, 1, 11, 0, 30, 0, DateTimeKind.Utc);
        readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Reading { MeterId = 1, TimestampUtc = newest }]);
        readings.Setup(r => r.GetSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UsageSummaryDto(newest.AddDays(-1), newest, 1234.5, 2, 10));
        readings.Setup(r => r.GetUsageByZoneAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), UsageBucket.Hour, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ZoneUsagePoint(1, "Riverside", newest.AddHours(-1), 50)]);

        await viewModel.ActivateAsync();

        Assert.True(viewModel.HasData);
        Assert.Equal($"{1234.5:N0} L", viewModel.TotalVolumeText);
        Assert.Equal("2", viewModel.MeterCountText);
        Assert.Equal("10", viewModel.ReadingCountText);
        Assert.Single(viewModel.ZoneSeries);
    }

    [Fact]
    public async Task RepositoryFailure_ShowsAnErrorInsteadOfThrowing()
    {
        var (viewModel, readings, _) = Build();
        readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database offline"));

        await viewModel.ActivateAsync();

        Assert.Contains("database offline", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }
}
