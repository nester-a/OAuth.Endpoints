using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Services;

internal class DefaultGrantTypeBinder : IGrantTypeBinder<ClientCredentials>
{
    public ClientCredentials Bind(TokenRequest request, ClientIdentity client)
    {
        var gt = new ClientCredentials()
        {
            ClientIdentity = client,
        };
        if(!(string.IsNullOrEmpty(request.Username) && string.IsNullOrEmpty(request.Password) && string.IsNullOrEmpty(request.RefreshToken) && string.IsNullOrEmpty(request.Code)))
        {
            var error = OAuthErrors.InvalidRequest;
            gt.Error = error;
        }
        return gt;
    }
}