using Microsoft.Extensions.DependencyInjection.Extensions;

namespace OAuth.Endpoints;

/// <summary>
/// The builder returned by <see cref="OAuthEndpoints.AddOAuthEndpointsSupport"/>.
/// Exposes optional OAuth features that can only be configured together with the core endpoints.
/// </summary>
public sealed class OAuthEndpointsServicesBuilder
{
    private readonly IServiceCollection services;

    internal OAuthEndpointsServicesBuilder(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        this.services = services;
    }

    /// <summary>
    /// Gets the underlying service collection.
    /// </summary>
    public IServiceCollection Services => services;

    /// <summary>
    /// Enables RFC 8707 resource indicators for the OAuth endpoints.
    /// </summary>
    /// <param name="configure">An optional callback that configures <see cref="ResourceIndicatorOptions"/>.</param>
    /// <returns>The same builder instance.</returns>
    /// <remarks>
    /// When this method is not called, the <c>resource</c> parameter is ignored and the endpoints
    /// behave as before. When it is called, token requests may include <c>resource</c>; the values
    /// are validated and passed to an <see cref="Services.IResourceAwareAccessTokenFactory"/>.
    /// The host must register such a factory to honor the requested audience.
    /// </remarks>
    public OAuthEndpointsServicesBuilder WithResourceIndicators(
        Action<ResourceIndicatorOptions>? configure = null)
    {
        services.AddOptions<ResourceIndicatorOptions>();
        services.TryAddSingleton<IResourceIndicatorValidator, DefaultResourceIndicatorValidator>();
        services.TryAddScoped<ResourceIndicatorProcessor>();

        if (configure is not null)
        {
            services.Configure(configure);
        }

        return this;
    }
}
