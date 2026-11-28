
using MyHttpServer.Models;

namespace MyHttpServer.FrameWork.UnitTests;

[TestClass]
public class CardValidatorTests
{
    private readonly CardValidator _v = new();

    [TestMethod]
    public void Validate_ValidCard_ReturnsNull()
    {
        var card = new Card
        {
            Name = "Tiger", Nation = "Germany", Type = "Tank",
            Rarity = "Elite", Kredits = 5, Attack = 4, Defense = 4
        };
        Assert.IsNull(_v.Validate(card));
    }

    [TestMethod]
    public void Validate_EmptyName_ReturnsError()
    {
        var card = new Card { Name = "", Nation = "Germany", Type = "Tank", Rarity = "Elite" };
        Assert.IsNotNull(_v.Validate(card));
    }

    [TestMethod]
    public void Validate_UnknownNation_ReturnsError()
    {
        var card = new Card { Name = "X", Nation = "Martians", Type = "Tank", Rarity = "Elite" };
        Assert.IsTrue(_v.Validate(card)!.Contains("нации"));
    }

    [TestMethod]
    public void Validate_AttackWithoutDefense_ReturnsError()
    {
        var card = new Card
        {
            Name = "X", Nation = "USA", Type = "Tank", Rarity = "Elite",
            Attack = 3, Defense = null
        };
        Assert.IsNotNull(_v.Validate(card));
    }

    [TestMethod]
    public void Validate_NormalizesCase()
    {
        var card = new Card
        {
            Name = "  Tiger  ", Nation = "germany", Type = "tank", Rarity = "ELITE"
        };
        _v.Validate(card);
        Assert.AreEqual("Tiger", card.Name);
        Assert.AreEqual("Germany", card.Nation);
        Assert.AreEqual("Tank", card.Type);
        Assert.AreEqual("Elite", card.Rarity);
    }
}