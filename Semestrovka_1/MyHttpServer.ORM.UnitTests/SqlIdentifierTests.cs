
using MiniHttpServer.ORM.Query;

namespace MyHttpServer.ORM.UnitTests;

[TestClass]
public class SqlIdentifierTests
{
    [TestMethod]
    public void Quote_ValidName_ReturnsQuoted()
    {
        Assert.AreEqual("\"users\"", SqlIdentifier.Quote("users"));
        Assert.AreEqual("\"user_name\"", SqlIdentifier.Quote("user_name"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("users; DROP")]
    [DataRow("1abc")]
    [DataRow("a-b")]
    [ExpectedException(typeof(ArgumentException))]
    public void Quote_InvalidName_Throws(string bad)
    {
        SqlIdentifier.Quote(bad);
    }
}