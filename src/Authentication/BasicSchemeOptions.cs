using Microsoft.AspNetCore.Authentication;

namespace OAuth.Endpoints.Authentication;

public class BasicSchemeOptions : AuthenticationSchemeOptions
{
    public TimeSpan? PrincipalAbsoluteExpirationRelativeToNow { get; set; }
}