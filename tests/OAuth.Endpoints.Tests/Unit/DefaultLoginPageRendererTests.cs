using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class DefaultLoginPageRendererTests
{
    [Fact]
    public async Task Render_IncludesHiddenRequestFieldsAndHtmlEncodesValues()
    {
        using var culture = new CultureScope("en");
        var context = NewContext();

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

        var html = await ReadBodyAsync(context);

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
        using var culture = new CultureScope("en");
        var context = NewContext();

        var result = await new DefaultLoginPageRenderer().RenderAsync(
            context,
            new AuthorizationRequest("client", "https://client.example/callback", null),
            "Invalid username or password.");

        await result.ExecuteAsync(context);

        var html = await ReadBodyAsync(context);

        Assert.Contains("Invalid username or password.", html);
        Assert.Contains("name=\"cancel\"", html);
    }

    [Fact]
    public async Task Render_UsesRussianResources()
    {
        using var culture = new CultureScope("ru");
        var context = NewContext();

        var result = await new DefaultLoginPageRenderer().RenderAsync(
            context,
            new AuthorizationRequest("client", "https://client.example/callback", null),
            null);

        await result.ExecuteAsync(context);

        var html = await ReadBodyAsync(context);

        Assert.Contains("lang=\"ru\"", html);
        Assert.Contains("Вход", html);
        Assert.Contains("Имя пользователя", html);
        Assert.Contains("Пароль", html);
        Assert.Contains("Войти", html);
        Assert.Contains("Отмена", html);
        Assert.Contains("Продолжить в", html);
    }

    [Fact]
    public async Task Render_FallsBackToEnglishForUnknownCulture()
    {
        using var culture = new CultureScope("fr");
        var context = NewContext();

        var result = await new DefaultLoginPageRenderer().RenderAsync(
            context,
            new AuthorizationRequest("client", "https://client.example/callback", null),
            null);

        await result.ExecuteAsync(context);

        var html = await ReadBodyAsync(context);

        Assert.Contains("Sign in", html);
        Assert.Contains("Username", html);
    }

    [Fact]
    public async Task Render_WithPkce_RendersHiddenChallengeFields()
    {
        using var culture = new CultureScope("en");
        var context = NewContext();

        var request = new AuthorizationRequest("client", "https://client.example/callback", null)
        {
            CodeChallenge = PkceTestData.Challenge,
            CodeChallengeMethod = PkceTestData.Method,
        };

        var result = await new DefaultLoginPageRenderer().RenderAsync(context, request, null);
        await result.ExecuteAsync(context);

        var html = await ReadBodyAsync(context);

        Assert.Contains($"name=\"code_challenge\" value=\"{PkceTestData.Challenge}\"", html);
        Assert.Contains("name=\"code_challenge_method\" value=\"S256\"", html);
    }

    private static DefaultHttpContext NewContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/oauth/authorize";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadBodyAsync(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        return await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo original;

        public CultureScope(string name)
        {
            original = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = new CultureInfo(name);
        }

        public void Dispose()
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}
