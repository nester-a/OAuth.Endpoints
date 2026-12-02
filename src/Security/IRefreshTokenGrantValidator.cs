using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public interface IRefreshTokenGrantValidator
{
    Task<ClaimsPrincipal?> ValidateAsync(
        string refreshToken,
        string clientId,
        CancellationToken cancellationToken = default);
}
