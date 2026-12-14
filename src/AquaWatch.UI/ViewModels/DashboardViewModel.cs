using System.Collections.ObjectModel;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.UI.Models;
using AquaWatch.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Headline numbers and a per-zone chart for the last 24 hours. The window ends at the newest stored reading, not at the
/// wall clock, so the dashboard shows real data even when the simulator's clock is behind (it starts in January 2026).
/// </summary>
public sealed partial class DashboardViewModel : BaseViewModel, IActivatable, IDisposable
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);

    private readonly IReadingRepository _readings;
    private readonly IAlertRepository _alerts;
    private readonly IFeedStatusMonitor _status;
    private readonly IThemeService _themes;

    private SolidColorPaint _textPaint;

    /// <summary>Creates the dashboard and subscribes to sync completions so the numbers refresh after each pass.</summary>
    public DashboardViewModel(IReadingRepository readings, IAlertRepository alerts, IFeedStatusMonitor status, IThemeService themes)
    {
        _readings = readings;
        _alerts = alerts;
        _status = status;
        _themes = themes;

        _textPaint = TextPaintFor(themes.Current);
        LegendPaint = _textPaint;
        _status.SyncCompleted += OnSyncCompleted;
        _themes.ThemeChanged += OnThemeChanged;
    }

    /// <summary>One line per zone, hourly litres over the window.</summary>
    public ObservableCollection<ISeries> ZoneSeries { get; } = [];

    [ObservableProperty]
    private Axis[] _xAxes = [];

    [ObservableProperty]
    private Axis[] _yAxes = [];

    [ObservableProperty]
    private SolidColorPaint _legendPaint;

    [ObservableProperty]
    private string _totalVolumeText = "–";

    [ObservableProperty]
    private string _meterCountText = "–";

    [ObservableProperty]
    private string _readingCountText = "–";

    [ObservableProperty]
    private string _openAlertsText = "–";

    [ObservableProperty]
    private string _windowText = string.Empty;

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private string _emptyMessage = "Loading the dashboard…";

    /// <inheritdoc />
    public Task ActivateAsync(CancellationToken cancellationToken = default) => LoadAsync(cancellationToken);

    /// <inheritdoc />
    public void Dispose()
    {
        _status.SyncCompleted -= OnSyncCompleted;
        _themes.ThemeChanged -= OnThemeChanged;
    }

    private void OnSyncCompleted(object? sender, EventArgs e) => _ = LoadAsync(CancellationToken.None);

    private void OnThemeChanged(object? sender, AppTheme theme)
    {
        _textPaint = TextPaintFor(theme);
        LegendPaint = _textPaint;
        if (XAxes.Length > 0)
        {
            RebuildAxes(XAxes[0].Labels?.ToArray() ?? []);
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var latest = await _readings.GetLatestPerMeterAsync(cancellationToken);
            if (latest.Count == 0)
            {
                ShowEmpty("No readings yet. The first sync will fill this in once the API is running.");
                return;
            }

            var toUtc = CeilingToHour(latest.Max(r => r.TimestampUtc));
            var fromUtc = toUtc - Window;

            var summary = await _readings.GetSummaryAsync(fromUtc, toUtc, cancellationToken);
            var usage = await _readings.GetUsageByZoneAsync(fromUtc, toUtc, UsageBucket.Hour, cancellationToken);
            var openAlerts = (await _alerts.GetUnacknowledgedAsync(cancellationToken)).Count;

            TotalVolumeText = $"{summary.TotalVolumeLitres:N0} L";
            MeterCountText = summary.MeterCount.ToString("N0");
            ReadingCountText = summary.ReadingCount.ToString("N0");
            OpenAlertsText = openAlerts.ToString("N0");
            WindowText = $"{fromUtc:yyyy-MM-dd HH:mm} to {toUtc:yyyy-MM-dd HH:mm} UTC";

            BuildChart(fromUtc, usage);
            HasData = true;
            EmptyMessage = string.Empty;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Could not load the dashboard: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowEmpty(string message)
    {
        ZoneSeries.Clear();
        HasData = false;
        EmptyMessage = message;
        TotalVolumeText = "0 L";
        MeterCountText = "0";
        ReadingCountText = "0";
        OpenAlertsText = "0";
        WindowText = string.Empty;
    }

    private void BuildChart(DateTime fromUtc, IReadOnlyList<ZoneUsagePoint> usage)
    {
        const int hours = 24;
        ZoneSeries.Clear();

        foreach (var zone in usage.GroupBy(p => (p.ZoneId, p.ZoneName)).OrderBy(g => g.Key.ZoneName))
        {
            var values = new double[hours];
            foreach (var point in zone)
            {
                var index = (int)(point.BucketStartUtc - fromUtc).TotalHours;
                if (index is >= 0 and < hours)
                {
                    values[index] += point.VolumeLitres;
                }
            }

            ZoneSeries.Add(new LineSeries<double>
            {
                Name = zone.Key.ZoneName,
                Values = values,
                GeometrySize = 6,
                LineSmoothness = 0.4,
            });
        }

        var labels = Enumerable.Range(0, hours).Select(i => fromUtc.AddHours(i).ToString("HH:mm")).ToArray();
        RebuildAxes(labels);
    }

    private void RebuildAxes(string[] labels)
    {
        XAxes =
        [
            new Axis
            {
                Labels = labels,
                LabelsPaint = _textPaint,
                LabelsRotation = 0,
            },
        ];

        YAxes =
        [
            new Axis
            {
                Name = "Litres",
                NamePaint = _textPaint,
                LabelsPaint = _textPaint,
                MinLimit = 0,
            },
        ];
    }

    private static SolidColorPaint TextPaintFor(AppTheme theme) =>
        new(SKColor.Parse(theme == AppTheme.Dark ? "#FFE6EEF5" : "#FF0F1B2D"));

    private static DateTime CeilingToHour(DateTime value)
    {
        var floored = new DateTime(value.Ticks - value.Ticks % TimeSpan.TicksPerHour, DateTimeKind.Utc);
        return floored == value ? floored : floored.AddHours(1);
    }
}
