namespace AquaWatch.Core.Enums;

/// <summary>Operational state of a meter, as tracked by the utility.</summary>
public enum MeterStatus
{
    /// <summary>Installed and reporting normally.</summary>
    Active,

    /// <summary>Installed but not currently in service.</summary>
    Inactive,

    /// <summary>Has a hardware or data fault and needs attention.</summary>
    Faulty,

    /// <summary>Being serviced; readings may be unreliable.</summary>
    UnderMaintenance
}
