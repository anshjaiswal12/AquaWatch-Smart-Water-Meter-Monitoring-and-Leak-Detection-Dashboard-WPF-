using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Models;

/// <summary>A detected anomaly on a meter that a user can review and acknowledge.</summary>
public sealed class Alert
{
    public int Id { get; set; }

    public int MeterId { get; set; }

    public AlertType Type { get; set; }

    public AlertSeverity Severity { get; set; }

    public string Message { get; set; } = string.Empty;

    public DateTime DetectedAtUtc { get; set; }

    public bool IsAcknowledged { get; set; }

    public DateTime? AcknowledgedAtUtc { get; set; }
}
