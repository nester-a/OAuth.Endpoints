using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public class ClientIdentity : ClaimsIdentity
{
    public ClientIdentity(ClientIdentity identity) 
        : this(identity.ClientId) {}

    public ClientIdentity(string clientId)
    {
        ClientId = clientId;
    }
 
    public string ClientId { get; init; }

    public override ClaimsIdentity Clone()
    {
        return new ClientIdentity(this);
    }
}