using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Common;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Services;

internal class DefaultGrantTypeHandler : IGrantTypeHandler, IGrantTypeHandler<ClientCredentials>
{
    public Task<OAuthResult> HandleAsync(ClientCredentials grantType)
    {
        var clone = grantType.ClientIdentity.Clone() as ClientIdentity;

        var claims = clone!.FindAll(c =>  c.Type.Equals(ClientClaimTypes.ClientId)
                                    || c.Type.Equals(ClientClaimTypes.ClientName)
                                    || c.Type.Equals(ClientClaimTypes.BaseUri)
                                    || c.Type.Equals(ClientClaimTypes.AllowedGrantType)
                                    || c.Type.Equals(ClientClaimTypes.RedirectUri));
        
        foreach(var claim in claims)
        {
            clone.RemoveClaim(claim);
        }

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