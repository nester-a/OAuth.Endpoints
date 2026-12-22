using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// A claims identity that identifies an OAuth client.
/// </summary>
public class ClientIdentity : ClaimsIdentity
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClientIdentity"/> class by copying another client identity.
    /// </summary>
    /// <param name="identity">The identity to copy.</param>
    public ClientIdentity(ClientIdentity identity)
        : base(identity)
    {
        ClientId = identity.ClientId;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ClientIdentity"/> class.
    /// </summary>
    /// <param name="clientId">The client identifier.</param>
    /// <param name="authenticationType">The authentication type used by the identity.</param>
    public ClientIdentity(string clientId, string? authenticationType = null)
        : base(authenticationType)
    {
        ClientId = clientId;
    }

    /// <summary>
    /// Gets the client identifier.
    /// </summary>
    public string ClientId { get; init; }

    /// <inheritdoc />
    public override ClaimsIdentity Clone()
    {
        return new ClientIdentity(this);
    }
}
