#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Networking.Abstractions;
using Chaos.Schemas.Aisling;
using Chaos.Scripting.ItemScripts.Enchantments.FireScripts;
using Chaos.TypeMapper.Abstractions;
using Chaos.Utilities;
using FluentAssertions;
using Moq;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Has items enchanted by Dar
/// </summary>
[NotInParallel]
public sealed class EnchantItemTests
{
    private const string ARMOR_SCROLL = "enchantArmorScroll2nd";
    private const string WEAPON_SCROLL = "enchantWeaponScroll2nd";
    private const int GOLD = 100_000_000;
    private static string Weapon2 = null!;
    private static string Weapon3 = null!;
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        //the server does this when it starts
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();

        var weapons = World.Get<Chaos.Storage.Abstractions.ISimpleCache<Chaos.Models.Templates.ItemTemplate>>();
        weapons.ForceLoad();
        Weapon2 = weapons.First(item => item is { EquipmentType: EquipmentType.Weapon, LevelCircle: LevelCircle.Two }).TemplateKey;
        Weapon3 = weapons.First(item => item is { EquipmentType: EquipmentType.Weapon, LevelCircle: LevelCircle.Three }).TemplateKey;
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static (TestPlayer Player, Merchant Dar) Visit(
        string? itemKey,
        string? scrollKey,
        int level = 0,
        int scrolls = 10,
        int gold = GOLD)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map);
        var dar = World.CreateNpc(map, "dar");
        map.SimpleAdd(dar);
        player.Aisling.Gold = gold;
        player.Aisling.UserStatSheet.SetMaxWeight(1000);

        //new characters start with a shirt in the first slot
        player.Aisling.Inventory.Remove(1);

        if (itemKey is not null)
            player.Give(itemKey);

        for (var i = 0; i < level; i++)
            ItemEnchanter.AddLevel(First(player)!);

        if (scrollKey is not null)
            player.Give(scrollKey, scrolls);

        return (player, dar);
    }

    private static Item? First(TestPlayer player) => player.Aisling.Inventory[1];

    private static void Ask(TestPlayer player, Merchant dar)
    {
        player.Click(dar);
        player.Pick("Enchant Item");
    }

    [Test]
    [Arguments("culotte", ARMOR_SCROLL, 2_500)]
    [Arguments("earthGarb", "enchantArmorScroll3rd", 10_000)]
    [Arguments(null, WEAPON_SCROLL, 5_000)]
    [Arguments("3rd", "enchantWeaponScroll3rd", 20_000)]
    public void EnchantingShouldCostAScrollAndGold(string? itemKey, string scrollKey, int price)
    {
        itemKey = itemKey switch
        {
            null  => Weapon2,
            "3rd" => Weapon3,
            _     => itemKey
        };

        var (player, dar) = Visit(itemKey, scrollKey);
        Ask(player, dar);
        player.LastDialog.Should().Contain($"to +1 for {price:N0} gold").And.Contain("won't fail");
        player.Pick("Enchant it");

        player.Aisling.Gold.Should().Be(GOLD - price);
        player.Count(scrollKey).Should().Be(9);
        First(player)!.DisplayName.Should().StartWith("+1 ");
    }

    [Test]
    public void TheFirstFourLevelsShouldNeverFail()
    {
        for (var i = 0; i < 25; i++)
        {
            var (player, dar) = Visit("culotte", ARMOR_SCROLL);
            Ask(player, dar);

            for (var level = 1; level <= 4; level++)
            {
                player.LastDialog.Should().Contain("won't fail");
                player.Pick("Enchant it");
                First(player)!.Prefix.Should().Be($"+{level}");

                //dar offers the next level right away
                player.Next();
            }

            player.LastDialog.Should().Contain("to +5").And.Contain("will shatter").And.NotContain("%");
        }
    }

    [Test]
    [Arguments("culotte", ARMOR_SCROLL, 60)]
    [Arguments(null, WEAPON_SCROLL, 66)]
    public void HigherLevelsShouldFailSometimes(string? itemKey, string scrollKey, int successChance)
    {
        const int ATTEMPTS = 1_000;
        var successes = 0;

        for (var i = 0; i < ATTEMPTS; i++)
        {
            var (player, dar) = Visit(itemKey ?? Weapon2, scrollKey, 4);
            Ask(player, dar);
            player.Pick("Enchant it");
            player.Count(scrollKey).Should().Be(9);
            player.Aisling.Gold.Should().BeLessThan(GOLD);

            if (First(player) is { } item)
            {
                item.Prefix.Should().Be("+5");
                successes++;
            } else
                player.LastDialog.Should().Contain("shattered");
        }

        //more than 5 standard deviations
        (successes * 100d / ATTEMPTS).Should().BeInRange(successChance - 8, successChance + 8);
    }

    [Test]
    [Arguments(8, false)]
    [Arguments(9, true)]
    [Arguments(10, true)]
    [Arguments(15, true)]
    public void EveryoneShouldHearAboutHighEnchants(int level, bool isAnnounced)
    {
        var registry = World.Get<IClientRegistry<IChaosWorldClient>>();
        var other = World.CreatePlayer(World.CreateMap());
        var client = Mock.Get(other.Aisling.Client);
        client.SetupGet(c => c.Id).Returns((uint)Random.Shared.Next(1, int.MaxValue));
        client.SetupGet(c => c.Aisling).Returns(other.Aisling);

        //somebody who is still logging in
        var early = new Mock<IChaosWorldClient>();
        early.SetupGet(c => c.Id).Returns((uint)Random.Shared.Next(1, int.MaxValue));
        registry.TryAdd(client.Object).Should().BeTrue();
        registry.TryAdd(early.Object).Should().BeTrue();

        try
        {
            for (var i = 0; i < 200; i++)
            {
                other.Events.Clear();
                var (player, dar) = Visit("culotte", ARMOR_SCROLL, level);
                Ask(player, dar);
                player.Pick("Enchant it");

                if (First(player) is null)
                {
                    other.Events.Should().BeEmpty("failures aren't announced");

                    continue;
                }

                if (isAnnounced)
                    other.Events.Should().ContainSingle().Which.Should().Contain($"{player.Aisling.Name} has enchanted a +{level + 1} Culotte!");
                else
                    other.Events.Should().BeEmpty();

                return;
            }

            Assert.Fail("It never worked");
        } finally
        {
            registry.TryRemove(client.Object.Id, out _);
            registry.TryRemove(early.Object.Id, out _);
        }
    }

    [Test]
    public void DarShouldExplainWhatIsMissing()
    {
        var (player, dar) = Visit(null, null);
        Ask(player, dar);
        player.LastDialog.Should().Contain("first inventory slot");

        //armor of the first circle doesn't have a scroll yet
        (player, dar) = Visit("dobok", ARMOR_SCROLL);
        Ask(player, dar);
        player.LastDialog.Should().Contain("no scroll");

        (player, dar) = Visit("culotte", WEAPON_SCROLL);
        Ask(player, dar);
        player.LastDialog.Should().Contain("Enchant Armor Scroll (C2)").And.Contain("2,500 gold");

        (player, dar) = Visit("culotte", ARMOR_SCROLL, 16);
        Ask(player, dar);
        player.LastDialog.Should().Contain("can't get any stronger");
        player.Count(ARMOR_SCROLL).Should().Be(10);
    }

    [Test]
    public void NothingShouldBeTakenWithoutEnoughGold()
    {
        var (player, dar) = Visit("culotte", ARMOR_SCROLL, gold: 2_499);
        Ask(player, dar);
        player.Pick("Enchant it");
        player.LastDialog.Should().Contain("enough gold");
        player.Aisling.Gold.Should().Be(2_499);
        player.Count(ARMOR_SCROLL).Should().Be(10);
        First(player)!.DisplayName.Should().Be("Culotte");
    }

    [Test]
    public void NothingShouldBeTakenWhenItemsWereMoved()
    {
        var (player, dar) = Visit("culotte", ARMOR_SCROLL);
        player.Give("earthGarb");
        Ask(player, dar);
        player.Aisling.Inventory.TrySwap(1, 3).Should().BeTrue();
        player.Pick("Enchant it");
        player.LastDialog.Should().Contain("isn't what you showed me");

        //the scroll could be gone as well
        (player, dar) = Visit("culotte", ARMOR_SCROLL, scrolls: 1);
        Ask(player, dar);
        player.Drop(ARMOR_SCROLL, 1);
        player.Pick("Enchant it");
        player.Aisling.Gold.Should().Be(GOLD);
        First(player)!.DisplayName.Should().Be("Culotte");
    }

    [Test]
    public void ScrollsShouldNotWorkFromTheBag()
    {
        var (player, _) = Visit("culotte", ARMOR_SCROLL);
        player.Aisling.Inventory[2]!.Use(player.Aisling);
        player.Events.Should().ContainSingle().Which.Should().Contain("Dar");
        player.Count(ARMOR_SCROLL).Should().Be(10);
        First(player)!.DisplayName.Should().Be("Culotte");
    }

    [Test]
    public void EnchantsShouldBeSaved()
    {
        var mapper = World.Get<ITypeMapper>();
        var (player, _) = Visit("culotte", ARMOR_SCROLL, 12);
        var item = First(player)!;
        item.Dye = "Mileth";
        item.DisplayName.Should().Be("+12 Mileth Culotte");
        item.Modifiers.MaximumHp.Should().Be(12 * 25);

        var loaded = mapper.Map<Item>(mapper.Map<ItemSchema>(item));
        loaded.DisplayName.Should().Be("+12 Mileth Culotte");
        loaded.Modifiers.MaximumHp.Should().Be(12 * 25);
    }

    [Test]
    [Arguments(0, "Culotte")]
    [Arguments(12, "+12 Culotte")]
    public void RemovingEnchantsShouldKeepTheLevel(int level, string name)
    {
        var (player, dar) = Visit("culotte", null, level);

        RemoveEnchants("Yes please");
        player.LastDialog.Should().Contain("nothing for me to remove");
        First(player)!.DisplayName.Should().Be(name);

        First(player)!.AddScript<FireDefensePrefixScript>();
        First(player)!.DisplayName.Should().Be("Fire Culotte");

        RemoveEnchants("No thanks");
        First(player)!.DisplayName.Should().Be("Fire Culotte");

        RemoveEnchants("Yes please");
        player.LastDialog.Should().Contain("I have removed");
        First(player)!.DisplayName.Should().Be(name);
        First(player)!.Modifiers.MaximumHp.Should().Be(level * 25);
        First(player)!.ScriptKeys.Should().NotContain(key => key.Contains("fire", StringComparison.OrdinalIgnoreCase));
        ItemEnchanter.GetLevel(First(player)!).Should().Be(level);

        return;

        void RemoveEnchants(string answer)
        {
            player.Click(dar);
            player.Pick("Remove Enchants");
            player.Pick(answer);
        }
    }
}
