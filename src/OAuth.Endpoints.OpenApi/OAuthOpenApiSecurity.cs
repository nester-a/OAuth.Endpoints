using Microsoft.OpenApi;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.OpenApi.Resources;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// Registers the <c>OAuthBasic</c> HTTP Basic security scheme on an OpenAPI document.
/// </summary>
internal static class OAuthOpenApiSecurity
{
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
            Description = OpenApiStrings.OAuthBasicSecuritySchemeDescription,
        };
    }
}
