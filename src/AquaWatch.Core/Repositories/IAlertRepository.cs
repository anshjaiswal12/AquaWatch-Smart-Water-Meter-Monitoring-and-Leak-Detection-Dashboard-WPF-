using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;

namespace AquaWatch.Core.Repositories;

/// <summary>Data access for alerts.</summary>
public interface IAlertRepository : IRepository<Alert>
{
    /// <summary>Returns alerts that have not been acknowledged yet, newest first.</summary>
    Task<IReadOnlyList<Alert>> GetUnacknowledgedAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns alerts matching every non-null field of <paramref name="filter"/>, newest first.</summary>
    Task<IReadOnlyList<Alert>> GetFilteredAsync(AlertFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks for an unacknowledged alert of the given type on a meter, detected at or after <paramref name="sinceUtc"/>.
    /// The anomaly service uses this for duplicate suppression (cool-down).
    /// </summary>
    Task<bool> ExistsUnacknowledgedSinceAsync(int meterId, AlertType type, DateTime sinceUtc, CancellationToken cancellationToken = default);
}
