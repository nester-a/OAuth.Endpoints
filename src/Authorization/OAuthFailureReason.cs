using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Authorization;

public class OAuthFailureReason : AuthorizationFailureReason
{
    private readonly OAuthError error;

    public OAuthFailureReason(OAuthError error, IAuthorizationHandler handler, string? message = null) : base(handler, message ?? string.Empty)
    {
        this.error = error;
    }
}