namespace AquaWatch.Core.Models;

/// <summary>One measurement from a meter: cumulative-interval volume and instantaneous flow rate.</summary>
public sealed class Reading
{
    public int Id { get; set; }

    public int MeterId { get; set; }

    /// <summary>Measurement time in UTC. Always UTC; local time is derived only for display and night-window checks.</summary>
    public DateTime TimestampUtc { get; set; }

    public double VolumeLitres { get; set; }

    public double FlowRateLitresPerMinute { get; set; }
}
