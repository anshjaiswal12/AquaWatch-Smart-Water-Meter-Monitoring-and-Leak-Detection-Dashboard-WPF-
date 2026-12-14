namespace AquaWatch.UI.Models;

/// <summary>State of the connection to the meter feed, shown in the status bar.</summary>
public enum ApiConnectionState
{
    /// <summary>No sync has been attempted yet.</summary>
    Unknown,

    /// <summary>The last sync succeeded.</summary>
    Connected,

    /// <summary>A sync failed and the app is trying again.</summary>
    Retrying,

    /// <summary>Repeated syncs failed. The app keeps working from stored data.</summary>
    Offline
}
