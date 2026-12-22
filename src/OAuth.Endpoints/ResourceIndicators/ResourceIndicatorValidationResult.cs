using OAuth.Endpoints.Http;

namespace OAuth.Endpoints;

/// <summary>
/// The result of validating resource indicators.
/// </summary>
public sealed record ResourceIndicatorValidationResult
{
    private ResourceIndicatorValidationResult(
        bool isValid,
        IReadOnlyList<string> resources,
        OAuthError? error,
        string? failureReason)
    {
        IsValid = isValid;
        Resources = resources;
        Error = error;
        FailureReason = failureReason;
    }

    /// <summary>
    /// Gets a value indicating whether the requested resources are acceptable.
    /// </summary>
    public bool IsValid { get; }

    /// <summary>
    /// Gets the accepted resources. When <see cref="IsValid"/> is <see langword="false"/> the list
    /// is empty.
    /// </summary>
    public IReadOnlyList<string> Resources { get; }

    /// <summary>
    /// Gets the OAuth error code to return to the client when <see cref="IsValid"/> is
    /// <see langword="false"/>. When <see langword="null"/>, the endpoints use
    /// <c>invalid_target</c>.
    /// </summary>
    public OAuthError? Error { get; }

    /// <summary>
    /// Gets a human-readable reason for a rejection. This value is used for logging only and is
    /// never sent to the client.
    /// </summary>
    public string? FailureReason { get; }

    /// <summary>
    /// Creates a successful validation result.
    /// </summary>
    /// <param name="resources">The accepted resources.</param>
    /// <returns>A valid result.</returns>
    public static ResourceIndicatorValidationResult Valid(IReadOnlyList<string> resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        return new ResourceIndicatorValidationResult(true, resources, null, null);
    }

    /// <summary>
    /// Creates a failed validation result that is reported to the client as
    /// <c>invalid_target</c>.
    /// </summary>
    /// <param name="failureReason">The reason for the rejection, used for logging.</param>
    /// <returns>An invalid result.</returns>
    public static ResourceIndicatorValidationResult Invalid(string failureReason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureReason);
        return new ResourceIndicatorValidationResult(false, [], null, failureReason);
    }

    /// <summary>
    /// Creates a failed validation result with an explicit OAuth error code.
    /// </summary>
    /// <param name="error">The OAuth error code to return to the client.</param>
    /// <param name="failureReason">The reason for the rejection, used for logging.</param>
    /// <returns>An invalid result.</returns>
    public static ResourceIndicatorValidationResult Invalid(OAuthError error, string failureReason)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentException.ThrowIfNullOrWhiteSpace(failureReason);
        return new ResourceIndicatorValidationResult(false, [], error, failureReason);
    }
}
