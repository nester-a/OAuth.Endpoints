using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints;

/// <summary>
/// Route builder returned by <see cref="OAuthEndpoints.MapOAuthEndpoints"/>.
/// Exposes optional endpoints that can only be mapped together with the core OAuth endpoints.
/// </summary>
public sealed class OAuthEndpointRouteBuilder : IEndpointRouteBuilder
{
    private readonly IEndpointRouteBuilder inner;

    internal OAuthEndpointRouteBuilder(IEndpointRouteBuilder inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        this.inner = inner;
    }

    /// <inheritdoc />
    public IServiceProvider ServiceProvider => inner.ServiceProvider;

    /// <inheritdoc />
    public ICollection<EndpointDataSource> DataSources => inner.DataSources;

    /// <inheritdoc />
    public IApplicationBuilder CreateApplicationBuilder() => inner.CreateApplicationBuilder();

    /// <summary>
    /// Maps <c>POST /oauth/introspect</c> (RFC 7662).
    /// Requires an <see cref="ITokenIntrospectionService"/> registration.
    /// </summary>
    public OAuthEndpointRouteBuilder MapIntrospect()
    {
        EnsureRegistered<ITokenIntrospectionService>();
        inner.MapPost("/oauth/introspect", (Delegate)IntrospectionEndpoint.HandleAsync)
            .WithName(OAuthEndpointMetadata.Introspect)
            .WithTags(OAuthEndpointMetadata.Tag)
            .ProducesJson(
                StatusCodes.Status200OK,
                StatusCodes.Status400BadRequest,
                StatusCodes.Status401Unauthorized)
            .RequireAuthorization(new AuthorizeAttribute
            {
                Policy = RequireClientRequirement.PolicyName,
                AuthenticationSchemes = OAuthBasicAuthentication.SchemeName,
            });
        ServiceProvider.GetRequiredService<OAuthMetadataState>().IntrospectionMapped = true;
        return this;
    }

    /// <summary>
    /// Maps <c>POST /oauth/revoke</c> (RFC 7009).
    /// Requires an <see cref="ITokenRevocationService"/> registration.
    /// </summary>
    public OAuthEndpointRouteBuilder MapRevoke()
    {
        EnsureRegistered<ITokenRevocationService>();
        inner.MapPost("/oauth/revoke", (Delegate)RevocationEndpoint.HandleAsync)
            .WithName(OAuthEndpointMetadata.Revoke)
            .WithTags(OAuthEndpointMetadata.Tag)
            .Produces(StatusCodes.Status200OK)
            .ProducesJson(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized)
            .RequireAuthorization(new AuthorizeAttribute
            {
                Policy = RequireClientRequirement.PolicyName,
                AuthenticationSchemes = OAuthBasicAuthentication.SchemeName,
            });
        ServiceProvider.GetRequiredService<OAuthMetadataState>().RevocationMapped = true;
        return this;
    }

    /// <summary>
    /// Maps <c>GET /.well-known/oauth-authorization-server</c> (RFC 8414).
    /// Requires the issuer configured with <see cref="OAuthEndpointsServicesBuilder.WithIssuer"/>.
    /// </summary>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="InvalidOperationException">The issuer is not configured.</exception>
    public OAuthEndpointRouteBuilder MapMetadata()
    {
        var issuer = ServiceProvider.GetService<IssuerProvider>();
        if (issuer?.Issuer is null)
        {
            throw new InvalidOperationException(
                "WithIssuer must be called before mapping the authorization server metadata endpoint.");
        }

        inner.MapGet("/.well-known/oauth-authorization-server", (Delegate)MetadataEndpoint.Handle)
            .WithName(OAuthEndpointMetadata.Metadata)
            .WithTags(OAuthEndpointMetadata.Tag)
            .ProducesJson(StatusCodes.Status200OK)
            .AllowAnonymous();

        if (!string.IsNullOrEmpty(issuer.Path))
        {
            inner.MapGet("/.well-known/oauth-authorization-server/{**path}", (Delegate)MetadataEndpoint.Handle)
                .AllowAnonymous();
        }

        return this;
    }

    private void EnsureRegistered<T>() where T : class
    {
        var isService = ServiceProvider.GetService<IServiceProviderIsService>();
        if (isService?.IsService(typeof(T)) == true)
        {
            return;
        }

        // IServiceProviderIsService is registered by the default DI container. If a custom
        // container does not provide it, fall back to resolving the service directly.
        if (isService is null && ServiceProvider.GetService<T>() is not null)
        {
            return;
        }

        throw new InvalidOperationException(
            $"{typeof(T).Name} must be registered before mapping this endpoint.");
    }
}
