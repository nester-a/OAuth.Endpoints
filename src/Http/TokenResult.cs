using Microsoft.AspNetCore.Authentication.BearerToken;

namespace OAuth.Endpoints.Http;

internal class TokenResult : OAuthResult
{
    private readonly AccessTokenResponse response;

    public TokenResult(AccessTokenResponse response)
    {
        this.response = response;
    }
}