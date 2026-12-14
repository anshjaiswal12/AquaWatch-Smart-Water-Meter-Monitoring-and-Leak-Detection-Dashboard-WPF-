using AquaWatch.Core.Contracts;

namespace AquaWatch.Core.Simulation;

/// <summary>Seed description of one simulated meter. Shared so the Api simulator and the database seed use the same serial numbers.</summary>
/// <param name="SerialNumber">Unique meter serial, for example AQ-1001.</param>
/// <param name="CustomerName">Synthetic customer name.</param>
/// <param name="Address">Synthetic street address.</param>
/// <param name="ZoneName">Zone the meter belongs to. Must be one of <see cref="SimulatedFleet.ZoneNames"/>.</param>
/// <param name="InstalledOn">Installation date.</param>
public sealed record SimulatedMeterSeed(
    string SerialNumber,
    string CustomerName,
    string Address,
    string ZoneName,
    DateOnly InstalledOn)
{
    /// <summary>Converts the seed to the shape the third-party feed publishes.</summary>
    public SimulatedMeterDto ToDto() => new(SerialNumber, CustomerName, ZoneName);
}

/// <summary>
/// The fixed simulated fleet: four zones and 25 meters. It is constant data, not a service, so a static class is appropriate here.
/// All names and addresses are synthetic.
/// </summary>
public static class SimulatedFleet
{
    /// <summary>Zone names in the order they are seeded. Zone ids are assigned from this order (1-based).</summary>
    public static IReadOnlyList<string> ZoneNames { get; } = ["Riverside", "Hillcrest", "Old Town", "Lakeview"];

    /// <summary>All simulated meters, in serial-number order.</summary>
    public static IReadOnlyList<SimulatedMeterSeed> Meters { get; } =
    [
        new("AQ-1001", "Household 01", "14 Birch Lane", "Riverside", new DateOnly(2019, 3, 12)),
        new("AQ-1002", "Household 02", "22 Birch Lane", "Riverside", new DateOnly(2019, 3, 12)),
        new("AQ-1003", "Household 03", "3 Cedar Court", "Riverside", new DateOnly(2020, 6, 1)),
        new("AQ-1004", "Household 04", "9 Cedar Court", "Riverside", new DateOnly(2020, 6, 1)),
        new("AQ-1005", "Household 05", "41 Mill Road", "Riverside", new DateOnly(2021, 2, 15)),
        new("AQ-1006", "Household 06", "7 Mill Road", "Riverside", new DateOnly(2021, 2, 15)),
        new("AQ-1007", "Household 07", "58 Mill Road", "Riverside", new DateOnly(2022, 9, 30)),
        new("AQ-1008", "Household 08", "2 Hill Crest Drive", "Hillcrest", new DateOnly(2018, 11, 5)),
        new("AQ-1009", "Household 09", "6 Hill Crest Drive", "Hillcrest", new DateOnly(2018, 11, 5)),
        new("AQ-1010", "Household 10", "18 Hill Crest Drive", "Hillcrest", new DateOnly(2019, 7, 19)),
        new("AQ-1011", "Household 11", "27 Summit Way", "Hillcrest", new DateOnly(2020, 4, 22)),
        new("AQ-1012", "Household 12", "31 Summit Way", "Hillcrest", new DateOnly(2020, 4, 22)),
        new("AQ-1013", "Household 13", "5 Summit Way", "Hillcrest", new DateOnly(2023, 1, 10)),
        new("AQ-1014", "Household 14", "44 Ridge Avenue", "Hillcrest", new DateOnly(2023, 1, 10)),
        new("AQ-1015", "Household 15", "10 Market Street", "Old Town", new DateOnly(2017, 8, 14)),
        new("AQ-1016", "Household 16", "12 Market Street", "Old Town", new DateOnly(2017, 8, 14)),
        new("AQ-1017", "Household 17", "16 Market Street", "Old Town", new DateOnly(2018, 5, 28)),
        new("AQ-1018", "Household 18", "1 Church Lane", "Old Town", new DateOnly(2019, 10, 2)),
        new("AQ-1019", "Household 19", "4 Church Lane", "Old Town", new DateOnly(2021, 6, 17)),
        new("AQ-1020", "Household 20", "8 Church Lane", "Old Town", new DateOnly(2022, 3, 8)),
        new("AQ-1021", "Household 21", "3 Lakeshore Drive", "Lakeview", new DateOnly(2020, 9, 9)),
        new("AQ-1022", "Household 22", "11 Lakeshore Drive", "Lakeview", new DateOnly(2020, 9, 9)),
        new("AQ-1023", "Household 23", "19 Lakeshore Drive", "Lakeview", new DateOnly(2021, 11, 23)),
        new("AQ-1024", "Household 24", "26 Willow Bend", "Lakeview", new DateOnly(2022, 5, 12)),
        new("AQ-1025", "Household 25", "33 Willow Bend", "Lakeview", new DateOnly(2024, 4, 4)),
    ];
}
