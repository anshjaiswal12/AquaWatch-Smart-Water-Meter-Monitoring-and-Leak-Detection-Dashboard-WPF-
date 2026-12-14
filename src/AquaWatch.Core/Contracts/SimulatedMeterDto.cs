namespace AquaWatch.Core.Contracts;

/// <summary>A meter as published by the third-party feed. Shared by the Api (producer) and the UI (consumer).</summary>
/// <param name="SerialNumber">Serial number, the only identifier the feed uses to name a meter.</param>
/// <param name="CustomerName">Customer the meter is registered to.</param>
/// <param name="ZoneName">Name of the zone the meter sits in.</param>
public sealed record SimulatedMeterDto(string SerialNumber, string CustomerName, string ZoneName);
