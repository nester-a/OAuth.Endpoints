namespace OAuth.Endpoints.Tests.Unit;

public sealed class PkceTests
{
    [Fact]
    public void Verify_S256_MatchesRfc7636AppendixBVector()
    {
        Assert.True(Pkce.Verify(PkceTestData.Verifier, PkceTestData.Challenge, Pkce.S256));
    }

    [Fact]
    public void Verify_S256_WrongVerifier_ReturnsFalse()
    {
        var wrong = new string('a', PkceTestData.Verifier.Length);

        Assert.False(Pkce.Verify(wrong, PkceTestData.Challenge, Pkce.S256));
    }

    [Fact]
    public void Verify_Plain_ComparesValuesDirectly()
    {
        var challenge = new string('b', 43);

        Assert.True(Pkce.Verify(challenge, challenge, Pkce.Plain));
        Assert.False(Pkce.Verify(new string('c', 43), challenge, Pkce.Plain));
    }

    [Fact]
    public void Verify_UnknownMethod_ReturnsFalse()
    {
        Assert.False(Pkce.Verify(PkceTestData.Verifier, PkceTestData.Challenge, "S512"));
    }

    [Fact]
    public void Verify_MissingOrShortVerifier_ReturnsFalse()
    {
        Assert.False(Pkce.Verify(null, PkceTestData.Challenge, Pkce.S256));
        Assert.False(Pkce.Verify(string.Empty, PkceTestData.Challenge, Pkce.S256));
        Assert.False(Pkce.Verify(new string('a', 42), PkceTestData.Challenge, Pkce.S256));
    }

    [Theory]
    [InlineData(43, true)]
    [InlineData(128, true)]
    [InlineData(42, false)]
    [InlineData(129, false)]
    public void IsValidCode_EnforcesLengthBounds(int length, bool expected)
    {
        Assert.Equal(expected, Pkce.IsValidCode(new string('a', length)));
    }

    [Theory]
    [InlineData("a-b.c_d~e")]
    [InlineData("abc+def")]
    [InlineData("abc def")]
    [InlineData("abc=def")]
    public void IsValidCode_EnforcesUnreservedCharacters(string value)
    {
        var padded = value.PadRight(43, 'a');

        Assert.Equal(!value.Any(c => c is '+' or ' ' or '='), Pkce.IsValidCode(padded));
    }
}
