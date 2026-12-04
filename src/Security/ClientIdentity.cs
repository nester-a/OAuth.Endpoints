using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public class ClientIdentity : ClaimsIdentity
{
    public ClientIdentity(ClientIdentity identity)
        : base(identity)
    {
        ClientId = identity.ClientId;
    }

    public ClientIdentity(string clientId, string? authenticationType = null)
        : base(authenticationType)
    {
        ClientId = clientId;
    }

    public string ClientId { get; init; }

    public override ClaimsIdentity Clone()
    {
        return new ClientIdentity(this);
    }
}
