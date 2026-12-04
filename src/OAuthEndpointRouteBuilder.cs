using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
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
            .RequireAuthorization(RequireClientRequirement.PolicyName);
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
            .RequireAuthorization(RequireClientRequirement.PolicyName);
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
