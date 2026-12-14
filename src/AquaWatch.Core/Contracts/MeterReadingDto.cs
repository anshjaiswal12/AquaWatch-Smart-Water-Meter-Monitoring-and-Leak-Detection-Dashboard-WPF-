namespace AquaWatch.Core.Contracts;

/// <summary>A single reading as published by the third-party feed. Times are always UTC.</summary>
/// <param name="SerialNumber">Serial number of the meter that produced the reading.</param>
/// <param name="TimestampUtc">When the reading was taken, in UTC.</param>
/// <param name="VolumeLitres">Volume consumed in this interval, in litres.</param>
/// <param name="FlowRateLitresPerMinute">Instantaneous flow rate at the time of the reading.</param>
public sealed record MeterReadingDto(
    string SerialNumber,
    DateTime TimestampUtc,
    double VolumeLitres,
    double FlowRateLitresPerMinute);
