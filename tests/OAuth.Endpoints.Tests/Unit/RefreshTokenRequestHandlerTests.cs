using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class RefreshTokenRequestHandlerTests
{
    private readonly RefreshTokenRequestHandler handler = new(
        new StubValidator(),
        new StubClientAccessor(Client()),
        new StubTokenFactory());

    [Fact]
    public async Task ValidRefreshToken_ReturnsToken()
    {
        var result = await handler.HandleAsync(new RefreshTokenRequest
        {
            RefreshToken = "valid",
        });

        Assert.Equal("token-alice", result.Data["access_token"]);
    }

    [Fact]
    public async Task InvalidRefreshToken_ReturnsInvalidGrant()
    {
        var result = await handler.HandleAsync(new RefreshTokenRequest
        {
            RefreshToken = "invalid",
        });

        Assert.Equal("invalid_grant", result.Data["error"]);
    }

    [Fact]
    public async Task MissingClient_ReturnsInvalidClient()
    {
        var handlerWithoutClient = new RefreshTokenRequestHandler(
            new StubValidator(),
            new StubClientAccessor(client: null),
            new StubTokenFactory());

        var result = await handlerWithoutClient.HandleAsync(new RefreshTokenRequest
        {
            RefreshToken = "valid",
        });

        Assert.Equal("invalid_client", result.Data["error"]);
    }

    [Fact]
    public async Task WrongRequestType_ReturnsInvalidRequest()
    {
        TokenRequest request = new ClientCredentialsRequest();

        var result = await handler.HandleAsync(request);

        Assert.Equal("invalid_request", result.Data["error"]);
    }

    private static ClientPrincipal Client() =>
        new(
            new ClientIdentity("client"),
            new HashSet<string>(StringComparer.Ordinal) { "refresh_token" },
            redirectUris: null);

    private sealed class StubClientAccessor(ClientPrincipal? client) : IClientAccessor
    {
        public ClientPrincipal? Client { get; } = client;
    }

    private sealed class StubValidator : IRefreshTokenGrantValidator
    {
        public Task<ClaimsPrincipal?> ValidateAsync(
            string refreshToken,
            string clientId,
            CancellationToken cancellationToken = default)
        {
            if (refreshToken != "valid" || clientId != "client")
            {
                return Task.FromResult<ClaimsPrincipal?>(null);
            }

            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "alice") },
                authenticationType: "refresh_token");

            return Task.FromResult<ClaimsPrincipal?>(new ClaimsPrincipal(identity));
        }
    }

    private sealed class StubTokenFactory : IAccessTokenFactory
    {
        public Task<AccessTokenResponse> CreateTokenAsync(
            ClaimsIdentity owner,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new AccessTokenResponse
            {
                AccessToken = $"token-{owner.Name}",
                ExpiresIn = 60,
                RefreshToken = string.Empty,
            });
        }
    }
}
