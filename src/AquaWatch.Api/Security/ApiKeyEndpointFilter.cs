using System.Security.Cryptography;
using System.Text;
using AquaWatch.Api.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace AquaWatch.Api.Security;

/// <summary>
/// Endpoint filter (Chain of Responsibility in the ASP.NET pipeline) that checks the API key header.
/// It returns 401 ProblemDetails when the header is missing or wrong. The comparison is constant-time so timing does not reveal the key.
/// </summary>
public sealed class ApiKeyEndpointFilter(IOptions<ThirdPartyApiOptions> options) : IEndpointFilter
{
    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var settings = options.Value;
        var provided = context.HttpContext.Request.Headers[settings.ApiKeyHeaderName].ToString();

        if (!IsValid(provided, settings.ApiKey))
        {
            return Results.Problem(
                title: "Missing or invalid API key",
                detail: $"Send a valid key in the {settings.ApiKeyHeaderName} header.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return await next(context);
    }

    private static bool IsValid(string provided, string expected)
    {
        if (string.IsNullOrEmpty(provided) || string.IsNullOrEmpty(expected))
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
