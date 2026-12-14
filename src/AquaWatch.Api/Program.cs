using AquaWatch.Api.Configuration;
using AquaWatch.Api.Endpoints;
using AquaWatch.Api.Security;
using AquaWatch.Api.Simulation;
using AquaWatch.Core.Time;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Options pattern: settings are bound from configuration and validated before the app starts.
builder.Services
    .AddOptions<SimulatorOptions>()
    .Bind(builder.Configuration.GetSection(SimulatorOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<ThirdPartyApiOptions>()
    .Bind(builder.Configuration.GetSection(ThirdPartyApiOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
        "ThirdPartyApi:ApiKey is not set. Use user secrets or the ThirdPartyApi__ApiKey environment variable.")
    .ValidateOnStart();

// Dependency injection: every service is registered here, the composition root for the Api.
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IReadingStore, InMemoryReadingStore>();
builder.Services.AddSingleton<ReadingGenerator>();
builder.Services.AddSingleton<ApiKeyEndpointFilter>();
builder.Services.AddHostedService<MeterSimulatorService>();

// Errors are returned as RFC 7807 ProblemDetails.
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(swagger =>
{
    swagger.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AquaWatch Meter Feed (simulated third-party API)",
        Version = "v1",
        Description = "Simulated smart-metering feed consumed by the AquaWatch desktop app.",
    });
    swagger.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Name = "X-Api-Key",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Shared API key. Required on every /api endpoint except /api/health.",
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.MapMeterFeedEndpoints();

app.Run();

/// <summary>Entry point marker so integration tests can reference the app.</summary>
public partial class Program;
