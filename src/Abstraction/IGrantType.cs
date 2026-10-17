using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Abstraction;

public interface IGrantType
{
    OAuthError? Error { get; }
}