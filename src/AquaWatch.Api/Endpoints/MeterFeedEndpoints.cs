using AquaWatch.Api.Configuration;
using AquaWatch.Api.Security;
using AquaWatch.Api.Simulation;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Simulation;
using AquaWatch.Core.Time;
using Microsoft.Extensions.Options;

namespace AquaWatch.Api.Endpoints;

/// <summary>Response of the health endpoint.</summary>
/// <param name="Status">Always "Healthy" when the process answers.</param>
/// <param name="UtcNow">Server time in UTC.</param>
/// <param name="SimulatorEnabled">Whether the meter simulator is generating readings.</param>
public sealed record HealthResponse(string Status, DateTime UtcNow, bool SimulatorEnabled);

/// <summary>Maps the feed endpoints. Everything under /api needs the API key. /api/health is public so load balancers can probe it.</summary>
public static class MeterFeedEndpoints
{
    /// <summary>Maps the meter feed endpoints onto the app.</summary>
    public static IEndpointRouteBuilder MapMeterFeedEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", (IClock clock, IOptions<SimulatorOptions> simulator) =>
                Results.Ok(new HealthResponse("Healthy", clock.UtcNow, simulator.Value.Enabled)))
            .WithName("GetHealth")
            .WithSummary("Liveness check. No API key required.");

        var api = app.MapGroup("/api").AddEndpointFilter<ApiKeyEndpointFilter>();

        api.MapGet("/meters", () =>
                Results.Ok(SimulatedFleet.Meters.Select(m => m.ToDto()).ToList()))
            .WithName("GetMeters")
            .WithSummary("The simulated meter fleet.")
            .Produces<IReadOnlyList<SimulatedMeterDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        api.MapGet("/readings/latest", (IReadingStore store) =>
                Results.Ok(store.GetLatestPerMeter()))
            .WithName("GetLatestReadings")
            .WithSummary("The newest reading of each meter.")
            .Produces<IReadOnlyList<MeterReadingDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        api.MapGet("/readings", (DateTime? sinceUtc, IReadingStore store) =>
            {
                // Default window: the last hour of simulated time. The newest reading defines "now" in simulated time.
                var since = sinceUtc?.ToUniversalTime()
                    ?? (store.NewestTimestampUtc - TimeSpan.FromHours(1))
                    ?? DateTime.MinValue;
                return Results.Ok(store.GetSince(since));
            })
            .WithName("GetReadings")
            .WithSummary("Readings at or after sinceUtc (default: the last simulated hour).")
            .Produces<IReadOnlyList<MeterReadingDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }
}
