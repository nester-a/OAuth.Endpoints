using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Services;

public interface ITokenRequestHandler
{
    Task<OAuthResult> HandleAsync(TokenRequest request, CancellationToken cancellationToken = default);
}

public interface ITokenRequestHandler<in T> : ITokenRequestHandler where T : TokenRequest
{
    Task<OAuthResult> HandleAsync(T request, CancellationToken cancellationToken = default);
}