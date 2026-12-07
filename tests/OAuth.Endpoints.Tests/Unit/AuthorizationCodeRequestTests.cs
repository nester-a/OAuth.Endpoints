using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class AuthorizationCodeRequestTests
{
    [Fact]
    public void Bind_ReadsCodeAndRedirectUri()
    {
        var request = AuthorizationCodeRequest.Bind(Form(
            ("code", "abc"),
            ("redirect_uri", "https://client.example/callback")));

        Assert.NotNull(request);
        Assert.Equal("abc", request.Code);
        Assert.Equal("https://client.example/callback", request.RedirectUri);
    }

    [Fact]
    public void Bind_MissingCode_ReturnsNull()
    {
        Assert.Null(AuthorizationCodeRequest.Bind(Form(
            ("redirect_uri", "https://client.example/callback"))));
    }

    [Fact]
    public void Bind_MissingRedirectUri_ReturnsNull()
    {
        Assert.Null(AuthorizationCodeRequest.Bind(Form(("code", "abc"))));
    }

    [Fact]
    public void Bind_ReadsCodeVerifier()
    {
        var request = AuthorizationCodeRequest.Bind(Form(
            ("code", "abc"),
            ("redirect_uri", "https://client.example/callback"),
            ("code_verifier", PkceTestData.Verifier)));

        Assert.NotNull(request);
        Assert.Equal(PkceTestData.Verifier, request.CodeVerifier);
    }

    [Fact]
    public void Bind_MissingCodeVerifier_ReturnsNullVerifier()
    {
        var request = AuthorizationCodeRequest.Bind(Form(
            ("code", "abc"),
            ("redirect_uri", "https://client.example/callback")));

        Assert.NotNull(request);
        Assert.Null(request.CodeVerifier);
    }

    private static FormCollection Form(params (string Key, string Value)[] values)
    {
        return new FormCollection(values.ToDictionary(
            value => value.Key,
            value => new StringValues(value.Value),
            StringComparer.Ordinal));
    }
}
