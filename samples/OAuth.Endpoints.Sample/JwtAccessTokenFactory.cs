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

    private readonly InMemoryRefreshTokenStore refreshTokens;
    private readonly IClientAccessor clientAccessor;

    public JwtAccessTokenFactory(
        InMemoryRefreshTokenStore refreshTokens,
        IClientAccessor clientAccessor)
    {
        this.refreshTokens = refreshTokens;
        this.clientAccessor = clientAccessor;
    }

    public Task<AccessTokenResponse> CreateTokenAsync(ClaimsIdentity owner, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var subject = owner is ClientIdentity client ? client.ClientId : owner.Name ?? string.Empty;
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: "oauth-endpoints-sample",
            audience: "oauth-endpoints-sample",
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, subject) },
            notBefore: now,
            expires: now.Add(Lifetime),
            signingCredentials: SigningCredentials);

        var refreshToken = owner is ClientIdentity
            ? string.Empty
            : refreshTokens.Issue(owner, clientAccessor.Client?.Identity?.ClientId);

        return Task.FromResult(new AccessTokenResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresIn = (long)Lifetime.TotalSeconds,
            RefreshToken = refreshToken,
        });
    }
}
