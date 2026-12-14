using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;

namespace AquaWatch.Core.Repositories;

/// <summary>Data access for readings. Aggregations run in the database, never by loading every row into memory.</summary>
public interface IReadingRepository : IRepository<Reading>
{
    /// <summary>Saves a batch of readings in one round trip.</summary>
    Task AddRangeAsync(IReadOnlyCollection<Reading> readings, CancellationToken cancellationToken = default);

    /// <summary>Returns one meter's readings in a time range, oldest first.</summary>
    /// <param name="fromUtc">Start of the range, inclusive.</param>
    /// <param name="toUtc">End of the range, exclusive.</param>
    Task<IReadOnlyList<Reading>> GetByMeterInRangeAsync(int meterId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    /// <summary>Returns the newest reading for every meter that has at least one reading.</summary>
    Task<IReadOnlyList<Reading>> GetLatestPerMeterAsync(CancellationToken cancellationToken = default);

    /// <summary>Sums volume per zone per hour or day bucket within a time range.</summary>
    /// <param name="fromUtc">Start of the range, inclusive.</param>
    /// <param name="toUtc">End of the range, exclusive.</param>
    /// <param name="bucket">Hour or day grouping.</param>
    Task<IReadOnlyList<ZoneUsagePoint>> GetUsageByZoneAsync(DateTime fromUtc, DateTime toUtc, UsageBucket bucket, CancellationToken cancellationToken = default);
    /// <summary>Headline totals for a range: total volume, distinct meters and readings. Computed in SQL.</summary>
    Task<UsageSummaryDto> GetSummaryAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}
