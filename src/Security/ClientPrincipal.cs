using System.Security.Claims;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Security;

public class ClientPrincipal : ClaimsPrincipal
{
    public ClientPrincipal(ClientIdentity clientIdentity) : base(clientIdentity)
    {
        ClientIdentity = clientIdentity;
        AllowedGrantTypes = clientIdentity.FindAll(ClientClaimTypes.AllowedGrantType).Select(c => c.Value)?.ToHashSet();
    }
    public ClientPrincipal(ClientIdentity clientIdentity, HashSet<string>? allowedGrantTypes) : base(clientIdentity)
    {
        ClientIdentity = clientIdentity;
        AllowedGrantTypes = allowedGrantTypes;
    }
    public ClientIdentity ClientIdentity { get; }
    public HashSet<string>? AllowedGrantTypes { get; }
}