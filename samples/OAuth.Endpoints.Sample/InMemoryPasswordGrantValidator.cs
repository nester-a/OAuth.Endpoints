using System.Security.Claims;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Sample;

public sealed class InMemoryPasswordGrantValidator : IPasswordGrantValidator, IUserAuthenticator
{
    public Task<ClaimsPrincipal?> ValidateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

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
