using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Types;

internal class ClientCredentials : IGrantType
{
    public ClientCredentials(ClientIdentity clientIdentity, OAuthError? error = null)
    {
        ClientIdentity = clientIdentity;
        Error = error;
    }

    internal ClientCredentials()
    {
        
    }
    
    public required ClientIdentity ClientIdentity { get; internal set; }
    public OAuthError? Error { get; internal set; }
}