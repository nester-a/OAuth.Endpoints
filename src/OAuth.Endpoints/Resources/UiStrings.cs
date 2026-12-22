using System.Globalization;
using System.Resources;

namespace OAuth.Endpoints.Resources;

internal static class UiStrings
{
    private static readonly ResourceManager Manager =
        new("OAuth.Endpoints.Resources.UiStrings", typeof(UiStrings).Assembly);

    public static string LoginTitle => Get(nameof(LoginTitle));

    public static string LoginHeading => Get(nameof(LoginHeading));

    public static string LoginContinueTo => Get(nameof(LoginContinueTo));

    public static string LoginUsername => Get(nameof(LoginUsername));

    public static string LoginPassword => Get(nameof(LoginPassword));

    public static string LoginSignIn => Get(nameof(LoginSignIn));

    public static string LoginCancel => Get(nameof(LoginCancel));

    public static string LoginCredentialsRequired => Get(nameof(LoginCredentialsRequired));

    public static string LoginInvalidCredentials => Get(nameof(LoginInvalidCredentials));

    public static string ErrorInvalidRequestTitle => Get(nameof(ErrorInvalidRequestTitle));

    public static string ErrorFormContentType => Get(nameof(ErrorFormContentType));

    public static string ErrorFormUnreadable => Get(nameof(ErrorFormUnreadable));

    public static string ErrorInvalidAuthorizationTitle => Get(nameof(ErrorInvalidAuthorizationTitle));

    public static string ErrorInvalidAuthorizationMessage => Get(nameof(ErrorInvalidAuthorizationMessage));

    public static string ErrorNotConfiguredTitle => Get(nameof(ErrorNotConfiguredTitle));

    public static string ErrorNotConfiguredMessage => Get(nameof(ErrorNotConfiguredMessage));

    public static string ErrorInvalidRequestDescription => Get(nameof(ErrorInvalidRequestDescription));

    public static string ErrorUnsupportedGrantTypeDescription => Get(nameof(ErrorUnsupportedGrantTypeDescription));

    public static string ErrorInvalidClientDescription => Get(nameof(ErrorInvalidClientDescription));

    public static string ErrorInvalidGrantDescription => Get(nameof(ErrorInvalidGrantDescription));

    public static string ErrorUnauthorizedClientDescription => Get(nameof(ErrorUnauthorizedClientDescription));

    public static string ErrorUnsupportedResponseTypeDescription => Get(nameof(ErrorUnsupportedResponseTypeDescription));

    public static string ErrorAccessDeniedDescription => Get(nameof(ErrorAccessDeniedDescription));

    public static string ErrorUnsupportedTokenTypeDescription => Get(nameof(ErrorUnsupportedTokenTypeDescription));

    public static string ErrorInvalidTargetDescription => Get(nameof(ErrorInvalidTargetDescription));

    public static string ErrorPkceChallengeRequiredDescription => Get(nameof(ErrorPkceChallengeRequiredDescription));

    public static string ErrorPkceChallengeInvalidDescription => Get(nameof(ErrorPkceChallengeInvalidDescription));

    public static string ErrorPkceMethodUnsupportedDescription => Get(nameof(ErrorPkceMethodUnsupportedDescription));

    public static string Format(string name, params object?[] args)
    {
        var format = Get(name);
        try
        {
            return string.Format(CultureInfo.CurrentUICulture, format, args);
        }
        catch (FormatException)
        {
            return format;
        }
    }

    private static string Get(string name)
    {
        return Manager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
    }
}
