namespace AquaWatch.Core.Options;

/// <summary>
/// Connection settings for the third-party meter feed. Bound from the "MeterFeed" section (Options pattern).
/// Keep <see cref="ApiKey"/> in user secrets or environment variables, never in committed appsettings.
/// </summary>
public sealed class MeterFeedOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "MeterFeed";

    /// <summary>Base address of the feed, for example https://localhost:7001/.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>How often the ingestion service polls the feed, in seconds.</summary>
    public int PollingIntervalSeconds { get; set; } = 30;

    /// <summary>Name of the HTTP header that carries the API key.</summary>
    public string ApiKeyHeaderName { get; set; } = "X-Api-Key";

    /// <summary>Secret API key. Must come from user secrets or environment variables.</summary>
    public string ApiKey { get; set; } = string.Empty;
}
