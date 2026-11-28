
using Microsoft.VisualStudio.TestTools.UnitTesting; using MyHttpServer.Services;

namespace MyHttpServer.FrameWork.UnitTests;

[TestClass]
public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [TestMethod]
    public void Hash_And_Verify_Roundtrip()
    {
        var hash = _hasher.Hash("correct horse");
        Assert.IsTrue(_hasher.Verify("correct horse", hash));
        Assert.IsFalse(_hasher.Verify("wrong", hash));
    }

    [TestMethod]
    public void Hash_ProducesUniqueSalts()
    {
        var h1 = _hasher.Hash("same");
        var h2 = _hasher.Hash("same");
        Assert.AreNotEqual(h1, h2);
    }

    [TestMethod]
    public void NeedsRehash_LegacySha256_ReturnsTrue()
    {
        var legacy = new string('a', 64);
        Assert.IsTrue(_hasher.NeedsRehash(legacy));
    }

    [TestMethod]
    public void NeedsRehash_CurrentFormat_ReturnsFalse()
    {
        var fresh = _hasher.Hash("pwd");
        Assert.IsFalse(_hasher.NeedsRehash(fresh));
    }

    [TestMethod]
    public void Verify_LegacySha256_StillWorks()
    {
        var legacy = "5e884898da28047151d0e56f8dc6292773603d0d6aabbdd62a11ef721d1542d8";
        Assert.IsTrue(_hasher.Verify("password", legacy));
    }
}