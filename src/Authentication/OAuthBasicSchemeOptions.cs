using Microsoft.AspNetCore.Authentication;

namespace OAuth.Endpoints.Authentication;

public class OAuthBasicSchemeOptions : AuthenticationSchemeOptions
{
    public TimeSpan? PrincipalAbsoluteExpirationRelativeToNow { get; set; }
}