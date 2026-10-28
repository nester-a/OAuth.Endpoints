using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Services;

public class DefaultGrantTypeHandler : ITokenRequestHandler, ITokenRequestHandler<ClientCredentialsRequest>
{
    public Task<OAuthResult> HandleAsync(ClientCredentialsRequest request)
    {
        OAuthResult res = new TokenResult(new AccessTokenResponse()
        {
            AccessToken = "",
            ExpiresIn = 1,
            RefreshToken = ""
        });

        return Task.FromResult(res);
    }

    public Task<OAuthResult> HandleAsync(TokenRequest request) => HandleAsync((ClientCredentialsRequest)request);
}