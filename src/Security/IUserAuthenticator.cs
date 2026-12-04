using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public interface IUserAuthenticator
{
    Task<ClaimsPrincipal?> ValidateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);
}
