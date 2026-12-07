using Microsoft.Extensions.Options;

namespace OAuth.Endpoints;

/// <summary>
/// Provides the configured RFC 9207 issuer identifier.
/// </summary>
internal sealed class IssuerProvider
{
    public IssuerProvider(IOptions<OAuthServerOptions> options)
    {
        var issuer = options?.Value.Issuer;
        if (string.IsNullOrEmpty(issuer))
        {
            return;
        }

        Issuer = issuer;
        IssuerUri = new Uri(issuer, UriKind.Absolute);
        Path = IssuerUri.AbsolutePath.Trim('/');
    }

    /// <summary>
    /// Gets the normalized issuer identifier, or <see langword="null"/> when it is not configured.
    /// </summary>
    public string? Issuer { get; }

    /// <summary>
    /// Gets the parsed issuer URI, or <see langword="null"/> when it is not configured.
    /// </summary>
    public Uri? IssuerUri { get; }

    /// <summary>
    /// Gets the issuer path without leading and trailing slashes. Empty for an origin issuer.
    /// </summary>
    public string Path { get; } = string.Empty;

    /// <summary>
    /// Builds an absolute endpoint URI below the issuer.
    /// </summary>
    public string Endpoint(string relativePath)
    {
        return string.Concat(Issuer, "/oauth/", relativePath);
    }
}
