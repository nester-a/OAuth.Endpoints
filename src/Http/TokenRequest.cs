using System.Reflection;
using System.Security.Claims;

namespace OAuth.Endpoints.Http;

public class TokenRequest : IBindableFromHttpContext<TokenRequest>
{
    public string GrantType { get; private set; } = string.Empty;

    public string Username { get; private set; } = string.Empty;

    public string Password { get; private set; } = string.Empty;

    public string RefreshToken { get; private set; } = string.Empty;

    public string Scope { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string RedirectUri { get; private set; } = string.Empty;

    public string ClientId  { get; private set; } = string.Empty;

    private TokenRequest() {}

    public static async ValueTask<TokenRequest?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        var form = await context.Request.ReadFormAsync();
        var req = new TokenRequest()
        {
            GrantType = form["grant_type"].ToString(),
            Username = form["username"].ToString(),
            Password = form["password"].ToString(), 
            RefreshToken = form["refresh_token"].ToString(),
            Scope = form["scope"].ToString(), 
            Code = form["code"].ToString(),
            RedirectUri = form["redirect_uri"].ToString(),
            ClientId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? form["client_id"].ToString(),
        };

        return req;
    }
}