using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Abstraction;

public interface IGrantTypeBinder<out T> where T: IGrantType
{
    T Bind(TokenRequest request, ClientIdentity client);
}