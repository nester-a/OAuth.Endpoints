using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Metadata;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Internal conventions that attach response status-code metadata to the OAuth endpoints
/// without requiring a response DTO type. The companion OAuth.Endpoints.OpenApi package
/// provides the full request and response schemas.
/// </summary>
internal static class OAuthEndpointMetadataExtensions
{
    /// <summary>
    /// Adds <c>application/json</c> response status codes to the endpoint.
    /// </summary>
    public static RouteHandlerBuilder ProducesJson(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
        {
            builder.WithMetadata(new ProducesResponseTypeMetadata(statusCode, null, ["application/json"]));
        }

        return builder;
    }

    /// <summary>
    /// Adds <c>text/html</c> response status codes to the endpoint.
    /// </summary>
    public static RouteHandlerBuilder ProducesHtml(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
        {
            builder.WithMetadata(new ProducesResponseTypeMetadata(statusCode, null, ["text/html"]));
        }

        return builder;
    }
}
