using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Services;

internal class DefaultGrantTypeHandler : IGrantTypeHandler, IGrantTypeHandler<ClientCredentials>
{
    public Task<OAuthResult> HandleAsync(ClientCredentials granType)
    {
        OAuthResult res = new TokenResult(new AccessTokenResponse()
        {
            AccessToken = "",
            ExpiresIn = 1,
            RefreshToken = ""
        });

        return Task.FromResult(res);
    }

    public Task<OAuthResult> HandleAsync(IGrantType grantType) => HandleAsync((ClientCredentials)grantType);
}