using System.Globalization;
using System.Resources;

namespace OAuth.Endpoints.OpenApi.Resources;

internal static class OpenApiStrings
{
    private static readonly ResourceManager Manager =
        new("OAuth.Endpoints.OpenApi.Resources.OpenApiStrings", typeof(OpenApiStrings).Assembly);

    public static string TokenSummary => Get(nameof(TokenSummary));

    public static string AuthorizeGetSummary => Get(nameof(AuthorizeGetSummary));

    public static string AuthorizePostSummary => Get(nameof(AuthorizePostSummary));

    public static string IntrospectSummary => Get(nameof(IntrospectSummary));

    public static string RevokeSummary => Get(nameof(RevokeSummary));

    public static string MetadataSummary => Get(nameof(MetadataSummary));

    public static string GrantTypeDescription => Get(nameof(GrantTypeDescription));

    public static string UsernamePasswordGrantDescription => Get(nameof(UsernamePasswordGrantDescription));

    public static string PasswordDescription => Get(nameof(PasswordDescription));

    public static string RefreshTokenDescription => Get(nameof(RefreshTokenDescription));

    public static string CodeDescription => Get(nameof(CodeDescription));

    public static string RedirectUriTokenDescription => Get(nameof(RedirectUriTokenDescription));

    public static string ResourceTokenDescription => Get(nameof(ResourceTokenDescription));

    public static string ScopeRequestDescription => Get(nameof(ScopeRequestDescription));

    public static string ResponseTypeDescription => Get(nameof(ResponseTypeDescription));

    public static string ClientIdDescription => Get(nameof(ClientIdDescription));

    public static string RedirectUriAuthorizeDescription => Get(nameof(RedirectUriAuthorizeDescription));

    public static string StateDescription => Get(nameof(StateDescription));

    public static string CodeChallengeDescription => Get(nameof(CodeChallengeDescription));

    public static string CodeChallengeMethodDescription => Get(nameof(CodeChallengeMethodDescription));

    public static string RequestedResourceDescription => Get(nameof(RequestedResourceDescription));

    public static string ErrorQueryDescription => Get(nameof(ErrorQueryDescription));

    public static string ErrorDescriptionQueryDescription => Get(nameof(ErrorDescriptionQueryDescription));

    public static string UsernameDescription => Get(nameof(UsernameDescription));

    public static string PasswordFormDescription => Get(nameof(PasswordFormDescription));

    public static string RedirectUriDescription => Get(nameof(RedirectUriDescription));

    public static string CancelDescription => Get(nameof(CancelDescription));

    public static string TokenIntrospectDescription => Get(nameof(TokenIntrospectDescription));

    public static string TokenTypeHintDescription => Get(nameof(TokenTypeHintDescription));

    public static string TokenRevokeDescription => Get(nameof(TokenRevokeDescription));

    public static string TokenRequestBodyDescription => Get(nameof(TokenRequestBodyDescription));

    public static string AuthorizePostRequestBodyDescription => Get(nameof(AuthorizePostRequestBodyDescription));

    public static string IntrospectRequestBodyDescription => Get(nameof(IntrospectRequestBodyDescription));

    public static string RevokeRequestBodyDescription => Get(nameof(RevokeRequestBodyDescription));

    public static string TokenIssuedResponseDescription => Get(nameof(TokenIssuedResponseDescription));

    public static string TokenRejectedResponseDescription => Get(nameof(TokenRejectedResponseDescription));

    public static string LoginPageResponseDescription => Get(nameof(LoginPageResponseDescription));

    public static string InvalidAuthorizationResponseDescription => Get(nameof(InvalidAuthorizationResponseDescription));

    public static string LoginPageInvalidCredentialsResponseDescription =>
        Get(nameof(LoginPageInvalidCredentialsResponseDescription));

    public static string IntrospectSuccessResponseDescription => Get(nameof(IntrospectSuccessResponseDescription));

    public static string IntrospectRejectedResponseDescription => Get(nameof(IntrospectRejectedResponseDescription));

    public static string RevokeSuccessResponseDescription => Get(nameof(RevokeSuccessResponseDescription));

    public static string RevokeRejectedResponseDescription => Get(nameof(RevokeRejectedResponseDescription));

    public static string MetadataResponseDescription => Get(nameof(MetadataResponseDescription));

    public static string RedirectResponseDescription => Get(nameof(RedirectResponseDescription));

    public static string LocationHeaderDescription => Get(nameof(LocationHeaderDescription));

    public static string ClientAuthenticationFailedResponseDescription =>
        Get(nameof(ClientAuthenticationFailedResponseDescription));

    public static string AccessTokenDescription => Get(nameof(AccessTokenDescription));

    public static string TokenTypeIssuedDescription => Get(nameof(TokenTypeIssuedDescription));

    public static string ExpiresInDescription => Get(nameof(ExpiresInDescription));

    public static string RefreshTokenSchemaDescription => Get(nameof(RefreshTokenSchemaDescription));

    public static string ScopeTokenSchemaDescription => Get(nameof(ScopeTokenSchemaDescription));

    public static string ErrorCodeDescription => Get(nameof(ErrorCodeDescription));

    public static string ErrorDescriptionSchemaDescription => Get(nameof(ErrorDescriptionSchemaDescription));

    public static string ErrorUriDescription => Get(nameof(ErrorUriDescription));

    public static string ActiveDescription => Get(nameof(ActiveDescription));

    public static string ScopeIntrospectionDescription => Get(nameof(ScopeIntrospectionDescription));

    public static string ClientIdSchemaDescription => Get(nameof(ClientIdSchemaDescription));

    public static string UsernameSchemaDescription => Get(nameof(UsernameSchemaDescription));

    public static string TokenTypeIntrospectionDescription => Get(nameof(TokenTypeIntrospectionDescription));

    public static string ExpDescription => Get(nameof(ExpDescription));

    public static string IatDescription => Get(nameof(IatDescription));

    public static string NbfDescription => Get(nameof(NbfDescription));

    public static string SubDescription => Get(nameof(SubDescription));

    public static string AudDescription => Get(nameof(AudDescription));

    public static string IssDescription => Get(nameof(IssDescription));

    public static string JtiDescription => Get(nameof(JtiDescription));

    public static string IssuerDescription => Get(nameof(IssuerDescription));

    public static string AuthorizationEndpointDescription => Get(nameof(AuthorizationEndpointDescription));

    public static string TokenEndpointDescription => Get(nameof(TokenEndpointDescription));

    public static string IntrospectionEndpointDescription => Get(nameof(IntrospectionEndpointDescription));

    public static string RevocationEndpointDescription => Get(nameof(RevocationEndpointDescription));

    public static string GrantTypesSupportedDescription => Get(nameof(GrantTypesSupportedDescription));

    public static string ResponseTypesSupportedDescription => Get(nameof(ResponseTypesSupportedDescription));

    public static string TokenEndpointAuthMethodsSupportedDescription =>
        Get(nameof(TokenEndpointAuthMethodsSupportedDescription));

    public static string CodeChallengeMethodsSupportedDescription =>
        Get(nameof(CodeChallengeMethodsSupportedDescription));

    public static string AuthorizationResponseIssSupportedDescription =>
        Get(nameof(AuthorizationResponseIssSupportedDescription));

    public static string OAuthTagDescription => Get(nameof(OAuthTagDescription));

    public static string OAuthBasicSecuritySchemeDescription => Get(nameof(OAuthBasicSecuritySchemeDescription));

    private static string Get(string name)
    {
        return Manager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
    }
}
