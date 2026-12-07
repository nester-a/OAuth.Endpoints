namespace OAuth.Endpoints;

/// <summary>
/// The result of validating resource indicators.
/// </summary>
public sealed record ResourceIndicatorValidationResult
{
    private ResourceIndicatorValidationResult(
        bool isValid,
        IReadOnlyList<string> resources,
        string? failureReason)
    {
        IsValid = isValid;
        Resources = resources;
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
        return new ResourceIndicatorValidationResult(true, resources, null);
    }

    /// <summary>
    /// Creates a failed validation result.
    /// </summary>
    /// <param name="failureReason">The reason for the rejection, used for logging.</param>
    /// <returns>An invalid result.</returns>
    public static ResourceIndicatorValidationResult Invalid(string failureReason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureReason);
        return new ResourceIndicatorValidationResult(false, [], failureReason);
    }
}
