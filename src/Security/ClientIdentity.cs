using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public class ClientIdentity : ClaimsIdentity
{
    public ClientIdentity(ClientIdentity identity) 
        : this(identity.ClientId, identity.ClientName, identity.BaseUri) {}

    public ClientIdentity(string clientId, string? clientName = null, Uri? baseUri = null)
    {
        ClientId = clientId;
        ClientName = clientName;
        BaseUri = baseUri;
    }
 
    public string ClientId { get; init; }
    public string? ClientName { get; }
    public Uri? BaseUri { get; }

    public override ClaimsIdentity Clone()
    {
        return new ClientIdentity(this);
    }
}