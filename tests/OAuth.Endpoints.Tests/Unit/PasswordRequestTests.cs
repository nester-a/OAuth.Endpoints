using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class PasswordRequestTests
{
    [Fact]
    public void Bind_ReadsUsernameAndPassword()
    {
        var request = PasswordRequest.Bind(Form(("username", "alice"), ("password", "secret")));

        Assert.NotNull(request);
        Assert.Equal("alice", request.Username);
        Assert.Equal("secret", request.Password);
    }

    [Theory]
    [InlineData("", "secret")]
    [InlineData("   ", "secret")]
    [InlineData("alice", "")]
    [InlineData("alice", null)]
    public void Bind_RejectsMissingCredentials(string? username, string? password)
    {
        var values = new Dictionary<string, StringValues>();
        if (username is not null)
        {
            values["username"] = username;
        }

        if (password is not null)
        {
            values["password"] = password;
        }

        Assert.Null(PasswordRequest.Bind(new FormCollection(values)));
    }

    [Fact]
    public void Registry_BindsPasswordGrant()
    {
        var registry = new TokenRequestRegistry();
        registry.Register<PasswordRequest>("password", PasswordRequest.Bind);

        Assert.True(registry.TryCreate(
            "password",
            Form(("grant_type", "password"), ("username", "alice"), ("password", "secret")),
            out var request));

        var typed = Assert.IsType<PasswordRequest>(request);
        Assert.Equal("alice", typed.Username);
        Assert.Equal("secret", typed.Password);
        Assert.Equal("password", typed.GrantType);
    }

    private static FormCollection Form(params (string Key, string Value)[] values) =>
        new(values.ToDictionary(value => value.Key, value => new StringValues(value.Value)));
}
