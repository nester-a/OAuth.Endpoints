using Microsoft.OpenApi;
using OAuth.Endpoints.Authentication;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// Registers the <c>OAuthBasic</c> HTTP Basic security scheme on an OpenAPI document.
/// </summary>
internal static class OAuthOpenApiSecurity
{
    private const string Description =
        "OAuth 2.0 client authentication with HTTP Basic (RFC 6749, Section 2.3.1). " +
        "The client_id and client_secret are form-urlencoded and sent in the Authorization header.";

    /// <summary>
    /// Adds the <c>OAuthBasic</c> security scheme to the document when it is not already
    /// registered.
    /// </summary>
    /// <param name="document">The OpenAPI document.</param>
    public static void EnsureScheme(OpenApiDocument document)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes.TryAdd(OAuthBasicAuthentication.SchemeName, CreateScheme());
    }

    private static OpenApiSecurityScheme CreateScheme()
    {
        return new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "basic",
            Description = Description,
        };
    }
}
