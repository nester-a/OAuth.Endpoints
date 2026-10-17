using OAuth.Endpoints.Abstraction;

namespace OAuth.Endpoints.Types;

internal class ClientCredentials : IGrantType
{

    internal ClientCredentials(string clientId, OAuthError? error = null)
    {
        ClientId = clientId;
        Error = error;
    }

    public string ClientId { get; }
    public OAuthError? Error { get; }
}