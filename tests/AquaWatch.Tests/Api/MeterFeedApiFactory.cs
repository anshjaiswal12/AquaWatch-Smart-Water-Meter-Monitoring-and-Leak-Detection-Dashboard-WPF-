using AquaWatch.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AquaWatch.Tests.Api;

/// <summary>Runs the real Api in-process with a known key and the simulator switched off, so tests control the data.</summary>
public sealed class MeterFeedApiFactory : WebApplicationFactory<Program>
{
    /// <summary>The API key the tests send.</summary>
    public const string TestApiKey = "test-api-key";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ThirdPartyApi:ApiKey", TestApiKey);
        builder.UseSetting("Simulator:Enabled", "false");
    }
}
