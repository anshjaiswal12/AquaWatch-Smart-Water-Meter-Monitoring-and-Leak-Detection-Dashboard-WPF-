using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Models;

/// <summary>A water meter installed at a customer address.</summary>
public sealed class Meter
{
    public int Id { get; set; }

    /// <summary>Unique identifier printed on the device; it is also how the third-party feed names meters.</summary>
    public string SerialNumber { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public int ZoneId { get; set; }

    public Zone? Zone { get; set; }

    public MeterStatus Status { get; set; } = MeterStatus.Active;

    public DateOnly InstalledOn { get; set; }

    /// <summary>Timestamp of the most recent reading received, in UTC. Null when no reading exists yet.</summary>
    public DateTime? LastReadingAt { get; set; }
}
