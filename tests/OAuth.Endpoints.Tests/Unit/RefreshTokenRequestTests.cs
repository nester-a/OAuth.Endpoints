using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class RefreshTokenRequestTests
{
    [Fact]
    public void Bind_ReadsRefreshToken()
    {
        var request = RefreshTokenRequest.Bind(Form(("refresh_token", "token-value")));

        Assert.NotNull(request);
        Assert.Equal("token-value", request.RefreshToken);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Bind_RejectsBlankRefreshToken(string refreshToken)
    {
        Assert.Null(RefreshTokenRequest.Bind(Form(("refresh_token", refreshToken))));
    }

    [Fact]
    public void Bind_RejectsMissingRefreshToken()
    {
        Assert.Null(RefreshTokenRequest.Bind(Form()));
    }

    [Fact]
    public void Registry_BindsRefreshTokenGrant()
    {
        var registry = new TokenRequestRegistry();
        registry.Register<RefreshTokenRequest>("refresh_token", RefreshTokenRequest.Bind);

        Assert.True(registry.TryCreate(
            "refresh_token",
            Form(("grant_type", "refresh_token"), ("refresh_token", "token-value")),
            out var request));

        var typed = Assert.IsType<RefreshTokenRequest>(request);
        Assert.Equal("token-value", typed.RefreshToken);
        Assert.Equal("refresh_token", typed.GrantType);
    }

    private static FormCollection Form(params (string Key, string Value)[] values) =>
        new(values.ToDictionary(value => value.Key, value => new StringValues(value.Value)));
}
