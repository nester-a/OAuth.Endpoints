using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Abstraction;

public interface ITokenRequestHandler
{
    Task<OAuthResult> HandleAsync(TokenRequest request);
}

public interface ITokenRequestHandler<in T> : ITokenRequestHandler where T : TokenRequest
{
    Task<OAuthResult> HandleAsync(T grantType);
}