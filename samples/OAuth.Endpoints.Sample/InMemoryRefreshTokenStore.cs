using System.Security.Claims;
using System.Security.Cryptography;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Sample;

public sealed class InMemoryRefreshTokenStore : IRefreshTokenGrantValidator
{
    private readonly InMemoryTokenRegistry registry;

    public InMemoryRefreshTokenStore(InMemoryTokenRegistry registry)
    {
        this.registry = registry;
    }

    public string Issue(ClaimsIdentity owner, string? clientId)
    {
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        registry.StoreRefreshToken(refreshToken, owner, clientId ?? string.Empty);
        return refreshToken;
    }

    public Task<ClaimsPrincipal?> ValidateAsync(
        string refreshToken,
        string clientId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(registry.ConsumeRefreshToken(refreshToken, clientId));
    }
}
