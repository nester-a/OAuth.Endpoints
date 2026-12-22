namespace OAuth.Endpoints;

/// <summary>
/// Options for RFC 8707 resource indicators.
/// </summary>
public sealed class ResourceIndicatorOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether a request may contain more than one <c>resource</c>
    /// parameter. The default is <see langword="true"/>.
    /// </summary>
    public bool AllowMultiple { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether requests must specify at least one <c>resource</c>
    /// parameter. The default is <see langword="false"/>.
    /// </summary>
    public bool RequireResource { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <c>resource</c> is rejected for the
    /// <c>refresh_token</c> grant because refresh tokens are stored by the host and the granted
    /// resources cannot be verified by the library. The default is <see langword="true"/>.
    /// </summary>
    public bool RejectUnverifiedRefreshResources { get; set; } = true;

    /// <summary>
    /// Gets the grant types for which a request must specify at least one non-empty
    /// <c>resource</c> parameter. Grant types are compared ordinally. A grant listed here
    /// requires a resource even when <see cref="RequireResource"/> is <see langword="false"/>.
    /// The default is an empty set, so <see cref="RequireResource"/> applies to all grants.
    /// </summary>
    public ISet<string> RequireResourceGrantTypes { get; } =
        new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Gets the grant types for which the <c>resource</c> parameter is not supported. A
    /// non-empty <c>resource</c> for a listed grant type is rejected with <c>invalid_request</c>
    /// before any validator runs; empty values are ignored. Grant types are compared ordinally.
    /// The default is an empty set. A grant listed here takes precedence over
    /// <see cref="RequireResource"/> and <see cref="RequireResourceGrantTypes"/>, and also over
    /// <see cref="RejectUnverifiedRefreshResources"/>.
    /// </summary>
    public ISet<string> RejectResourceGrantTypes { get; } =
        new HashSet<string>(StringComparer.Ordinal);
}
