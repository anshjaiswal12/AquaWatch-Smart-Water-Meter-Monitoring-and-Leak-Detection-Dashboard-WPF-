using AquaWatch.Core.Models;

namespace AquaWatch.Core.Repositories;

/// <summary>Data access for meters.</summary>
public interface IMeterRepository : IRepository<Meter>
{
    /// <summary>Returns all meters ordered by serial number.</summary>
    Task<IReadOnlyList<Meter>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the meters that belong to one zone.</summary>
    Task<IReadOnlyList<Meter>> GetByZoneAsync(int zoneId, CancellationToken cancellationToken = default);

    /// <summary>Finds a meter by its serial number, or returns null. Used to map feed readings to local meters.</summary>
    Task<Meter?> GetBySerialNumberAsync(string serialNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a serial number is already used. Pass <paramref name="excludingMeterId"/> when editing,
    /// so a meter does not conflict with itself.
    /// </summary>
    Task<bool> SerialNumberExistsAsync(string serialNumber, int? excludingMeterId, CancellationToken cancellationToken = default);
}
