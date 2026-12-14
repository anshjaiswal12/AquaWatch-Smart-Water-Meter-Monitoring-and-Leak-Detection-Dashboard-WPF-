using AquaWatch.Core.Models;

namespace AquaWatch.Tests.Anomaly;

/// <summary>Builds readings for tests. Times are UTC, so tests read the same way on any machine.</summary>
internal static class ReadingBuilder
{
    public static readonly DateTime Day = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Creates readings at a fixed step, with the same flow and volume on each.</summary>
    public static List<Reading> Series(DateTime start, int count, double flow, double volume, int stepMinutes = 5)
    {
        return Enumerable.Range(0, count)
            .Select(i => new Reading
            {
                MeterId = 1,
                TimestampUtc = start.AddMinutes(i * stepMinutes),
                FlowRateLitresPerMinute = flow,
                VolumeLitres = volume,
            })
            .ToList();
    }

    /// <summary>Creates one reading per volume, at 10-minute steps from <paramref name="start"/>.</summary>
    public static List<Reading> Volumes(DateTime start, params double[] volumes)
    {
        return volumes
            .Select((volume, i) => new Reading
            {
                MeterId = 1,
                TimestampUtc = start.AddMinutes(i * 10),
                FlowRateLitresPerMinute = 1,
                VolumeLitres = volume,
            })
            .ToList();
    }

    public static List<Reading> Concat(params IEnumerable<Reading>[] parts) => parts.SelectMany(p => p).OrderBy(r => r.TimestampUtc).ToList();
}
