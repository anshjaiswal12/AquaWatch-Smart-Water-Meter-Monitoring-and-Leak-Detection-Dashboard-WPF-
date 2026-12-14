using AquaWatch.Core.Contracts;

namespace AquaWatch.Api.Simulation;

/// <summary>
/// Holds recent simulated readings. Implementations must be safe to call from the simulator thread and request threads at the same time.
/// </summary>
public interface IReadingStore
{
    /// <summary>Timestamp of the newest stored reading, or null when the store is empty.</summary>
    DateTime? NewestTimestampUtc { get; }

    /// <summary>Adds readings and drops any that fall outside the retention window.</summary>
    void Add(IEnumerable<MeterReadingDto> readings);

    /// <summary>Returns readings at or after <paramref name="sinceUtc"/>, oldest first.</summary>
    IReadOnlyList<MeterReadingDto> GetSince(DateTime sinceUtc);

    /// <summary>Returns the newest reading of each meter.</summary>
    IReadOnlyList<MeterReadingDto> GetLatestPerMeter();
}
