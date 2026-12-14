using System.Net;
using System.Net.Http;
using AquaWatch.Core.Feed;
using Xunit;

namespace AquaWatch.Tests.Feed;

public sealed class MeterFeedClientTests
{
    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }

    private static (MeterFeedClient Client, FakeHandler Handler) Build(HttpStatusCode status, string body)
    {
        var handler = new FakeHandler(status, body);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://feed.test/") };
        return (new MeterFeedClient(http), handler);
    }

    [Fact]
    public async Task GetFleet_ParsesCamelCaseJson()
    {
        var (client, handler) = Build(HttpStatusCode.OK,
            """[{"serialNumber":"AQ-1001","customerName":"Household 01","zoneName":"Riverside"}]""");

        var fleet = await client.GetFleetAsync();

        Assert.Equal("http://feed.test/api/meters", handler.LastUri!.ToString());
        Assert.Single(fleet);
        Assert.Equal("AQ-1001", fleet[0].SerialNumber);
        Assert.Equal("Riverside", fleet[0].ZoneName);
    }

    [Fact]
    public async Task GetReadingsSince_SendsUtcTimestampInIsoFormat()
    {
        var (client, handler) = Build(HttpStatusCode.OK, "[]");

        await client.GetReadingsSinceAsync(new DateTime(2026, 1, 10, 23, 0, 0, DateTimeKind.Utc));

        Assert.Contains("sinceUtc=2026-01-10T23%3A00%3A00.0000000Z", handler.LastUri!.ToString());
    }

    [Fact]
    public async Task GetReadingsWithoutSince_UsesTheFeedDefaultWindow()
    {
        var (client, handler) = Build(HttpStatusCode.OK, "[]");

        await client.GetReadingsSinceAsync(null);

        Assert.Equal("http://feed.test/api/readings", handler.LastUri!.ToString());
    }

    [Fact]
    public async Task GetReadings_ParsesUtcTimestamps()
    {
        var (client, _) = Build(HttpStatusCode.OK,
            """[{"serialNumber":"AQ-1003","timestampUtc":"2026-01-11T00:05:00Z","volumeLitres":0.5,"flowRateLitresPerMinute":2.4}]""");

        var readings = await client.GetReadingsSinceAsync(null);

        Assert.Equal(DateTimeKind.Utc, readings[0].TimestampUtc.Kind);
        Assert.Equal(new DateTime(2026, 1, 11, 0, 5, 0, DateTimeKind.Utc), readings[0].TimestampUtc);
        Assert.Equal(2.4, readings[0].FlowRateLitresPerMinute);
    }

    [Fact]
    public async Task Unauthorized_ThrowsAccessDenied_WithoutSecrets()
    {
        var (client, _) = Build(HttpStatusCode.Unauthorized, "{}");

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.GetFleetAsync());

        Assert.Equal("The meter feed rejected the API key.", exception.Message);
    }

    [Fact]
    public async Task ServerError_ThrowsHttpRequestException()
    {
        var (client, _) = Build(HttpStatusCode.InternalServerError, "{}");

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetFleetAsync());
    }
}
