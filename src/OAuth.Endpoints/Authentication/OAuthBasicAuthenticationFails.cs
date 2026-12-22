using Microsoft.AspNetCore.Authentication;

namespace OAuth.Endpoints.Authentication;

internal static class OAuthBasicAuthenticationFails
{
    public static AuthenticateResult ClientNotFound = AuthenticateResult.Fail("Client not found");
    public static AuthenticateResult CredentialsAreNotValid = AuthenticateResult.Fail("Credentials are not valid Base64");
    public static AuthenticateResult MissingSeparator = AuthenticateResult.Fail("Credentials are missing the ':' separator");
}