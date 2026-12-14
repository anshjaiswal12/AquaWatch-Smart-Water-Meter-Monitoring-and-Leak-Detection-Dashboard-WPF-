using AquaWatch.Api.Configuration;
using AquaWatch.Core.Contracts;
using Microsoft.Extensions.Options;

namespace AquaWatch.Api.Simulation;

/// <summary>
/// Thread-safe in-memory store with a sliding retention window measured in simulated time (newest reading minus retention).
/// A single lock is enough here: writes come from one background loop and reads are small.
/// </summary>
public sealed class InMemoryReadingStore(IOptions<SimulatorOptions> options) : IReadingStore
{
    private readonly object _gate = new();
    private readonly List<MeterReadingDto> _readings = [];
    private readonly TimeSpan _retention = TimeSpan.FromMinutes(options.Value.RetentionMinutes);

    /// <inheritdoc />
    public DateTime? NewestTimestampUtc
    {
        get
        {
            lock (_gate)
            {
                return _readings.Count == 0 ? null : _readings.Max(r => r.TimestampUtc);
            }
        }
    }

    /// <inheritdoc />
    public void Add(IEnumerable<MeterReadingDto> readings)
    {
        lock (_gate)
        {
            _readings.AddRange(readings);
            if (_readings.Count == 0)
            {
                return;
            }

            var cutoff = _readings.Max(r => r.TimestampUtc) - _retention;
            _readings.RemoveAll(r => r.TimestampUtc < cutoff);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<MeterReadingDto> GetSince(DateTime sinceUtc)
    {
        lock (_gate)
        {
            return _readings
                .Where(r => r.TimestampUtc >= sinceUtc)
                .OrderBy(r => r.TimestampUtc)
                .ThenBy(r => r.SerialNumber, StringComparer.Ordinal)
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<MeterReadingDto> GetLatestPerMeter()
    {
        lock (_gate)
        {
            return _readings
                .GroupBy(r => r.SerialNumber, StringComparer.Ordinal)
                .Select(g => g.OrderByDescending(r => r.TimestampUtc).First())
                .OrderBy(r => r.SerialNumber, StringComparer.Ordinal)
                .ToList();
        }
    }
}
