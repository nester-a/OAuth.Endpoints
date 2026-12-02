using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class TokenRequestRegistryTests
{
    [Fact]
    public void KnownGrantType_CreatesTypedRequest()
    {
        var registry = new TokenRequestRegistry();
        registry.Register<ClientCredentialsRequest>("client_credentials", ClientCredentialsRequest.Bind);

        Assert.True(registry.TryCreate("client_credentials", Form(("grant_type", "client_credentials")), out var request));

        var typed = Assert.IsType<ClientCredentialsRequest>(request);
        Assert.Equal("client_credentials", typed.GrantType);
    }

    [Fact]
    public void UnknownGrantType_ReturnsFalse()
    {
        var registry = new TokenRequestRegistry();

        Assert.False(registry.TryCreate("password", Form(("grant_type", "password")), out var request));
        Assert.Null(request);
    }

    [Fact]
    public void Binder_CanRejectRequest()
    {
        var registry = new TokenRequestRegistry();
        registry.Register<TestRequest>("test", _ => null);

        Assert.False(registry.TryCreate("test", Form(("grant_type", "test")), out var request));
        Assert.Null(request);
    }

    [Fact]
    public void Binder_ReceivesFormAndRegistryStampsGrantType()
    {
        var registry = new TokenRequestRegistry();
        registry.Register<TestRequest>("test", form =>
            new TestRequest { Scope = form["scope"].ToString(), GrantType = "wrong" });

        Assert.True(registry.TryCreate("test", Form(("grant_type", "test"), ("scope", "read write")), out var request));

        var typed = Assert.IsType<TestRequest>(request);
        Assert.Equal("read write", typed.Scope);
        Assert.Equal("test", typed.GrantType);
    }

    [Fact]
    public void Register_RejectsBlankGrantType()
    {
        var registry = new TokenRequestRegistry();

        Assert.Throws<ArgumentException>(() =>
            registry.Register<ClientCredentialsRequest>(" ", ClientCredentialsRequest.Bind));
    }

    private static FormCollection Form(params (string Key, string Value)[] values) =>
        new(values.ToDictionary(value => value.Key, value => new StringValues(value.Value)));

    private sealed class TestRequest : TokenRequest
    {
        public string? Scope { get; set; }
    }
}
