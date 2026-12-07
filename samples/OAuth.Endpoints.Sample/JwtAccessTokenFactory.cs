using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.IdentityModel.Tokens;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Sample;

public sealed class JwtAccessTokenFactory : IAccessTokenFactory, IResourceAwareAccessTokenFactory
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
        return CreateTokenAsync(owner, [], cancellationToken);
    }

    public Task<AccessTokenResponse> CreateTokenAsync(
        ClaimsIdentity owner,
        IReadOnlyList<string> resources,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var subject = owner is ClientIdentity client ? client.ClientId : owner.Name ?? string.Empty;
        var clientId = clientAccessor.Client?.Identity?.ClientId ?? string.Empty;
        var issuedAt = DateTimeOffset.UtcNow;
        var expiresAt = issuedAt.Add(Lifetime);
        var jti = Guid.NewGuid().ToString("N");
        var audiences = resources.Count > 0
            ? resources.ToArray()
            : new[] { Audience };

        var claims = new List<Claim>(audiences.Length + 2)
        {
            new(JwtRegisteredClaimNames.Sub, subject),
            new(JwtRegisteredClaimNames.Jti, jti),
        };

        foreach (var audience in audiences)
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Aud, audience));
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: null,
            claims: claims,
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
            audiences,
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
