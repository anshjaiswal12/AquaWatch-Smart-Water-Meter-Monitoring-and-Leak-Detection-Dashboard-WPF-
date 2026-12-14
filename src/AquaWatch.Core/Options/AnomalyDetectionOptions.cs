namespace AquaWatch.Core.Options;

/// <summary>
/// Thresholds for the anomaly rules. Bound from the "AnomalyDetection" section of configuration (Options pattern).
/// Defaults are starting values for the simulator, not calibrated real-world values.
/// </summary>
public sealed class AnomalyDetectionOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "AnomalyDetection";

    /// <summary>Night window start hour, 0-23, in <see cref="TimeZoneId"/> local time (inclusive).</summary>
    public int NightWindowStartHour { get; set; } = 0;

    /// <summary>Night window end hour, 0-23, in local time (exclusive). The window may cross midnight.</summary>
    public int NightWindowEndHour { get; set; } = 5;

    /// <summary>Consecutive night readings above the flow threshold needed before a leak is flagged.</summary>
    public int MinConsecutiveNightReadings { get; set; } = 3;

    /// <summary>Flow rate above which night-time flow counts as suspicious, in litres per minute.</summary>
    public double NightFlowThresholdLitresPerMinute { get; set; } = 2.0;

    /// <summary>Number of previous readings used to compute the spike baseline.</summary>
    public int SpikeWindowSize { get; set; } = 12;

    /// <summary>How many standard deviations above the baseline mean a reading must be to count as a spike.</summary>
    public double SpikeStdDevMultiplier { get; set; } = 3.0;

    /// <summary>Smallest reading volume, in litres, that can count as a spike. Stops tiny noisy readings from alerting.</summary>
    public double MinimumSpikeVolumeLitres { get; set; } = 50.0;

    /// <summary>
    /// After an alert of the same type is raised for a meter, no new one is raised for that meter while the earlier alert is still unacknowledged
    /// and newer than this many minutes.
    /// </summary>
    public int CoolDownMinutes { get; set; } = 60;

    /// <summary>
    /// IANA or Windows time zone used to decide whether a reading falls in the night window. Defaults to UTC so the behavior is explicit.
    /// Set this to the meter's local zone for real use.
    /// </summary>
    public string TimeZoneId { get; set; } = "UTC";
}
