using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

public sealed class InMemoryAuthorizationCodeService : IAuthorizationCodeService
{
    private const int CleanupThreshold = 1024;

    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, Entry> codes = new(StringComparer.Ordinal);
    private readonly TimeProvider timeProvider;

    public InMemoryAuthorizationCodeService()
        : this(TimeProvider.System)
    {
    }

    public InMemoryAuthorizationCodeService(TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public Task<string> IssueAsync(
        AuthorizationCodeContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        if (codes.Count > CleanupThreshold)
        {
            RemoveExpired(now);
        }

        var entry = new Entry(
            Clone(context.Subject),
            context.ClientId,
            context.RedirectUri,
            now + CodeLifetime);

        while (true)
        {
            var code = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            if (codes.TryAdd(code, entry))
            {
                return Task.FromResult(code);
            }
        }
    }

    public Task<ClaimsPrincipal?> RedeemAsync(
        string code,
        string clientId,
        string redirectUri,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(code) ||
            !codes.TryRemove(code, out var entry) ||
            entry.ExpiresAt <= timeProvider.GetUtcNow() ||
            !string.Equals(entry.ClientId, clientId, StringComparison.Ordinal) ||
            !string.Equals(entry.RedirectUri, redirectUri, StringComparison.Ordinal))
        {
            return Task.FromResult<ClaimsPrincipal?>(null);
        }

        return Task.FromResult<ClaimsPrincipal?>(new ClaimsPrincipal(Clone(entry.Subject)));
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (var pair in codes)
        {
            if (pair.Value.ExpiresAt <= now)
            {
                codes.TryRemove(pair.Key, out _);
            }
        }
    }

    private static ClaimsIdentity Clone(ClaimsIdentity identity)
    {
        return new ClaimsIdentity(
            identity.Claims,
            identity.AuthenticationType,
            identity.NameClaimType,
            identity.RoleClaimType);
    }

    private sealed record Entry(
        ClaimsIdentity Subject,
        string ClientId,
        string RedirectUri,
        DateTimeOffset ExpiresAt);
}
