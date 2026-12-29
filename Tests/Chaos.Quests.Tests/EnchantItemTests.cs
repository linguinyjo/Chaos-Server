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
///     Has items enchanted by Cian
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

    private static (TestPlayer Player, Merchant Cian) Visit(
        string? itemKey,
        string? scrollKey,
        int level = 0,
        int scrolls = 10,
        int gold = GOLD)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map);
        var cian = World.CreateNpc(map, "cian");
        map.SimpleAdd(cian);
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

        return (player, cian);
    }

    private static Item? First(TestPlayer player) => player.Aisling.Inventory[1];

    private static void Ask(TestPlayer player, Merchant cian)
    {
        player.Click(cian);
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

        var (player, cian) = Visit(itemKey, scrollKey);
        Ask(player, cian);
        player.LastDialog.Should().Contain($"to +1 for {price:N0} gold").And.NotContain("fail");
        player.Pick("Enchant it");

        player.Aisling.Gold.Should().Be(GOLD - price);
        player.Count(scrollKey).Should().Be(9);
        First(player)!.DisplayName.Should().StartWith("+1 ");
    }

    [Test]
    [Arguments("shagreenBoots", ARMOR_SCROLL)]
    [Arguments("silkBoots", "enchantArmorScroll3rd")]
    public void BootsShouldNotBeEnchanted(string boots, string scrollKey)
    {
        var (player, cian) = Visit(boots, scrollKey);
        Ask(player, cian);

        player.LastDialog.Should().Contain("I can't enchant your");
        player.Aisling.Gold.Should().Be(GOLD);
        player.Count(scrollKey).Should().Be(10);
    }

    [Test]
    public void TheFirstFourLevelsShouldNeverFail()
    {
        for (var i = 0; i < 25; i++)
        {
            var (player, cian) = Visit("culotte", ARMOR_SCROLL);
            Ask(player, cian);

            for (var level = 1; level <= 4; level++)
            {
                player.LastDialog.Should().NotContain("fail");
                player.Pick("Enchant it");
                First(player)!.Prefix.Should().Be($"+{level}");

                //cian offers the next level right away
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
            var (player, cian) = Visit(itemKey ?? Weapon2, scrollKey, 4);
            Ask(player, cian);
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
                var (player, cian) = Visit("culotte", ARMOR_SCROLL, level);
                Ask(player, cian);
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
    public void CianShouldExplainWhatIsMissing()
    {
        var (player, cian) = Visit(null, null);
        Ask(player, cian);
        player.LastDialog.Should().Contain("first inventory slot");

        //armor of the first circle doesn't have a scroll yet
        (player, cian) = Visit("dobok", ARMOR_SCROLL);
        Ask(player, cian);
        player.LastDialog.Should().Contain("no scroll");

        (player, cian) = Visit("culotte", WEAPON_SCROLL);
        Ask(player, cian);
        player.LastDialog.Should().Contain("Circle 2 Armor Scroll").And.Contain("2,500 gold");

        (player, cian) = Visit("culotte", ARMOR_SCROLL, 16);
        Ask(player, cian);
        player.LastDialog.Should().Contain("can't get any stronger");
        player.Count(ARMOR_SCROLL).Should().Be(10);
    }

    [Test]
    public void NothingShouldBeTakenWithoutEnoughGold()
    {
        var (player, cian) = Visit("culotte", ARMOR_SCROLL, gold: 2_499);
        Ask(player, cian);
        player.Pick("Enchant it");
        player.LastDialog.Should().Contain("enough gold");
        player.Aisling.Gold.Should().Be(2_499);
        player.Count(ARMOR_SCROLL).Should().Be(10);
        First(player)!.DisplayName.Should().Be("Culotte");
    }

    [Test]
    public void NothingShouldBeTakenWhenItemsWereMoved()
    {
        var (player, cian) = Visit("culotte", ARMOR_SCROLL);
        player.Give("earthGarb");
        Ask(player, cian);
        player.Aisling.Inventory.TrySwap(1, 3).Should().BeTrue();
        player.Pick("Enchant it");
        player.LastDialog.Should().Contain("isn't what you showed me");

        //the scroll could be gone as well
        (player, cian) = Visit("culotte", ARMOR_SCROLL, scrolls: 1);
        Ask(player, cian);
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
        player.Events.Should().ContainSingle().Which.Should().Contain("Cian");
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
        var (player, cian) = Visit("culotte", null, level);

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
            player.Click(cian);
            player.Pick("Remove Enchants");
            player.Pick(answer);
        }
    }

    [Test]
    public void CianShouldExplainEnchanting()
    {
        var (player, cian) = Visit(null, null);
        player.Click(cian);
        player.Pick("About Enchanting");
        player.LastDialog.Should().Contain("one level at a time").And.NotContain("+");
        player.Next();
        player.LastDialog.Should().Contain("first inventory slot").And.NotContain("boots");
        player.Next();
        player.LastDialog.Should().Contain("shatter").And.NotContain("%").And.NotContain("everyone");

        //back to the start
        player.Next();
        player.Pick("Enchant Item");
        player.LastDialog.Should().Contain("first inventory slot");
    }

    [Test]
    //circle 3 adds 12 attack a level up to +9, then 24
    [Arguments("stilla", 0, 160)]
    [Arguments("stilla", 1, 172)]
    [Arguments("stilla", 9, 268)]
    [Arguments("stilla", 10, 292)]
    [Arguments("stilla", 16, 436)]
    //circle 2 adds 6, circle 1 adds 3
    [Arguments("masquerade", 9, 126)]
    [Arguments("hatchet", 9, 110)]
    [Arguments("louresSabre", 9, 51)]
    public void WeaponEnchantsShouldAddAttackByCircle(string itemKey, int level, int attack)
    {
        var weapon = World.Get<Chaos.Services.Factories.Abstractions.IItemFactory>().Create(itemKey);

        for (var i = 0; i < level; i++)
            ItemEnchanter.AddLevel(weapon);

        weapon.Modifiers.PhysicalAttack.Should().Be(attack);
    }

    [Test]
    [Arguments("holyDiana", 1, 158)]
    [Arguments("holyDiana", 9, 254)]
    [Arguments("magusDiana", 16, 422)]
    [Arguments("holyKronos", 9, 126)]
    public void MagicWeaponEnchantsShouldAddMagicAttack(string itemKey, int level, int magicAttack)
    {
        var weapon = World.Get<Chaos.Services.Factories.Abstractions.IItemFactory>().Create(itemKey);

        for (var i = 0; i < level; i++)
            ItemEnchanter.AddLevel(weapon);

        weapon.Modifiers.MagicAttack.Should().Be(magicAttack);
        weapon.Modifiers.PhysicalAttack.Should().Be(0);

        //a staff enchanted before this rule gets it too, because the levels are added again when it is loaded
        var mapper = World.Get<ITypeMapper>();
        var loaded = mapper.Map<Item>(mapper.Map<ItemSchema>(weapon));
        loaded.Modifiers.MagicAttack.Should().Be(magicAttack);
        loaded.Modifiers.PhysicalAttack.Should().Be(0);
    }
}
