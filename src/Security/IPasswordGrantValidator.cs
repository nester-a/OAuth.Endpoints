using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public interface IPasswordGrantValidator
{
    Task<ClaimsPrincipal?> ValidateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);
}
