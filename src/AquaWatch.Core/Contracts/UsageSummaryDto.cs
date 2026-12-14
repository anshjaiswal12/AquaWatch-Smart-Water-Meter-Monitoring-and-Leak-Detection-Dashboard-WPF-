namespace AquaWatch.Core.Contracts;

/// <summary>Headline totals for a time range, shown as KPI cards on the dashboard.</summary>
/// <param name="FromUtc">Start of the range, inclusive, in UTC.</param>
/// <param name="ToUtc">End of the range, exclusive, in UTC.</param>
/// <param name="TotalVolumeLitres">Sum of volume across all readings in the range.</param>
/// <param name="MeterCount">Number of distinct meters that reported in the range.</param>
/// <param name="ReadingCount">Number of readings in the range.</param>
public sealed record UsageSummaryDto(
    DateTime FromUtc,
    DateTime ToUtc,
    double TotalVolumeLitres,
    int MeterCount,
    int ReadingCount);
