using OAuth.Endpoints.Resources;

namespace OAuth.Endpoints.Http;

internal static class OAuthErrors
{
    private const string errorUri = "https://www.rfc-editor.org/info/rfc6749/#section-5.2";
    private const string revocationErrorUri = "https://www.rfc-editor.org/info/rfc7009/#section-2.2.1";
    private const string resourceIndicatorErrorUri = "https://www.rfc-editor.org/info/rfc8707/#section-2";
    private const string pkceErrorUri = "https://www.rfc-editor.org/info/rfc7636/#section-4.4.1";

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

    public static OAuthError UnsupportedTokenType => new(
        "unsupported_token_type",
        UiStrings.ErrorUnsupportedTokenTypeDescription,
        revocationErrorUri);

    public static OAuthError InvalidTarget => new(
        "invalid_target",
        UiStrings.ErrorInvalidTargetDescription,
        resourceIndicatorErrorUri);

    public static OAuthError PkceChallengeRequired => new(
        "invalid_request",
        UiStrings.ErrorPkceChallengeRequiredDescription,
        pkceErrorUri);

    public static OAuthError PkceChallengeInvalid => new(
        "invalid_request",
        UiStrings.ErrorPkceChallengeInvalidDescription,
        pkceErrorUri);

    public static OAuthError PkceMethodUnsupported => new(
        "invalid_request",
        UiStrings.ErrorPkceMethodUnsupportedDescription,
        pkceErrorUri);
}
