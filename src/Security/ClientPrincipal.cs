using System.Security.Claims;
using System.Security.Principal;

namespace OAuth.Endpoints.Security;

public class ClientPrincipal : ClaimsPrincipal
{
    public ClientPrincipal(ClientIdentity clientIdentity) : base(clientIdentity) { }
    public ClientPrincipal(ClientIdentity clientIdentity, HashSet<string>? allowedGrantTypes, HashSet<Uri>? redirectUris) : base(clientIdentity)
    {
        AllowedGrantTypes = allowedGrantTypes;
        RedirectUris = redirectUris;
    }
    public HashSet<string>? AllowedGrantTypes { get; }
    public HashSet<Uri>? RedirectUris { get; }

    public override ClientIdentity? Identity => base.Identity as ClientIdentity;
}