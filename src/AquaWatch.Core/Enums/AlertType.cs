namespace AquaWatch.Core.Enums;

/// <summary>Category of anomaly raised by the rule engine.</summary>
public enum AlertType
{
    /// <summary>Flow stays above a threshold during night hours, a common sign of a leak.</summary>
    NightTimeContinuousFlow,

    /// <summary>A reading is far above the recent baseline.</summary>
    UsageSpike
}
