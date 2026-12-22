using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints;

/// <summary>
/// Serves RFC 8414 authorization server metadata.
/// </summary>
internal static class MetadataEndpoint
{
    private const string AuthenticationMethod = "client_secret_basic";

    internal static IResult Handle(HttpContext context)
    {
        var services = context.RequestServices;
        var issuer = services.GetRequiredService<IssuerProvider>();

        if (issuer.Issuer is not { Length: > 0 } issuerValue)
        {
            return Results.NotFound();
        }

        var path = context.Request.RouteValues.TryGetValue("path", out var routeValue)
            ? routeValue?.ToString()
            : null;

        if (!string.IsNullOrEmpty(path) &&
            !string.Equals(path.Trim('/'), issuer.Path, StringComparison.Ordinal))
        {
            return Results.NotFound();
        }

        var state = services.GetRequiredService<OAuthMetadataState>();
        var grants = services
            .GetServices<TokenRequestGrantRegistration>()
            .Select(registration => registration.GrantType)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var metadata = new Dictionary<string, object>(12)
        {
            ["issuer"] = issuerValue,
            ["authorization_endpoint"] = issuer.Endpoint("authorize"),
            ["token_endpoint"] = issuer.Endpoint("token"),
            ["response_types_supported"] = new[] { "code" },
            ["grant_types_supported"] = grants,
            ["token_endpoint_auth_methods_supported"] = new[] { AuthenticationMethod },
            ["authorization_response_iss_parameter_supported"] = true,
        };

        if (state.IntrospectionMapped)
        {
            metadata["introspection_endpoint"] = issuer.Endpoint("introspect");
            metadata["introspection_endpoint_auth_methods_supported"] = new[] { AuthenticationMethod };
        }

        if (state.RevocationMapped)
        {
            metadata["revocation_endpoint"] = issuer.Endpoint("revoke");
            metadata["revocation_endpoint_auth_methods_supported"] = new[] { AuthenticationMethod };
        }

        if (services.GetService<PkceProcessor>() is { } pkce)
        {
            metadata["code_challenge_methods_supported"] = pkce.SupportedMethods.ToArray();
        }

        context.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Json(metadata);
    }
}
