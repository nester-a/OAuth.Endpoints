using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public interface IAuthorizationCodeService
{
    Task<string> IssueAsync(
        AuthorizationCodeContext context,
        CancellationToken cancellationToken = default);

    Task<ClaimsPrincipal?> RedeemAsync(
        string code,
        string clientId,
        string redirectUri,
        CancellationToken cancellationToken = default);
}
