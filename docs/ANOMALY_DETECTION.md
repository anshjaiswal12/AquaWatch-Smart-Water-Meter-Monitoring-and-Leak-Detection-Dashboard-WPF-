# Anomaly detection

AquaWatch flags possible leaks and abnormal usage with **rule-based** detection. These are fixed, readable rules with configurable thresholds.
They are **not machine learning**. They do not learn from data, they cannot find patterns nobody wrote a rule for, and their thresholds are starting values to be tuned on real meters.

## How it fits together

```
readings ──► NightTimeContinuousFlowRule ─┐
        └──► UsageSpikeRule ──────────────┤  findings  ──► SeverityPolicy ──► duplicate check ──► save ──► AlertRaised event
                     (IAnomalyRule, Strategy)                                   (cool-down)
```

* Each rule is a separate class that implements `IAnomalyRule` (Strategy pattern). A rule is **pure**: it takes readings and options, and returns findings. It does not touch the database, the UI, or the clock.
* `AnomalyDetectionService` runs every registered rule, maps each finding to a severity, skips duplicates, saves the alerts, and raises `AlertRaised` (Observer pattern).
* The UI subscribes to `AlertRaised`. The service never references the UI.

## Rule 1: Night-time continuous flow (possible leak)

A leak usually shows up as flow that never stops. At night, when households use almost no water, the flow should be close to zero.

**Flags** when, during the night window, consecutive readings stay **above** `NightFlowThresholdLitresPerMinute` for at least `MinConsecutiveNightReadings` readings. A reading at or below the threshold, or a reading outside the window, ends the run.

| Option | Default | Meaning |
|---|---|---|
| `NightWindowStartHour` | 0 | Night starts at this local hour (inclusive). |
| `NightWindowEndHour` | 5 | Night ends at this local hour (exclusive). The window may cross midnight. |
| `NightFlowThresholdLitresPerMinute` | 2.0 | Flow above this counts as suspicious. |
| `MinConsecutiveNightReadings` | 3 | Run length needed before flagging. |
| `TimeZoneId` | UTC | Time zone that defines "local" night hours. |

**Finding:** `Magnitude` = average flow ÷ threshold. `ReadingCount` = run length.

## Rule 2: Usage spike

A sudden jump in volume between readings can mean a burst pipe, a filling pool, or a fault.

**Flags** a reading when its volume is **more than `SpikeStdDevMultiplier` standard deviations** above the mean of the previous `SpikeWindowSize` readings, **and** at least `MinimumSpikeVolumeLitres`.

| Option | Default | Meaning |
|---|---|---|
| `SpikeWindowSize` | 12 | Number of previous readings in the baseline. |
| `SpikeStdDevMultiplier` | 3.0 | How many standard deviations above the mean counts as a spike. |
| `MinimumSpikeVolumeLitres` | 50 | Smallest volume that can count, so small noise is ignored. |

**Flat baselines:** if the baseline has no variation, the deviation would be zero, and every small increase would look like a spike. The rule therefore uses at least 5% of the mean as the deviation (`UsageSpikeRule.FlatBaselineFloor`).

**Finding:** `Magnitude` = number of standard deviations above the baseline mean.

## Severity

All severity thresholds live in one class, `SeverityPolicy`.

| Severity | Night flow | Usage spike (k = multiplier) |
|---|---|---|
| Critical | ratio ≥ 2.0 **and** ≥ 12 readings | ≥ 3k deviations |
| High | ratio ≥ 1.5, **or** ≥ 12 readings | ≥ 2k deviations |
| Medium | ratio ≥ 1.2, **or** ≥ 6 readings | ≥ 1.5k deviations |
| Low | anything else that was flagged | anything else that was flagged |

## Duplicate suppression (cool-down)

Before saving an alert, the service checks whether an **unacknowledged** alert of the same type already exists for the same meter, raised within `CoolDownMinutes`. If so, the new alert is skipped. Within one pass, only the most severe finding of each type is kept.

## Limitations (be explicit about these)

* **Rule-based, not machine learning.** Thresholds are hand-set. They are not calibrated against real meters.
* **Simulated data.** The thresholds were chosen to separate the simulator's leaking and normal meters. They have not been validated on real data.
* **Spike baseline includes spikes.** A spike inside the window inflates the deviation for the next readings. Robust statistics (median, MAD) would reduce this and are a possible improvement.
* **Gaps are not detected.** Two readings hours apart count as consecutive. A missing-data rule is not implemented.
* **Time zone defaults to UTC.** Night hours are only correct when `TimeZoneId` matches the meter's local time zone.

## Adding a new rule (Open/Closed Principle)

Adding a rule needs only a new class and one DI registration. The service and the existing rules do not change.

```csharp
// 1. A new rule: pure, no database or UI access.
public sealed class ZeroFlowDuringDayRule(AnomalyDetectionOptions options) : IAnomalyRule
{
    // A new AlertType value would be added to the enum first, for example AlertType.ZeroFlowDuringDay.
    public AlertType Type => AlertType.ZeroFlowDuringDay;

    public IReadOnlyList<AnomalyFinding> Evaluate(IReadOnlyList<Reading> readings)
    {
        // ... pure logic over the readings and options ...
        return [];
    }
}

// 2. One registration in the composition root (the UI host, Step 5).
services.AddSingleton<IAnomalyRule>(sp =>
    new ZeroFlowDuringDayRule(sp.GetRequiredService<IOptions<AnomalyDetectionOptions>>().Value));
```

`AnomalyDetectionService` receives `IEnumerable<IAnomalyRule>`, so the new rule runs with no changes to the service.
