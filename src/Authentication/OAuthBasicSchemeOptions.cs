using Microsoft.AspNetCore.Authentication;

namespace OAuth.Endpoints.Authentication;

/// <summary>
/// Options for the <see cref="OAuthBasicAuthenticationHandler"/>.
/// </summary>
public class OAuthBasicSchemeOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// Gets or sets how long an authenticated client principal is cached in memory.
    /// </summary>
    /// <remarks>
    /// The default value is <see langword="null"/>, which disables principal caching.
    /// When set, the value must be greater than <see cref="TimeSpan.Zero"/>.
    /// </remarks>
    public TimeSpan? PrincipalAbsoluteExpirationRelativeToNow { get; set; }
}
