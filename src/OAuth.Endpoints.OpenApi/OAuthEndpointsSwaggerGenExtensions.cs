using Swashbuckle.AspNetCore.SwaggerGen;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// Extension methods that describe the OAuth endpoints in a Swashbuckle document.
/// </summary>
public static class OAuthEndpointsSwaggerGenExtensions
{
    /// <summary>
    /// Adds the OAuth endpoint operation and document filters to Swashbuckle. The endpoints
    /// mapped by <see cref="OAuthEndpointRouteBuilder"/> get form-urlencoded request bodies,
    /// RFC 6749/7662/7009 response schemas, the <c>OAuth</c> tag, stable operation ids, and the
    /// <c>OAuthBasic</c> security requirement where client authentication is used.
    /// </summary>
    /// <param name="options">The Swashbuckle options to configure.</param>
    /// <returns>The same options instance.</returns>
    public static SwaggerGenOptions AddOAuthEndpoints(this SwaggerGenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.OperationFilter<OAuthOperationFilter>();
        options.DocumentFilter<OAuthDocumentFilter>();
        return options;
    }
}
