using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Services;

internal class DefaultGrantTypeBinder : IGrantTypeBinder<ClientCredentials>
{
    public ClientCredentials Bind(TokenRequest request)
    {
        return new ClientCredentials(request.ClientId);
    }
}