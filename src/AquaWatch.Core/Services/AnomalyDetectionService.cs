using System.Globalization;
using AquaWatch.Core.Anomaly;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Options;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Time;

namespace AquaWatch.Core.Services;

/// <summary>
/// Combines all anomaly rules (Strategy), suppresses duplicates (cool-down), saves alerts, and raises <see cref="AlertRaised"/> (Observer).
/// Rules come in through the constructor, so adding a rule means adding a class and one registration.
/// </summary>
public sealed class AnomalyDetectionService(
    IEnumerable<IAnomalyRule> rules,
    IAlertRepository alerts,
    IClock clock,
    AnomalyDetectionOptions options) : IAnomalyDetectionService
{
    /// <inheritdoc />
    public event EventHandler<Alert>? AlertRaised;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Alert>> DetectAsync(Meter meter, IReadOnlyList<Reading> recentReadings, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        // Within one pass, keep only the most severe finding of each type, so one burst does not create several alerts.
        var candidates = rules
            .SelectMany(rule => rule.Evaluate(recentReadings))
            .GroupBy(finding => finding.Type)
            .Select(group => group
                .OrderByDescending(finding => SeverityPolicy.Map(finding, options))
                .ThenByDescending(finding => finding.EndUtc)
                .First())
            .ToList();

        var coolDownStart = now - TimeSpan.FromMinutes(options.CoolDownMinutes);
        var saved = new List<Alert>();

        foreach (var finding in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await alerts.ExistsUnacknowledgedSinceAsync(meter.Id, finding.Type, coolDownStart, cancellationToken))
            {
                continue;
            }

            var alert = new Alert
            {
                MeterId = meter.Id,
                Type = finding.Type,
                Severity = SeverityPolicy.Map(finding, options),
                Message = BuildMessage(meter, finding),
                DetectedAtUtc = now,
            };

            saved.Add(await alerts.AddAsync(alert, cancellationToken));
        }

        foreach (var alert in saved)
        {
            AlertRaised?.Invoke(this, alert);
        }

        return saved;
    }

    private static string BuildMessage(Meter meter, AnomalyFinding finding) => finding.Type switch
    {
        AlertType.NightTimeContinuousFlow => string.Format(
            CultureInfo.InvariantCulture,
            "Night-time flow about {0:F1}x the leak threshold for {1} consecutive readings on meter {2} (possible leak).",
            finding.Magnitude,
            finding.ReadingCount,
            meter.SerialNumber),
        AlertType.UsageSpike => string.Format(
            CultureInfo.InvariantCulture,
            "Usage spike of {0:F1} standard deviations above baseline on meter {1}.",
            finding.Magnitude,
            meter.SerialNumber),
        _ => throw new ArgumentOutOfRangeException(nameof(finding), finding.Type, "No message for this alert type."),
    };
}
