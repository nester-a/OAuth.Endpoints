using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class AllowGrantTypeHandlerTests
{
    private readonly AllowGrantTypeHandler handler = new();
    private readonly AllowGrantTypeRequirement requirement = new();

    [Fact]
    public async Task AllowedGrantType_Succeeds()
    {
        var context = CreateContext(
            Client("client_credentials"),
            FormContext("grant_type=client_credentials"));

        await handler.HandleAsync(context);

        Assert.True(context.HasSucceeded);
    }

    [Fact]
    public async Task MissingGrantType_Fails()
    {
        var context = CreateContext(
            Client("client_credentials"),
            FormContext("scope=read"));

        await handler.HandleAsync(context);

        Assert.True(context.HasFailed);
        Assert.IsType<OAuthFailureReason>(Assert.Single(context.FailureReasons));
    }

    [Fact]
    public async Task DisallowedGrantType_Fails()
    {
        var context = CreateContext(
            Client("password"),
            FormContext("grant_type=client_credentials"));

        await handler.HandleAsync(context);

        Assert.True(context.HasFailed);
        Assert.IsType<OAuthFailureReason>(Assert.Single(context.FailureReasons));
    }

    [Fact]
    public async Task NonFormRequest_FailsWithoutReadingBody()
    {
        var context = CreateContext(
            Client("client_credentials"),
            FormContext(body: null, contentType: "application/json"));

        await handler.HandleAsync(context);

        Assert.True(context.HasFailed);
    }

    private AuthorizationHandlerContext CreateContext(ClientPrincipal client, HttpContext httpContext) =>
        new(new[] { requirement }, client, httpContext);

    private static ClientPrincipal Client(params string[] allowedGrantTypes) =>
        new(
            new ClientIdentity("client"),
            new HashSet<string>(allowedGrantTypes, StringComparer.Ordinal),
            redirectUris: null);

    private static DefaultHttpContext FormContext(
        string? body,
        string contentType = "application/x-www-form-urlencoded")
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = contentType;

        if (body is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Request.Body = new MemoryStream(bytes);
            context.Request.ContentLength = bytes.Length;
        }

        return context;
    }
}
