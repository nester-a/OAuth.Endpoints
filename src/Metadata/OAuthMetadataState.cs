namespace OAuth.Endpoints;

/// <summary>
/// Tracks which optional endpoints are mapped so that RFC 8414 metadata reflects the actual server.
/// </summary>
internal sealed class OAuthMetadataState
{
    public bool IntrospectionMapped { get; set; }

    public bool RevocationMapped { get; set; }
}
