using System.Security.Claims;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class InMemoryAuthorizationCodeServiceTests
{
    private const string ClientId = "client";
    private const string RedirectUri = "https://client.example/callback";

    [Fact]
    public async Task IssueThenRedeem_ReturnsSubject()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context());

        var principal = await service.RedeemAsync(code, ClientId, RedirectUri);

        Assert.Equal("alice", principal?.Identity?.Name);
    }

    [Fact]
    public async Task Redeem_IsSingleUse()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context());

        Assert.NotNull(await service.RedeemAsync(code, ClientId, RedirectUri));
        Assert.Null(await service.RedeemAsync(code, ClientId, RedirectUri));
    }

    [Fact]
    public async Task Redeem_WrongClientOrRedirect_ReturnsNull()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context());
        Assert.Null(await service.RedeemAsync(code, "other", RedirectUri));

        var redirectCode = await service.IssueAsync(Context());
        Assert.Null(await service.RedeemAsync(redirectCode, ClientId, "https://client.example/other"));
    }

    [Fact]
    public async Task Redeem_DoesNotReturnMutableSourceIdentity()
    {
        var service = new InMemoryAuthorizationCodeService();
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "alice") }, "login");
        var code = await service.IssueAsync(new AuthorizationCodeContext(identity, ClientId, RedirectUri));

        identity.AddClaim(new Claim("added", "later"));

        var principal = await service.RedeemAsync(code, ClientId, RedirectUri);

        Assert.DoesNotContain(principal!.Claims, claim => claim.Type == "added");
    }

    [Fact]
    public async Task Redeem_ExpiredCode_ReturnsNull()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var service = new InMemoryAuthorizationCodeService(time);
        var code = await service.IssueAsync(Context());

        time.Advance(TimeSpan.FromMinutes(2));

        Assert.Null(await service.RedeemAsync(code, ClientId, RedirectUri));
    }

    private static AuthorizationCodeContext Context()
    {
        return new AuthorizationCodeContext(
            new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "alice") }, "login"),
            ClientId,
            RedirectUri);
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset now;

        public FakeTimeProvider(DateTimeOffset now)
        {
            this.now = now;
        }

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan delta) => now += delta;
    }
}
