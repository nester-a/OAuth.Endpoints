using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.IdentityModel.Tokens;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Sample;

public sealed class JwtAccessTokenFactory : IAccessTokenFactory
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    private static readonly SigningCredentials SigningCredentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes("sample-only-signing-key-change-me-32-chars")),
        SecurityAlgorithms.HmacSha256);

    public Task<AccessTokenResponse> CreateTokenAsync(ClaimsIdentity owner, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientId = owner is ClientIdentity client ? client.ClientId : owner.Name ?? string.Empty;
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: "oauth-endpoints-sample",
            audience: "oauth-endpoints-sample",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, clientId) },
            notBefore: now,
            expires: now.Add(Lifetime),
            signingCredentials: SigningCredentials);

        return Task.FromResult(new AccessTokenResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresIn = (long)Lifetime.TotalSeconds,
            RefreshToken = string.Empty,
        });
    }
}
