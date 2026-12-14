using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;

namespace AquaWatch.Core.Services;

/// <summary>
/// One anomaly rule, implemented as a Strategy. Each rule is a separate class; the detection service runs all of them.
/// Rules must be pure: same readings and options give the same findings, with no database, UI, or clock access.
/// Adding a rule means adding a class and one DI registration (Open/Closed Principle).
/// </summary>
public interface IAnomalyRule
{
    /// <summary>The alert type this rule produces.</summary>
    AlertType Type { get; }

    /// <summary>Finds anomalies in readings that are sorted oldest first.</summary>
    IReadOnlyList<AnomalyFinding> Evaluate(IReadOnlyList<Reading> readings);
}
