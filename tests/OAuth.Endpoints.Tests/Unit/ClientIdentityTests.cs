using System.Security.Claims;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class ClientIdentityTests
{
    [Fact]
    public void Clone_PreservesClientIdClaimsAndAuthenticationType()
    {
        var identity = new ClientIdentity("client", authenticationType: "test");
        identity.AddClaim(new Claim("scope", "read"));

        var clone = Assert.IsType<ClientIdentity>(identity.Clone());

        Assert.Equal("client", clone.ClientId);
        Assert.Equal("test", clone.AuthenticationType);
        Assert.True(clone.IsAuthenticated);
        Assert.Contains(clone.Claims, claim => claim.Type == "scope" && claim.Value == "read");
    }
}
