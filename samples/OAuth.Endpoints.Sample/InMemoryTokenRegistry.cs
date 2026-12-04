using System.Collections.Concurrent;
using System.Security.Claims;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Sample;

/// <summary>
/// In-memory token registry used by the sample host to demonstrate introspection and revocation.
/// Real deployments should keep tokens in a durable, shared store.
/// </summary>
public sealed class InMemoryTokenRegistry : ITokenIntrospectionService, ITokenRevocationService
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    private readonly ConcurrentDictionary<string, Entry> tokens = new(StringComparer.Ordinal);
    private readonly TimeProvider timeProvider;

    public InMemoryTokenRegistry(TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider;
    }

    public void StoreAccessToken(
        string token,
        string clientId,
        string subject,
        string? username,
        DateTimeOffset issuedAt,
        DateTimeOffset expiresAt,
        string issuer,
        IReadOnlyList<string> audience,
        string jti)
    {
        tokens[token] = new Entry(
            ClientId: clientId,
            Subject: subject,
            Username: username,
            TokenType: "Bearer",
            IssuedAt: issuedAt,
            ExpiresAt: expiresAt,
            Scope: null,
            Issuer: issuer,
            Audience: audience,
            Jti: jti,
            Identity: null);
    }

    public void StoreRefreshToken(string token, ClaimsIdentity identity, string clientId)
    {
        var now = timeProvider.GetUtcNow();
        tokens[token] = new Entry(
            ClientId: clientId,
            Subject: identity.Name,
            Username: identity.Name,
            TokenType: "refresh_token",
            IssuedAt: now,
            ExpiresAt: now.Add(RefreshTokenLifetime),
            Scope: null,
            Issuer: null,
            Audience: null,
            Jti: null,
            Identity: new ClaimsIdentity(identity));
    }

    public ClaimsPrincipal? ConsumeRefreshToken(string token, string clientId)
    {
        if (!tokens.TryGetValue(token, out var entry) ||
            !string.Equals(entry.ClientId, clientId, StringComparison.Ordinal))
        {
            return null;
        }

        if (entry.ExpiresAt <= timeProvider.GetUtcNow())
        {
            tokens.TryRemove(token, out _);
            return null;
        }

        if (entry.Identity is null || !tokens.TryRemove(token, out _))
        {
            return null;
        }

        return new ClaimsPrincipal(new ClaimsIdentity(entry.Identity));
    }

    public Task<TokenIntrospectionResult?> IntrospectAsync(
        string token,
        string? tokenTypeHint,
        string clientId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!tokens.TryGetValue(token, out var entry) ||
            !string.Equals(entry.ClientId, clientId, StringComparison.Ordinal))
        {
            return Task.FromResult<TokenIntrospectionResult?>(null);
        }

        if (entry.ExpiresAt <= timeProvider.GetUtcNow())
        {
            tokens.TryRemove(token, out _);
            return Task.FromResult<TokenIntrospectionResult?>(null);
        }

        return Task.FromResult<TokenIntrospectionResult?>(new TokenIntrospectionResult
        {
            Scope = entry.Scope,
            ClientId = entry.ClientId,
            Username = entry.Username,
            TokenType = entry.TokenType,
            Exp = entry.ExpiresAt.ToUnixTimeSeconds(),
            Iat = entry.IssuedAt.ToUnixTimeSeconds(),
            Sub = entry.Subject,
            Issuer = entry.Issuer,
            Audience = entry.Audience,
            Jti = entry.Jti,
        });
    }

    public Task<bool> RevokeAsync(
        string token,
        string? tokenTypeHint,
        string clientId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (tokens.TryGetValue(token, out var entry) &&
            string.Equals(entry.ClientId, clientId, StringComparison.Ordinal))
        {
            tokens.TryRemove(token, out _);
        }

        // Unknown tokens and tokens of other clients are reported as successfully revoked (RFC 7009).
        return Task.FromResult(true);
    }

    private sealed record Entry(
        string ClientId,
        string? Subject,
        string? Username,
        string TokenType,
        DateTimeOffset IssuedAt,
        DateTimeOffset ExpiresAt,
        string? Scope,
        string? Issuer,
        IReadOnlyList<string>? Audience,
        string? Jti,
        ClaimsIdentity? Identity);
}
