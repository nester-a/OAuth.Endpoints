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

    /// <summary>
    /// Enables RFC 7636 Proof Key for Code Exchange (PKCE) for the authorization-code flow.
    /// </summary>
    /// <param name="configure">An optional callback that configures <see cref="PkceOptions"/>.</param>
    /// <returns>The same builder instance.</returns>
    /// <remarks>
    /// When this method is not called, the <c>code_challenge</c>, <c>code_challenge_method</c>, and
    /// <c>code_verifier</c> parameters are ignored and the endpoints behave as before. When it is
    /// called, authorization requests must include a <c>code_challenge</c> unless
    /// <see cref="PkceOptions.Required"/> is set to <see langword="false"/>, and only
    /// <c>S256</c> is accepted unless <see cref="PkceOptions.AllowPlain"/> is enabled.
    /// The registered <see cref="Security.IAuthorizationCodeService"/> must implement
    /// <see cref="Security.IPkceBoundAuthorizationCodeService"/>; the default in-memory service does.
    /// </remarks>
    public OAuthEndpointsServicesBuilder WithPkce(Action<PkceOptions>? configure = null)
    {
        services.AddOptions<PkceOptions>();
        services.TryAddSingleton<PkceProcessor>();

        if (configure is not null)
        {
            services.Configure(configure);
        }

        return this;
    }

    /// <summary>
    /// Configures the RFC 9207 issuer identifier and enables the <c>iss</c> authorization
    /// response parameter. The issuer is also required by
    /// <see cref="OAuthEndpointRouteBuilder.MapMetadata"/>.
    /// </summary>
    /// <param name="issuer">
    /// The issuer identifier, for example <c>https://auth.example.com</c>. It must be an absolute
    /// HTTPS URI without a query or a fragment; HTTP is accepted only for loopback addresses.
    /// A trailing slash is removed.
    /// </param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="issuer"/> is not a valid issuer identifier.</exception>
    public OAuthEndpointsServicesBuilder WithIssuer(string issuer)
    {
        var normalized = NormalizeIssuer(issuer);
        services.AddOptions<OAuthServerOptions>().Configure(options => options.Issuer = normalized);
        return this;
    }

    private static string NormalizeIssuer(string issuer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(issuer);

        if (!Uri.TryCreate(issuer, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException("The issuer must be an absolute URI.", nameof(issuer));
        }

        if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new ArgumentException(
                "The issuer must not contain a query or a fragment.",
                nameof(issuer));
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal) &&
            !(string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && uri.IsLoopback))
        {
            throw new ArgumentException(
                "The issuer must use HTTPS; HTTP is allowed only for loopback addresses.",
                nameof(issuer));
        }

        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }
}
