using System.Security.Claims;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Security;

public class ClientIdentity : ClaimsIdentity
{
    public ClientIdentity(ClientIdentity identity) 
        : this(identity.ClientId, identity.ClientName, identity.BaseUri, identity.RedirectUris) {}

    public ClientIdentity(string clientId, string? clientName = null, Uri? baseUri = null, HashSet<Uri>? redirectUris = null)
    {
        ClientId = clientId;
        AddClaim(new Claim(ClientClaimTypes.ClientId, clientId));

        ClientName = clientName;
        if(!string.IsNullOrEmpty(clientName))
            AddClaim(new Claim(ClientClaimTypes.ClientName, clientName));

        BaseUri = baseUri;
        if(baseUri is not null)
            AddClaim(new Claim(ClientClaimTypes.BaseUri, baseUri.AbsoluteUri));

        RedirectUris = redirectUris;
        if(redirectUris is not null && redirectUris.Count != 0)
        {
            foreach(var uri in redirectUris)
                AddClaim(new Claim(ClientClaimTypes.RedirectUri, uri.AbsoluteUri));
        }
    }
 
    public string ClientId { get; init; }
    public string? ClientName { get; }
    public Uri? BaseUri { get; }
    public HashSet<Uri>? RedirectUris { get; }

    public override ClaimsIdentity Clone()
    {
        return new ClientIdentity(this);
    }
}