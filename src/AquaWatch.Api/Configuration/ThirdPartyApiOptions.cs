namespace AquaWatch.Api.Configuration;

/// <summary>
/// API-key settings that make the Api behave like a third-party integration. Bound from "ThirdPartyApi".
/// The key must come from user secrets or an environment variable, never committed.
/// </summary>
public sealed class ThirdPartyApiOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "ThirdPartyApi";

    /// <summary>Header that must carry the key.</summary>
    public string ApiKeyHeaderName { get; set; } = "X-Api-Key";

    /// <summary>Shared secret that clients must send.</summary>
    public string ApiKey { get; set; } = string.Empty;
}
