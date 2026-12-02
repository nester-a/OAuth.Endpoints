using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Sample;

public sealed class InMemoryRefreshTokenStore : IRefreshTokenGrantValidator
{
    private readonly ConcurrentDictionary<string, Entry> tokens = new(StringComparer.Ordinal);

    public string Issue(ClaimsIdentity owner, string? clientId)
    {
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var identity = new ClaimsIdentity(
            owner.Claims,
            owner.AuthenticationType,
            owner.NameClaimType,
            owner.RoleClaimType);

        tokens[refreshToken] = new Entry(identity, clientId);
        return refreshToken;
    }

    public Task<ClaimsPrincipal?> ValidateAsync(
        string refreshToken,
        string clientId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!tokens.TryRemove(refreshToken, out var entry) ||
            !string.Equals(entry.ClientId, clientId, StringComparison.Ordinal))
        {
            return Task.FromResult<ClaimsPrincipal?>(null);
        }

        return Task.FromResult<ClaimsPrincipal?>(new ClaimsPrincipal(entry.Identity));
    }

    private sealed record Entry(ClaimsIdentity Identity, string? ClientId);
}
