using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class TokenRequestGrantRegistrationTests
{
    [Fact]
    public void AddTokenRequestGrant_RegistersBinderForNewGrant()
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsSupport();
        services.AddTokenRequestGrant<TestRequest, StubHandler>("custom", TestRequest.Bind);

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<TokenRequestRegistry>();
        var form = new FormCollection(new Dictionary<string, StringValues>
        {
            ["grant_type"] = "custom",
            ["value"] = "x",
        });

        Assert.True(registry.TryCreate("custom", form, out var request));

        var typed = Assert.IsType<TestRequest>(request);
        Assert.Equal("x", typed.Value);
        Assert.Equal("custom", typed.GrantType);
    }

    private sealed class TestRequest : TokenRequest
    {
        public string? Value { get; set; }

        public static TestRequest? Bind(IFormCollection form) =>
            new() { Value = form["value"].ToString() };
    }

    public sealed class StubHandler : ITokenRequestHandler
    {
        public Task<OAuthResult> HandleAsync(
            TokenRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
