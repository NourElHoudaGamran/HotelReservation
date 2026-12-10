using Hotel.Data.Services;

namespace Hotel.Tests.Unit;

public sealed class PasswordHashingTests
{
    [Fact]
    public void Hash_StoresAnEncodedHashAndVerifiesOnlyTheOriginalPassword()
    {
        const string password = "Unit-Test-Password-872";

        var hash = PasswordHashing.Hash(password);

        Assert.NotEqual(password, hash);
        Assert.StartsWith("pbkdf2-sha256$", hash, StringComparison.Ordinal);
        Assert.True(PasswordHashing.Verify(password, hash));
        Assert.False(PasswordHashing.Verify(password + "x", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("pbkdf2-sha256$1$bad$bad")]
    public void Verify_RejectsMalformedHashes(string hash) =>
        Assert.False(PasswordHashing.Verify("anything", hash));
}
