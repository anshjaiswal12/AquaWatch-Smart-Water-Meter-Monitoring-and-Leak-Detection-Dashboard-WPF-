using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Contracts;

/// <summary>Optional filters for listing alerts. A null field means "do not filter on this".</summary>
public sealed record AlertFilter(
    AlertSeverity? Severity = null,
    AlertType? Type = null,
    int? ZoneId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    bool? IsAcknowledged = null);
