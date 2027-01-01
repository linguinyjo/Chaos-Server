#region
using System.Text;
using Chaos.Models.World;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Every armor and weapon shop buys the same items from players
/// </summary>
[NotInParallel]
public sealed class EquipmentShopTests
{
    [Test]
    [Arguments("paluten")]
    [Arguments("corsette")]
    public void Octavio_ShouldSellTheRogueArmour(string armour)
    {
        var octavio = World.CreateNpc(World.CreateMap(), "octavio");

        var item = octavio.ItemsForSale.Should()
                          .ContainSingle(item => item.Template.TemplateKey.Equals(armour, StringComparison.OrdinalIgnoreCase))
                          .Which;
        item.Template.BuyCost.Should().Be(75_000);
    }

    private static readonly string[] Shops =
    [
        "steiner", "lowell", "torrance", "octavio", "leo", "carlos", "valdemar", "alexios",
        "vidar", "marlon", "callough", "gunnar", "marcelo", "torbjorn", "shay", "avel"
    ];

    private static readonly string[] Level41Armors =
    [
        "earthGarb", "moonBodice", "mantle", "elle", "paluten", "corsette", "lorum", "stoller", "kasmaniumArmor", "kasmaniumHauberk"
    ];

    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static List<string> Buys(Merchant shop)
        => shop.ItemsToBuy
               .Select(item => item.Template.TemplateKey.ToLowerInvariant())
               .ToList();

    [Test]
    public void EveryShop_ShouldBuyTheSameItems_WithTheLevel41Armors()
    {
        var map = World.CreateMap();
        var expected = Buys(World.CreateNpc(map, Shops[0]));
        expected.Should().OnlyHaveUniqueItems();
        expected.Should().Contain(Level41Armors.Select(key => key.ToLowerInvariant()));

        foreach (var key in Shops)
        {
            var shop = World.CreateNpc(map, key);
            Buys(shop).Should().BeEquivalentTo(expected, key);

            //buying here and selling back must never make a profit
            shop.ItemsToBuy.Should().OnlyContain(item => item.Template.SellValue < item.Template.BuyCost, key);
        }
    }
}
