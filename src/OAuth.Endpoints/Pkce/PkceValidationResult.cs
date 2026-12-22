using OAuth.Endpoints.Http;

namespace OAuth.Endpoints;

/// <summary>
/// The result of validating the RFC 7636 parameters of an authorization request.
/// </summary>
internal sealed record PkceValidationResult(
    bool IsValid,
    string? CodeChallenge,
    string? CodeChallengeMethod,
    OAuthError? Error)
{
    public static PkceValidationResult Skip()
    {
        return new PkceValidationResult(true, null, null, null);
    }

    public static PkceValidationResult Success(string codeChallenge, string codeChallengeMethod)
    {
        return new PkceValidationResult(true, codeChallenge, codeChallengeMethod, null);
    }

    public static PkceValidationResult Failure(OAuthError error)
    {
        return new PkceValidationResult(false, null, null, error);
    }
}
