using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class AuthorizationCodeTokenRequestHandlerTests
{
    [Fact]
    public async Task ValidCode_ReturnsToken()
    {
        var handler = CreateHandler(client: true);

        var result = await handler.HandleAsync(new AuthorizationCodeRequest
        {
            Code = "valid",
            RedirectUri = "https://client.example/callback",
        });

        Assert.Equal("token-alice", result.Data["access_token"]);
    }

    [Fact]
    public async Task InvalidCode_ReturnsInvalidGrant()
    {
        var handler = CreateHandler(client: true);

        var result = await handler.HandleAsync(new AuthorizationCodeRequest
        {
            Code = "invalid",
            RedirectUri = "https://client.example/callback",
        });

        Assert.Equal("invalid_grant", result.Data["error"]);
    }

    [Fact]
    public async Task MissingClient_ReturnsInvalidClient()
    {
        var handler = CreateHandler(client: false);

        var result = await handler.HandleAsync(new AuthorizationCodeRequest
        {
            Code = "valid",
            RedirectUri = "https://client.example/callback",
        });

        Assert.Equal("invalid_client", result.Data["error"]);
    }

    [Fact]
    public async Task WrongRequestType_ReturnsInvalidRequest()
    {
        var handler = CreateHandler(client: true);
        TokenRequest request = new ClientCredentialsRequest();

        var result = await handler.HandleAsync(request);

        Assert.Equal("invalid_request", result.Data["error"]);
    }

    private static AuthorizationCodeTokenRequestHandler CreateHandler(bool client)
    {
        return new AuthorizationCodeTokenRequestHandler(
            new StubAuthorizationCodes(),
            new StubClientAccessor(client ? Client() : null),
            new StubTokenFactory());
    }

    private static ClientPrincipal Client()
    {
        return new ClientPrincipal(new ClientIdentity("client"));
    }

    private sealed class StubAuthorizationCodes : IAuthorizationCodeService
    {
        public Task<string> IssueAsync(
            AuthorizationCodeContext context,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult("code");
        }

        public Task<ClaimsPrincipal?> RedeemAsync(
            string code,
            string clientId,
            string redirectUri,
            CancellationToken cancellationToken = default)
        {
            if (code != "valid" ||
                clientId != "client" ||
                redirectUri != "https://client.example/callback")
            {
                return Task.FromResult<ClaimsPrincipal?>(null);
            }

            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "alice") },
                "login");

            return Task.FromResult<ClaimsPrincipal?>(new ClaimsPrincipal(identity));
        }
    }

    private sealed class StubClientAccessor(ClientPrincipal? client) : IClientAccessor
    {
        public ClientPrincipal? Client { get; } = client;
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
                ExpiresIn = 3600,
                RefreshToken = string.Empty,
            });
        }
    }
}
