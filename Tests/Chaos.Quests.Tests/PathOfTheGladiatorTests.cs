#region
using Chaos.DarkAges.Definitions;
using Chaos.Geometry;
using Chaos.Models.World;
using Chaos.Scripting.FunctionalScripts.ApplyDamage;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming a Gladiator: Neal sends a warrior to Colan, who wants 20 Mimics killed with a broken blade, and Aoife makes
///     the change for Colan's letter
/// </summary>
[NotInParallel]
public sealed class PathOfTheGladiatorTests
{
    private const string QUEST = "pathOfTheGladiator";
    private const string BLADE = "brokenBlade";
    private const string LETTER = "warriorLetterOfRecommendation";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player)
        => World.Get<QuestService>()
                .GetStage(player.Aisling, QUEST);

    private static TestPlayer CreateWarrior(Chaos.Collections.MapInstance map)
    {
        var player = World.CreatePlayer(map, 50);
        player.Aisling.UserStatSheet.SetMaxWeight(200);

        return player;
    }

    private static void AskNeal(TestPlayer player, Merchant neal)
    {
        player.Click(neal);
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.LastDialog.Should().Contain("<I want to become a Champion>").And.Contain("<I want to become a Gladiator>");
        player.Pick("I want to become a Gladiator");
        player.Pick("I will prove myself");
    }

    //a warrior with the blade in hand
    private static (TestPlayer Player, Merchant Colan) StartHunt()
    {
        var map = World.CreateMap();
        var player = CreateWarrior(map);
        var colan = World.CreateNpc(map, "colan");
        AskNeal(player, World.CreateNpc(map, "neal"));
        player.Click(colan);
        player.Pick("Path of the Gladiator");
        player.Next(2);
        StageOf(player).Should().Be("slayMimics");
        Equip(player, BLADE);

        return (player, colan);
    }

    private static void Equip(TestPlayer player, string itemKey)
    {
        if (player.Count(itemKey) == 0)
            player.Give(itemKey);

        player.Aisling.Inventory.TryGetRemoveByTemplateKey(itemKey, out var item).Should().BeTrue();
        player.Aisling.Equipment.TryEquip(EquipmentType.Weapon, item!, out var returned).Should().BeTrue();

        if (returned is not null)
            player.Aisling.Inventory.TryAddToNextSlot(returned);

        player.Aisling.Equipment[EquipmentSlot.Weapon]!.Template.TemplateKey.Should().Be(itemKey);
    }

    private static Monster CreateMimic(TestPlayer player)
    {
        var map = player.Aisling.MapInstance;
        var mimic = World.Get<IMonsterFactory>().Create("crypt9Mimic", map, new Point(12, 10));
        map.SimpleAdd(mimic);

        return mimic;
    }

    private static void Hit(TestPlayer player, Monster mimic, bool kill = false)
        => ApplyAttackDamageScript.Create()
                                  .ApplyDamage(player.Aisling, mimic, mimic.Script, kill ? 10_000_000 : 100);

    private static int Kills(TestPlayer player)
        => player.Aisling.Trackers.Counters.TryGetValue($"quest.{QUEST}.slayMimics.Mimic", out var kills) ? kills : 0;

    [Test]
    public void TheWholeQuest_ShouldMakeAWarriorAGladiator()
    {
        (var player, var colan) = StartHunt();
        var map = player.Aisling.MapInstance;
        var neal = World.CreateNpc(map, "neal");
        var aoife = World.CreateNpc(map, "aoife");

        //neal knows about it, and doesn't offer the same path twice
        player.Click(neal);
        player.LastDialog.Should().Contain("<Path of the Gladiator>");
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.LastDialog.Should().Contain("Champion").And.NotContain("Gladiator");

        for (var i = 1; i <= 20; i++)
        {
            Kills(player).Should().Be(i - 1);
            Hit(player, CreateMimic(player), true);
        }

        StageOf(player).Should().Be("returnToColan");

        //the blade is taken back even while it is worn
        player.Click(colan);
        player.Pick("Path of the Gladiator");
        player.Next();
        player.Aisling.Equipment[EquipmentSlot.Weapon].Should().BeNull();
        player.Count(BLADE).Should().Be(0);
        player.Count(LETTER).Should().Be(1);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Warrior);

        player.Click(aoife);
        player.Pick("Path of the Gladiator");
        player.Next();
        player.Pick("Not yet");
        player.Count(LETTER).Should().Be(1);

        player.Click(aoife);
        player.Pick("Path of the Gladiator");
        player.Next();
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Gladiator");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Gladiator);
        player.Aisling.UserStatSheet.Level.Should().Be(1);

        player.Click(neal);
        player.LastDialog.Should().NotContain("dedicate myself").And.NotContain("Path of the Gladiator");
    }

    [Test]
    public void AnotherWeapon_ShouldSpoilOnlyThatMimic()
    {
        (var player, _) = StartHunt();
        var spoiled = CreateMimic(player);
        Equip(player, "stilla");
        Hit(player, spoiled);
        Equip(player, BLADE);
        Hit(player, spoiled, true);
        Kills(player).Should().Be(0);
        player.Events.Should().Contain("That didn't count. Use only the Broken Blade");

        //finishing it with something else doesn't count either
        var mimic = CreateMimic(player);
        Hit(player, mimic);
        Equip(player, "stilla");
        Hit(player, mimic, true);
        Kills(player).Should().Be(0);

        //nor do bare hands
        player.Aisling.Equipment.RemoveByTemplateKey("stilla");
        Hit(player, CreateMimic(player), true);
        Kills(player).Should().Be(0);

        Equip(player, BLADE);
        Hit(player, CreateMimic(player), true);
        Kills(player).Should().Be(1);
    }

    [Test]
    public void DamageOverTime_ShouldCountForTheWeaponInHand()
    {
        (var player, _) = StartHunt();
        var mimic = CreateMimic(player);

        ApplyNonAttackDamageScript.Create()
                                  .ApplyDamage(player.Aisling, mimic, mimic.Script, 10_000_000);
        Kills(player).Should().Be(1);

        Equip(player, "stilla");
        mimic = CreateMimic(player);

        ApplyNonAttackDamageScript.Create()
                                  .ApplyDamage(player.Aisling, mimic, mimic.Script, 10_000_000);
        Kills(player).Should().Be(1);
    }

    [Test]
    public void Friends_ShouldBeAbleToHelp_ButNotLandTheKillingBlow()
    {
        (var player, _) = StartHunt();
        var friend = CreateWarrior(player.Aisling.MapInstance);
        World.CreateGroup(player, friend);
        Equip(friend, "stilla");

        //the friend does nearly all of the damage
        var mimic = CreateMimic(player);
        mimic.StatSheet.SetHp(1_000_000);
        ApplyAttackDamageScript.Create().ApplyDamage(friend.Aisling, mimic, mimic.Script, 1000);
        mimic.StatSheet.SetHp(1);
        Hit(player, mimic);
        mimic.IsAlive.Should().BeFalse();
        Kills(player).Should().Be(1);
        Kills(friend).Should().Be(0);

        mimic = CreateMimic(player);
        Hit(player, mimic);
        Hit(friend, mimic, true);
        Kills(player).Should().Be(1);
    }

    [Test]
    public void Colan_ShouldReplaceALostBladeAndLetter_ButGiveNoSpares()
    {
        (var player, var colan) = StartHunt();

        //still worn, and then still in the bank
        Ask();
        player.Count(BLADE).Should().Be(0);
        player.Aisling.BankAllEquipment();
        Ask();
        player.Count(BLADE).Should().Be(0);

        player.Aisling.Bank.TryWithdraw("Broken Blade", 1, out _).Should().BeTrue();
        Ask();
        player.Count(BLADE).Should().Be(1);

        Equip(player, BLADE);

        for (var i = 0; i < 20; i++)
            Hit(player, CreateMimic(player), true);

        Ask();
        player.Next();
        player.Count(LETTER).Should().Be(1);
        Ask();
        player.Count(LETTER).Should().Be(1);
        player.Drop(LETTER, 1);
        Ask();
        player.Count(LETTER).Should().Be(1);

        return;

        void Ask()
        {
            player.Click(colan);
            player.Pick("Path of the Gladiator");
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void ChangingYourMind_ShouldStartThePathOfTheChampionInstead(bool isBladeInBank)
    {
        (var player, var colan) = StartHunt();
        var neal = World.CreateNpc(player.Aisling.MapInstance, "neal");
        Hit(player, CreateMimic(player), true);
        Kills(player).Should().Be(1);

        if (isBladeInBank)
            player.Aisling.BankAllEquipment();

        player.Click(neal);
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick("I want to become a Champion");
        StageOf(player).Should().Be("slayMimics");
        player.Pick("I will not step aside");

        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Warrior);
        World.Get<QuestService>().GetStage(player.Aisling, "pathOfTheChampion").Should().Be("findThibault");
        StageOf(player).Should().Be(Quest.NOT_STARTED);
        Kills(player).Should().Be(0);
        player.Count(BLADE).Should().Be(0);
        player.Aisling.Equipment.ContainsByTemplateKey(BLADE).Should().BeFalse();
        player.Aisling.Bank.Contains("Broken Blade").Should().BeFalse();

        player.Click(colan);
        player.LastDialog.Should().NotContain("Path of the Gladiator");
    }

    [Test]
    [Arguments("Gladiator", "live for damage")]
    [Arguments("Champion", "protect your group")]
    public void Neal_ShouldExplainBothPaths_AndGoBackToTheChoice(string path, string expected)
    {
        var map = World.CreateMap();
        var player = CreateWarrior(map);
        player.Click(World.CreateNpc(map, "neal"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick($"Tell me more about the {path}");
        player.LastDialog.Should().Contain(expected);
        player.Next();
        player.LastDialog.Should().Contain("<I have made my decision>");
    }

    [Test]
    [Arguments(49, BaseClass.Warrior)]
    [Arguments(50, BaseClass.Monk)]
    [Arguments(50, BaseClass.Champion)]
    public void OthersShouldNotBeOfferedThePath(int level, BaseClass baseClass)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level, baseClass);
        player.Click(World.CreateNpc(map, "neal"));
        player.LastDialog.Should().NotContain("dedicate myself").And.NotContain("Gladiator");
    }
}
