using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;

namespace AquaWatch.Core.Meters;

/// <summary>
/// The filters on the Meters screen. Each field is optional; a null field matches everything. Text search checks the
/// serial number, customer name and address, ignoring case.
/// </summary>
public sealed record MeterFilter(string? Text = null, MeterStatus? Status = null, int? ZoneId = null)
{
    /// <summary>True when the meter passes every active filter.</summary>
    public bool Matches(Meter meter)
    {
        if (ZoneId is { } zone && meter.ZoneId != zone)
        {
            return false;
        }

        if (Status is { } status && meter.Status != status)
        {
            return false;
        }

        var search = Text?.Trim();
        if (string.IsNullOrEmpty(search))
        {
            return true;
        }

        return Contains(meter.SerialNumber, search)
            || Contains(meter.CustomerName, search)
            || Contains(meter.Address, search);
    }

    /// <summary>Returns the meters that match, in their original order.</summary>
    public IReadOnlyList<Meter> Apply(IEnumerable<Meter> meters) => meters.Where(Matches).ToList();

    private static bool Contains(string value, string search) =>
        value.Contains(search, StringComparison.OrdinalIgnoreCase);
}
