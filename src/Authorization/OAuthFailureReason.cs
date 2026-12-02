using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Authorization;

public class OAuthFailureReason : AuthorizationFailureReason
{
    public OAuthFailureReason(OAuthError error, IAuthorizationHandler handler, string? message = null) : base(handler, message ?? string.Empty)
    {
        Error = error;
    }

    public OAuthError Error { get; }
}