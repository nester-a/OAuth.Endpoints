using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public class ClientPrincipal : ClaimsPrincipal
{
    public ClientPrincipal(ClientIdentity clientIdentity) : base(clientIdentity)
    {
        ClientIdentity = clientIdentity;
    }
    public ClientPrincipal(ClientIdentity clientIdentity, HashSet<string>? allowedGrantTypes, HashSet<Uri>? redirectUris) : base(clientIdentity)
    {
        ClientIdentity = clientIdentity;
        AllowedGrantTypes = allowedGrantTypes;
        RedirectUris = redirectUris;
    }
    public ClientIdentity ClientIdentity { get; }
    public HashSet<string>? AllowedGrantTypes { get; }
    public HashSet<Uri>? RedirectUris { get; }
}