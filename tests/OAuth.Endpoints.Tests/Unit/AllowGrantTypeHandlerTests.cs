using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class AllowGrantTypeHandlerTests
{
    private readonly AllowGrantTypeHandler handler;
    private readonly AllowGrantTypeRequirement requirement = new();

    public AllowGrantTypeHandlerTests()
    {
        var services = new ServiceCollection();
        services.AddTokenRequestHandler<StubHandler>("client_credentials");
        services.AddTokenRequestHandler<StubHandler>("password");

        handler = new AllowGrantTypeHandler(new HandlersSet(services.BuildServiceProvider()));
    }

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
        Assert.Equal("invalid_request", FailureReason(context).Error.Error);
    }

    [Fact]
    public async Task DisallowedGrantType_FailsUnauthorizedClient()
    {
        var context = CreateContext(
            Client("password"),
            FormContext("grant_type=client_credentials"));

        await handler.HandleAsync(context);

        Assert.True(context.HasFailed);
        Assert.Equal("unauthorized_client", FailureReason(context).Error.Error);
    }

    [Fact]
    public async Task UnknownGrantType_FailsUnsupportedGrantType()
    {
        var context = CreateContext(
            Client("client_credentials"),
            FormContext("grant_type=unknown"));

        await handler.HandleAsync(context);

        Assert.True(context.HasFailed);
        Assert.Equal("unsupported_grant_type", FailureReason(context).Error.Error);
    }

    [Fact]
    public async Task NonFormRequest_FailsWithoutReadingBody()
    {
        var context = CreateContext(
            Client("client_credentials"),
            FormContext(body: null, contentType: "application/json"));

        await handler.HandleAsync(context);

        Assert.True(context.HasFailed);
        Assert.Equal("invalid_request", FailureReason(context).Error.Error);
    }

    [Fact]
    public void FailureReason_ExposesError()
    {
        var error = new OAuthError("invalid_client");

        var reason = new OAuthFailureReason(error, handler);

        Assert.Same(error, reason.Error);
    }

    private AuthorizationHandlerContext CreateContext(ClientPrincipal client, HttpContext httpContext) =>
        new(new[] { requirement }, client, httpContext);

    private static OAuthFailureReason FailureReason(AuthorizationHandlerContext context) =>
        Assert.IsType<OAuthFailureReason>(Assert.Single(context.FailureReasons));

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

    private sealed class StubHandler : ITokenRequestHandler
    {
        public Task<OAuthResult> HandleAsync(TokenRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
