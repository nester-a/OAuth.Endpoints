namespace OAuth.Endpoints;

/// <summary>
/// Options for RFC 7636 Proof Key for Code Exchange (PKCE).
/// </summary>
/// <remarks>
/// PKCE is enabled with <see cref="OAuthEndpointsServicesBuilder.WithPkce"/>. When enabled,
/// authorization requests must include a <c>code_challenge</c> unless
/// <see cref="Required"/> is set to <see langword="false"/>.
/// </remarks>
public sealed class PkceOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether authorization requests must include a
    /// <c>code_challenge</c>. The default is <see langword="true"/>.
    /// </summary>
    public bool Required { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the <c>plain</c> code challenge method is
    /// accepted. The default is <see langword="false"/>; only <c>S256</c> is allowed.
    /// </summary>
    public bool AllowPlain { get; set; }
}
