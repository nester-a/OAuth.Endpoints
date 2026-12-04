using OAuth.Endpoints.Resources;

namespace OAuth.Endpoints.Http;

internal static class OAuthErrors
{
    private const string errorUri = "https://www.rfc-editor.org/info/rfc6749/#section-5.2";

    public static OAuthError InvalidRequest => new(
        "invalid_request",
        UiStrings.ErrorInvalidRequestDescription,
        errorUri);

    public static OAuthError UnsupportedGrantType => new(
        "unsupported_grant_type",
        UiStrings.ErrorUnsupportedGrantTypeDescription,
        errorUri);

    public static OAuthError InvalidClient => new(
        "invalid_client",
        UiStrings.ErrorInvalidClientDescription,
        errorUri);

    public static OAuthError InvalidGrant => new(
        "invalid_grant",
        UiStrings.ErrorInvalidGrantDescription,
        errorUri);

    public static OAuthError UnauthorizedClient => new(
        "unauthorized_client",
        UiStrings.ErrorUnauthorizedClientDescription,
        errorUri);

    public static OAuthError UnsupportedResponseType => new(
        "unsupported_response_type",
        UiStrings.ErrorUnsupportedResponseTypeDescription,
        errorUri);

    public static OAuthError AccessDenied => new(
        "access_denied",
        UiStrings.ErrorAccessDeniedDescription,
        errorUri);
}
