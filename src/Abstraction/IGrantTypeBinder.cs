using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Abstraction;

public interface IGrantTypeBinder<out T> where T: IGrantType
{
    T Bind(TokenRequest request);
}