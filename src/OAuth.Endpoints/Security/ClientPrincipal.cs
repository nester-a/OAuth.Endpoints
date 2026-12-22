using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// An authenticated OAuth client principal.
/// </summary>
public class ClientPrincipal : ClaimsPrincipal
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClientPrincipal"/> class without configuring
    /// allowed grant types or redirect URIs.
    /// </summary>
    /// <param name="clientIdentity">The client identity.</param>
    public ClientPrincipal(ClientIdentity clientIdentity) : base(clientIdentity) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ClientPrincipal"/> class.
    /// </summary>
    /// <param name="clientIdentity">The client identity.</param>
    /// <param name="allowedGrantTypes">The grant types the client may use, or <see langword="null"/> for none.</param>
    /// <param name="redirectUris">The registered redirect URIs, or <see langword="null"/> for none.</param>
    public ClientPrincipal(ClientIdentity clientIdentity, HashSet<string>? allowedGrantTypes, HashSet<Uri>? redirectUris) : base(clientIdentity)
    {
        AllowedGrantTypes = allowedGrantTypes;
        RedirectUris = redirectUris;
    }

    /// <summary>
    /// Gets the grant types the client may use, or <see langword="null"/> when the client may not use any grant type.
    /// </summary>
    public HashSet<string>? AllowedGrantTypes { get; }

    /// <summary>
    /// Gets the registered redirect URIs, or <see langword="null"/> when the client has none.
    /// </summary>
    public HashSet<Uri>? RedirectUris { get; }

    /// <inheritdoc />
    public override ClientIdentity? Identity => base.Identity as ClientIdentity;
}
