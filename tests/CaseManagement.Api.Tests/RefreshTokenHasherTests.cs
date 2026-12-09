using CaseManagement.Infrastructure.Identity;
using Xunit;

namespace CaseManagement.Api.Tests;

// Pure unit tests - no Docker or database needed.
public class RefreshTokenHasherTests
{
    [Fact]
    public void Hash_MatchesKnownSha256Value()
    {
        // Standard SHA-256 test vector for the text "abc".
        var hash = RefreshTokenHasher.Hash("abc");

        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", hash);
    }

    [Fact]
    public void Hash_SameInput_GivesSameHash()
    {
        Assert.Equal(RefreshTokenHasher.Hash("token-1"), RefreshTokenHasher.Hash("token-1"));
    }

    [Fact]
    public void Hash_DifferentInputs_GiveDifferentHashes()
    {
        Assert.NotEqual(RefreshTokenHasher.Hash("token-1"), RefreshTokenHasher.Hash("token-2"));
    }

    [Fact]
    public void Hash_IsNeverTheTokenItself()
    {
        const string token = "a-long-random-looking-refresh-token";

        var hash = RefreshTokenHasher.Hash(token);

        Assert.Equal(64, hash.Length);
        Assert.DoesNotContain(token, hash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Hash_WithNullOrEmpty_Throws(string? token)
    {
        Assert.ThrowsAny<ArgumentException>(() => RefreshTokenHasher.Hash(token!));
    }
}
