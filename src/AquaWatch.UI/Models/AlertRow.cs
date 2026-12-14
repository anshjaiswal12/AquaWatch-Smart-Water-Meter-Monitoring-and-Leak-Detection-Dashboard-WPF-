using AquaWatch.Core.Models;

namespace AquaWatch.UI.Models;

/// <summary>One row of the Alerts grid: the alert plus the meter and zone names, which the alert itself does not store.</summary>
public sealed record AlertRow(Alert Alert, string MeterSerial, string ZoneName)
{
    /// <summary>Text for the status column.</summary>
    public string StatusText => Alert.IsAcknowledged ? "Acknowledged" : "Open";
}
