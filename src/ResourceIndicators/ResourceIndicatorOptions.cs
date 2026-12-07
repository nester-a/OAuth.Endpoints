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
}
