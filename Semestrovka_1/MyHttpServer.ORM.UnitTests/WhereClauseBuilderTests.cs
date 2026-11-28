
using MiniHttpServer.ORM.Query;
using MiniHttpServer.ORM.Setting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text;

namespace MyHttpServer.ORM.UnitTests;

[TestClass]
public class WhereClauseBuilderTests
{
    [TestMethod]
    public void AppendWhere_NoGroups_DoesNothing()
    {
        var sql = new StringBuilder("SELECT * FROM t");
        var parameters = new List<KeyValuePair<string, object?>>();
        WhereClauseBuilder.AppendWhere(sql, new QueryOptions(), parameters, c => c);
        Assert.AreEqual("SELECT * FROM t", sql.ToString());
        Assert.AreEqual(0, parameters.Count);
    }

    [TestMethod]
    public void AppendWhere_SingleEqual_AppendsWhereAndParameter()
    {
        var sql = new StringBuilder("SELECT * FROM t ");
        var parameters = new List<KeyValuePair<string, object?>>();
        var opts = new QueryOptions().Where("name", FilterOperator.Equal, "foo");
        WhereClauseBuilder.AppendWhere(sql, opts, parameters, c => $"\"{c}\"");

        Assert.AreEqual("SELECT * FROM t WHERE \"name\" = @p0", sql.ToString());
        Assert.AreEqual(1, parameters.Count);
        Assert.AreEqual("@p0", parameters[0].Key);
        Assert.AreEqual("foo", parameters[0].Value);
    }

    [TestMethod]
    public void AppendWhere_NullEqual_BecomesIsNull()
    {
        var sql = new StringBuilder("SELECT * FROM t ");
        var parameters = new List<KeyValuePair<string, object?>>();
        var opts = new QueryOptions().Where("x", FilterOperator.Equal, null);
        WhereClauseBuilder.AppendWhere(sql, opts, parameters, c => c);

        Assert.AreEqual("SELECT * FROM t WHERE x IS NULL", sql.ToString());
        Assert.AreEqual(0, parameters.Count);
    }

    [TestMethod]
    public void AppendWhere_InWithEmptyList_BecomesFalse()
    {
        var sql = new StringBuilder("SELECT * FROM t ");
        var parameters = new List<KeyValuePair<string, object?>>();
        var opts = new QueryOptions().Where("id", FilterOperator.In, Array.Empty<int>());
        WhereClauseBuilder.AppendWhere(sql, opts, parameters, c => c);

        Assert.AreEqual("SELECT * FROM t WHERE FALSE", sql.ToString());
    }

    [TestMethod]
    public void AppendWhere_Contains_EscapesSpecialChars()
    {
        var sql = new StringBuilder("SELECT * FROM t");
        var parameters = new List<KeyValuePair<string, object?>>();
        var opts = new QueryOptions().Where("name", FilterOperator.Contains, "a%b_c\\d");
        WhereClauseBuilder.AppendWhere(sql, opts, parameters, c => c);

        Assert.IsTrue(sql.ToString().Contains("ILIKE"));
        Assert.AreEqual("%a\\%b\\_c\\\\d%", parameters[0].Value);
    }

    [TestMethod]
    public void AppendWhere_WhereAny_GroupsWithOr()
    {
        var sql = new StringBuilder("SELECT * FROM t ");
        var parameters = new List<KeyValuePair<string, object?>>();
        var opts = new QueryOptions()
            .WhereAny(
                new Condition("a", FilterOperator.Equal, 1),
                new Condition("b", FilterOperator.Equal, 2))
            .Where("c", FilterOperator.Equal, 3);

        WhereClauseBuilder.AppendWhere(sql, opts, parameters, c => c);

        Assert.AreEqual(
            "SELECT * FROM t WHERE (a = @p0 OR b = @p1) AND c = @p2",
            sql.ToString());
    }
}