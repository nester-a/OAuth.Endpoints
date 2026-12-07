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

    [Fact]
    public async Task RedeemWithPkce_ValidVerifier_ReturnsSubject()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context(PkceTestData.Challenge, PkceTestData.Method));

        var redemption = await service.RedeemWithPkceAsync(
            code,
            ClientId,
            RedirectUri,
            PkceTestData.Verifier);

        Assert.Equal("alice", redemption?.Principal.Identity?.Name);
    }

    [Fact]
    public async Task RedeemWithPkce_WrongVerifier_ReturnsNullAndConsumesCode()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context(PkceTestData.Challenge, PkceTestData.Method));

        var wrong = await service.RedeemWithPkceAsync(
            code,
            ClientId,
            RedirectUri,
            "wrong-verifier-wrong-verifier-wrong-verifier");
        var retry = await service.RedeemWithPkceAsync(
            code,
            ClientId,
            RedirectUri,
            PkceTestData.Verifier);

        Assert.Null(wrong);
        Assert.Null(retry);
    }

    [Fact]
    public async Task RedeemWithPkce_MissingVerifier_ReturnsNull()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context(PkceTestData.Challenge, PkceTestData.Method));

        Assert.Null(await service.RedeemWithPkceAsync(code, ClientId, RedirectUri, null));
    }

    [Fact]
    public async Task RedeemWithResources_PkceCodeWithoutVerifier_ReturnsNull()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context(PkceTestData.Challenge, PkceTestData.Method));

        Assert.Null(await service.RedeemWithResourcesAsync(code, ClientId, RedirectUri));
    }

    [Fact]
    public async Task RedeemWithPkce_CodeWithoutChallenge_IgnoresVerifier()
    {
        var service = new InMemoryAuthorizationCodeService();
        var code = await service.IssueAsync(Context());

        var redemption = await service.RedeemWithPkceAsync(
            code,
            ClientId,
            RedirectUri,
            PkceTestData.Verifier);

        Assert.NotNull(redemption);
    }

    private static AuthorizationCodeContext Context(
        string? codeChallenge = null,
        string? codeChallengeMethod = null)
    {
        return new AuthorizationCodeContext(
            new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "alice") }, "login"),
            ClientId,
            RedirectUri)
        {
            CodeChallenge = codeChallenge,
            CodeChallengeMethod = codeChallengeMethod,
        };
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
