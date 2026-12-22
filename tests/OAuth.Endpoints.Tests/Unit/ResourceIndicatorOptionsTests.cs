using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class ResourceIndicatorOptionsTests
{
    [Fact]
    public void Defaults_AreEmptySets()
    {
        var options = new ResourceIndicatorOptions();

        Assert.Empty(options.RequireResourceGrantTypes);
        Assert.Empty(options.RejectResourceGrantTypes);
    }

    [Fact]
    public void GrantTypeSets_CompareOrdinally()
    {
        var options = new ResourceIndicatorOptions();
        options.RejectResourceGrantTypes.Add("Password");

        Assert.True(options.RejectResourceGrantTypes.Contains("Password"));
        Assert.False(options.RejectResourceGrantTypes.Contains("password"));
    }

    [Fact]
    public void Invalid_WithError_ExposesTheError()
    {
        var error = new OAuthError("invalid_request", "description");

        var result = ResourceIndicatorValidationResult.Invalid(error, "log reason");

        Assert.False(result.IsValid);
        Assert.Empty(result.Resources);
        Assert.Same(error, result.Error);
        Assert.Equal("log reason", result.FailureReason);
    }

    [Fact]
    public void Invalid_WithoutError_HasNullError()
    {
        var result = ResourceIndicatorValidationResult.Invalid("log reason");

        Assert.False(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal("log reason", result.FailureReason);
    }
}
