namespace AquaWatch.Core.Contracts;

/// <summary>Outcome of one ingestion pass. Counts are real results from the run, never estimates.</summary>
/// <param name="ReadingsStored">Readings saved to the local database.</param>
/// <param name="UnknownMeterReadings">Readings skipped because their serial number is not registered locally.</param>
/// <param name="AlertsRaised">New alerts saved during this pass.</param>
/// <param name="SyncedAtUtc">When the pass finished, in UTC.</param>
public sealed record IngestionResult(int ReadingsStored, int UnknownMeterReadings, int AlertsRaised, DateTime SyncedAtUtc);
