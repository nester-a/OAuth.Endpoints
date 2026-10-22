using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Types;

public class ClientCredentials : IGrantType
{
    public ClientCredentials(ClientIdentity clientIdentity, OAuthError? error = null)
    {
        ClientIdentity = clientIdentity;
        Error = error;
    }

    public ClientCredentials()
    {
        
    }
    
    public required ClientIdentity ClientIdentity { get; set; }
    public OAuthError? Error { get; internal set; }
}