using System.Globalization;
using System.Net;
using System.Text.Json;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Services;

namespace AquaWatch.Core.Feed;

/// <summary>
/// HTTP adapter for the meter feed (the Api project). It uses only the BCL, so Core keeps zero NuGet dependencies.
/// The caller configures the base address and the API key header on the <see cref="HttpClient"/>, which keeps the secret out of this class.
/// </summary>
public sealed class MeterFeedClient(HttpClient http) : IMeterFeedClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<IReadOnlyList<SimulatedMeterDto>> GetFleetAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<SimulatedMeterDto>>("api/meters", cancellationToken) ?? [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<MeterReadingDto>> GetReadingsSinceAsync(DateTime? sinceUtc, CancellationToken cancellationToken = default)
    {
        var path = sinceUtc is { } since
            ? "api/readings?sinceUtc=" + Uri.EscapeDataString(since.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))
            : "api/readings";

        return await GetAsync<List<MeterReadingDto>>(path, cancellationToken) ?? [];
    }

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Not retried: the key is wrong, and retrying will not fix it.
            throw new UnauthorizedAccessException("The meter feed rejected the API key.");
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }
}
