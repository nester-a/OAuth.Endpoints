using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class PasswordTokenRequestHandlerTests
{
    private readonly PasswordTokenRequestHandler handler =
        new(new StubValidator(), new StubTokenFactory());

    [Fact]
    public async Task ValidCredentials_ReturnsToken()
    {
        var result = await handler.HandleAsync(new PasswordRequest
        {
            Username = "alice",
            Password = "password",
        });

        Assert.Equal("token-alice", result.Data["access_token"]);
    }

    [Fact]
    public async Task InvalidCredentials_ReturnsInvalidGrant()
    {
        var result = await handler.HandleAsync(new PasswordRequest
        {
            Username = "alice",
            Password = "wrong",
        });

        Assert.Equal("invalid_grant", result.Data["error"]);
    }

    [Fact]
    public async Task WrongRequestType_ReturnsInvalidRequest()
    {
        TokenRequest request = new ClientCredentialsRequest();

        var result = await handler.HandleAsync(request);

        Assert.Equal("invalid_request", result.Data["error"]);
    }

    private sealed class StubValidator : IPasswordGrantValidator
    {
        public Task<ClaimsPrincipal?> ValidateAsync(
            string username,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (username != "alice" || password != "password")
            {
                return Task.FromResult<ClaimsPrincipal?>(null);
            }

            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, username) },
                authenticationType: "password");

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
