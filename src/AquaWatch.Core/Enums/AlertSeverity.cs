namespace AquaWatch.Core.Enums;

/// <summary>How urgent an alert is. Mapping rules live in the anomaly detection service (Step 4).</summary>
public enum AlertSeverity
{
    Low,
    Medium,
    High,
    Critical
}
