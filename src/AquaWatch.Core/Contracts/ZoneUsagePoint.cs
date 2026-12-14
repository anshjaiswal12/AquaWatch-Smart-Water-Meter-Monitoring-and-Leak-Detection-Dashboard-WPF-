namespace AquaWatch.Core.Contracts;

/// <summary>Usage for one zone in one time bucket. Produced by SQL aggregation and plotted in charts.</summary>
/// <param name="ZoneId">Zone the usage belongs to.</param>
/// <param name="ZoneName">Zone name, included so charts do not need a second lookup.</param>
/// <param name="BucketStartUtc">Start of the hour or day bucket, in UTC.</param>
/// <param name="VolumeLitres">Total volume in this zone and bucket.</param>
public sealed record ZoneUsagePoint(int ZoneId, string ZoneName, DateTime BucketStartUtc, double VolumeLitres);
