using Erinnerfant.Services.Security;

namespace Erinnerfant.Tests;

public sealed class Pbkdf2PinHasherTests
{
    private readonly Pbkdf2PinHasher _hasher = new(iterations: 1_000);

    [Theory]
    [InlineData("0000")]
    [InlineData("1234")]
    [InlineData("9876")]
    public void Verify_CorrectPin_Succeeds(string pin)
    {
        Assert.True(_hasher.Verify(pin, _hasher.Hash(pin)));
    }

    [Fact]
    public void Verify_WrongPin_Fails()
    {
        var hash = _hasher.Hash("1234");

        Assert.False(_hasher.Verify("1235", hash));
        Assert.False(_hasher.Verify("4321", hash));
    }

    [Fact]
    public void Hash_IsSaltedAndNeverContainsThePin()
    {
        var first = _hasher.Hash("1234");
        var second = _hasher.Hash("1234");

        Assert.NotEqual(first, second);
        Assert.StartsWith("pbkdf2-sha256$1000$", first);
        Assert.DoesNotContain("1234", first);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("12a4")]
    [InlineData(" 123")]
    [InlineData("١٢٣٤")]
    public void Hash_MalformedPin_Throws(string pin)
    {
        Assert.Throws<ArgumentException>(() => _hasher.Hash(pin));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("abcd")]
    public void Verify_MalformedPin_Fails(string pin)
    {
        Assert.False(_hasher.Verify(pin, _hasher.Hash("1234")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234")]
    [InlineData("sha1$1000$c2FsdA==$aGFzaA==")]
    [InlineData("pbkdf2-sha256$0$c2FsdA==$aGFzaA==")]
    [InlineData("pbkdf2-sha256$1000$not-base64$aGFzaA==")]
    [InlineData("pbkdf2-sha256$1000$c2FsdA==")]
    public void Verify_MalformedHash_Fails(string storedHash)
    {
        Assert.False(_hasher.Verify("1234", storedHash));
    }

    [Fact]
    public void Verify_TamperedHash_Fails()
    {
        var parts = _hasher.Hash("1234").Split('$');
        var bytes = Convert.FromBase64String(parts[3]);
        bytes[0] ^= 0xFF;
        parts[3] = Convert.ToBase64String(bytes);

        Assert.False(_hasher.Verify("1234", string.Join('$', parts)));
    }

    [Fact]
    public void Verify_UsesWorkFactorStoredInHash()
    {
        var hash = new Pbkdf2PinHasher(iterations: 2_000).Hash("2468");

        Assert.True(_hasher.Verify("2468", hash));
    }

    [Theory]
    [InlineData("0000", true)]
    [InlineData("0123", true)]
    [InlineData("123", false)]
    [InlineData("12345", false)]
    [InlineData("12 4", false)]
    [InlineData("１２３４", false)]
    [InlineData(null, false)]
    public void PinPolicy_AcceptsExactlyFourAsciiDigits(string? pin, bool expected)
    {
        Assert.Equal(expected, PinPolicy.IsWellFormed(pin));
    }
}
