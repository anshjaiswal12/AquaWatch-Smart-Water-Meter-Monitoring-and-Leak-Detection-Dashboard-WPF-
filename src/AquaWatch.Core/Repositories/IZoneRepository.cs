using AquaWatch.Core.Models;

namespace AquaWatch.Core.Repositories;

/// <summary>Data access for zones.</summary>
public interface IZoneRepository : IRepository<Zone>
{
    /// <summary>Returns all zones ordered by name.</summary>
    Task<IReadOnlyList<Zone>> GetAllAsync(CancellationToken cancellationToken = default);
}
