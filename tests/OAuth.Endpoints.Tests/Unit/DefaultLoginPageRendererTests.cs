using System.Text;
using Microsoft.AspNetCore.Http;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class DefaultLoginPageRendererTests
{
    [Fact]
    public async Task Render_IncludesHiddenRequestFieldsAndHtmlEncodesValues()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/oauth/authorize";
        context.Response.Body = new MemoryStream();

        var request = new AuthorizationRequest(
            "client",
            "https://client.example/callback?a=1&b=2",
            "\"><script>alert(1)</script>");

        var result = await new DefaultLoginPageRenderer().RenderAsync(context, request, null);
        await result.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.StartsWith("text/html", context.Response.ContentType);
        Assert.Contains("no-store", context.Response.Headers.CacheControl.ToString());
        Assert.Equal("DENY", context.Response.Headers["X-Frame-Options"].ToString());

        context.Response.Body.Position = 0;
        var html = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();

        Assert.Contains("name=\"client_id\" value=\"client\"", html);
        Assert.Contains(
            "name=\"redirect_uri\" value=\"https://client.example/callback?a=1&amp;b=2\"",
            html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("name=\"response_type\" value=\"code\"", html);
    }

    [Fact]
    public async Task Render_ShowsErrorAndCancelButton()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/oauth/authorize";
        context.Response.Body = new MemoryStream();

        var result = await new DefaultLoginPageRenderer().RenderAsync(
            context,
            new AuthorizationRequest("client", "https://client.example/callback", null),
            "Invalid username or password.");

        await result.ExecuteAsync(context);

        context.Response.Body.Position = 0;
        var html = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();

        Assert.Contains("Invalid username or password.", html);
        Assert.Contains("name=\"cancel\"", html);
    }
}
