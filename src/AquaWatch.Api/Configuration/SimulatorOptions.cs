using System.ComponentModel.DataAnnotations;

namespace AquaWatch.Api.Configuration;

/// <summary>
/// Settings for the background meter simulator. Bound from the "Simulator" section (Options pattern) and validated at startup.
/// </summary>
public sealed class SimulatorOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Simulator";

    /// <summary>Set to false to run the Api without generating readings (used by integration tests).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Real seconds between simulation ticks. Each tick produces one reading per meter.</summary>
    [Range(1, 3600)]
    public int IntervalSeconds { get; set; } = 5;

    /// <summary>
    /// Time acceleration. At 60, one real second is one simulated minute, so a full night passes in 1 real minute.
    /// Each reading covers <c>IntervalSeconds * SimulationSpeed</c> simulated seconds.
    /// </summary>
    [Range(1, 10000)]
    public double SimulationSpeed { get; set; } = 1;

    /// <summary>Random seed. Set it to get the same readings every run. Null means a different sequence each run.</summary>
    public int? Seed { get; set; }

    /// <summary>
    /// Simulated start time. Use an offset or "Z" in configuration (for example 2026-01-10T23:00:00Z). Null starts at the real current time.
    /// A DateTimeOffset keeps the offset, so the value is never misread as local time.
    /// </summary>
    public DateTimeOffset? SimulationStartUtc { get; set; }

    /// <summary>Time zone that defines day and night for the usage curve, for example "UTC" or "Europe/London".</summary>
    [Required]
    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>How many simulated minutes of readings the in-memory store keeps.</summary>
    [Range(1, 10080)]
    public int RetentionMinutes { get; set; } = 1440;

    /// <summary>Base flow of a typical meter at peak-neutral usage, in litres per minute. Each meter gets its own factor around this value.</summary>
    [Range(0.1, 500)]
    public double BaseFlowLitresPerMinute { get; set; } = 6;

    /// <summary>Constant night-time flow of a leaking meter, in litres per minute. Set above the leak threshold in AnomalyDetectionOptions.</summary>
    [Range(0.1, 50)]
    public double LeakFlowLitresPerMinute { get; set; } = 2.5;

    /// <summary>Serial numbers that behave as leaking meters.</summary>
    public List<string> LeakingSerialNumbers { get; set; } = ["AQ-1003", "AQ-1011"];

    /// <summary>Chance that a non-leaking meter produces a usage spike on a given reading.</summary>
    [Range(0, 1)]
    public double SpikeProbability { get; set; } = 0.005;
}
