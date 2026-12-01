using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace OAuth.Endpoints.Services;

public interface IAccessTokenFactory
{
    Task<AccessTokenResponse> CreateTokenAsync(ClaimsIdentity owner, CancellationToken cancellationToken = default);
}