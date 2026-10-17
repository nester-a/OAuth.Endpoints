using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Abstraction;

public interface IGrantTypeHandler
{
    Task<OAuthResult> HandleAsync(IGrantType grantType);
}

public interface IGrantTypeHandler<in T> : IGrantTypeHandler where T : IGrantType
{
    Task<OAuthResult> HandleAsync(T grantType);
}