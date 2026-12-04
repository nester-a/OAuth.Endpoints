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
    internal const string Issuer = "oauth-endpoints-sample";
    internal const string Audience = "oauth-endpoints-sample";

    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    private static readonly SigningCredentials SigningCredentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes("sample-only-signing-key-change-me-32-chars")),
        SecurityAlgorithms.HmacSha256);

    private readonly InMemoryRefreshTokenStore refreshTokens;
    private readonly InMemoryTokenRegistry tokenRegistry;
    private readonly IClientAccessor clientAccessor;

    public JwtAccessTokenFactory(
        InMemoryRefreshTokenStore refreshTokens,
        InMemoryTokenRegistry tokenRegistry,
        IClientAccessor clientAccessor)
    {
        this.refreshTokens = refreshTokens;
        this.tokenRegistry = tokenRegistry;
        this.clientAccessor = clientAccessor;
    }

    public Task<AccessTokenResponse> CreateTokenAsync(ClaimsIdentity owner, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var subject = owner is ClientIdentity client ? client.ClientId : owner.Name ?? string.Empty;
        var clientId = clientAccessor.Client?.Identity?.ClientId ?? string.Empty;
        var issuedAt = DateTimeOffset.UtcNow;
        var expiresAt = issuedAt.Add(Lifetime);
        var jti = Guid.NewGuid().ToString("N");

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, subject),
                new Claim(JwtRegisteredClaimNames.Jti, jti),
            },
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: SigningCredentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        tokenRegistry.StoreAccessToken(
            accessToken,
            clientId,
            subject,
            username: owner is ClientIdentity ? null : owner.Name,
            issuedAt,
            expiresAt,
            Issuer,
            new[] { Audience },
            jti);

        var refreshToken = owner is ClientIdentity
            ? string.Empty
            : refreshTokens.Issue(owner, clientId);

        return Task.FromResult(new AccessTokenResponse
        {
            AccessToken = accessToken,
            ExpiresIn = (long)Lifetime.TotalSeconds,
            RefreshToken = refreshToken,
        });
    }
}
