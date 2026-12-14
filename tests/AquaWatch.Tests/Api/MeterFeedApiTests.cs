using System.Net;
using System.Net.Http.Json;
using AquaWatch.Api.Simulation;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Simulation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AquaWatch.Tests.Api;

public sealed class MeterFeedApiTests : IClassFixture<MeterFeedApiFactory>
{
    private readonly MeterFeedApiFactory _factory;

    public MeterFeedApiTests(MeterFeedApiFactory factory) => _factory = factory;

    private HttpClient ClientWithKey()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", MeterFeedApiFactory.TestApiKey);
        return client;
    }

    [Fact]
    public async Task Health_WithoutApiKey_ReturnsOk()
    {
        var response = await _factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Meters_WithoutApiKey_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync("/api/meters");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Meters_WithWrongApiKey_Returns401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "not-the-key");

        var response = await client.GetAsync("/api/meters");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Meters_WithApiKey_ReturnsTheWholeFleet()
    {
        var meters = await ClientWithKey().GetFromJsonAsync<List<SimulatedMeterDto>>("/api/meters");

        Assert.NotNull(meters);
        Assert.Equal(SimulatedFleet.Meters.Count, meters.Count);
        Assert.Contains(meters, m => m.SerialNumber == "AQ-1003");
    }

    [Fact]
    public async Task Readings_WithStoredData_ReturnsThoseReadings()
    {
        var store = _factory.Services.GetRequiredService<IReadingStore>();
        var at = new DateTime(2026, 1, 10, 3, 0, 0, DateTimeKind.Utc);
        store.Add([new MeterReadingDto("AQ-1003", at, 12.5, 2.5)]);

        var readings = await ClientWithKey().GetFromJsonAsync<List<MeterReadingDto>>(
            $"/api/readings?sinceUtc={Uri.EscapeDataString(at.AddMinutes(-1).ToString("O"))}");

        Assert.NotNull(readings);
        Assert.Contains(readings, r => r.SerialNumber == "AQ-1003" && r.VolumeLitres == 12.5);
    }

    [Fact]
    public async Task ReadingsLatest_WithApiKey_Returns200()
    {
        var response = await ClientWithKey().GetAsync("/api/readings/latest");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
