using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Contracts;

/// <summary>
/// Raw output of one anomaly rule. It describes what was seen, not how serious it is.
/// The anomaly detection service maps findings to a severity.
/// </summary>
/// <param name="Type">Which rule produced the finding.</param>
/// <param name="StartUtc">First reading in the anomalous run, in UTC.</param>
/// <param name="EndUtc">Last reading in the anomalous run, in UTC.</param>
/// <param name="Magnitude">Unitless size of the anomaly. Each rule defines it, for example how far above the threshold it went.</param>
/// <param name="ReadingCount">How many consecutive readings make up the anomaly.</param>
public sealed record AnomalyFinding(
    AlertType Type,
    DateTime StartUtc,
    DateTime EndUtc,
    double Magnitude,
    int ReadingCount);
