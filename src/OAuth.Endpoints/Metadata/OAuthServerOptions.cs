namespace OAuth.Endpoints;

/// <summary>
/// Options that describe the OAuth authorization server itself.
/// </summary>
/// <remarks>
/// Configure the issuer with <see cref="OAuthEndpointsServicesBuilder.WithIssuer"/>. The same
/// value is used as the RFC 9207 <c>iss</c> authorization response parameter and as the
/// <c>issuer</c> field of the RFC 8414 authorization server metadata.
/// </remarks>
public sealed class OAuthServerOptions
{
    /// <summary>
    /// Gets or sets the issuer identifier, for example <c>https://auth.example.com</c>.
    /// </summary>
    public string? Issuer { get; set; }
}
