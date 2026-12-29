#region
using System.Text;
using Chaos.Collections;
using Chaos.Collections.Common;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.Herbalism;
using Chaos.Scripting.ReactorTileScripts;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
using Point = Chaos.Geometry.Point;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Making remedies from plants. Bertil in Suomi teaches Herbal Lore and sells the Cloth Glove
/// </summary>
[NotInParallel]
public sealed class HerbalismTests
{
    private static readonly (string Map, int X, int Y, string Plant)[] Plants =
    [
        ("enchantedGarden", 81, 28, "hydele"), ("enchantedGarden", 36, 38, "hydele"), ("enchantedGarden", 50, 52, "hydele"),
        ("enchantedGarden", 78, 14, "betony"), ("enchantedGarden", 53, 8, "betony"), ("enchantedGarden", 31, 75, "betony"),
        ("enchantedGarden", 64, 9, "personaca"), ("enchantedGarden", 27, 51, "personaca"), ("enchantedGarden", 96, 45, "personaca"),
        ("suomiVillage", 44, 65, "hemloch"), ("suomiVillage", 90, 32, "hemloch"), ("undineVillage", 45, 81, "ancusa"),
        ("undineVillage", 84, 7, "ancusa"), ("milethVillage", 52, 70, "fifleaf"), ("milethVillage", 56, 70, "fifleaf"),
        ("abelPort", 8, 53, "fifleaf")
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

    private static MapInstance GetMap(string key) => World.Get<ISimpleCache>().Get<MapInstance>(key);

    private static TestPlayer CreatePlayerAt(string map, int x, int y, BaseClass baseClass = BaseClass.Priest, int level = 30)
    {
        var player = World.CreatePlayer(GetMap(map), level, baseClass);
        player.Aisling.SetLocation(new Point(x, y));
        player.Aisling.UserStatSheet.AddBonus(new Attributes { Str = 50, Int = 50, Wis = 50, Con = 50, Dex = 50, MaximumHp = 5000 });
        player.Aisling.UserStatSheet.SetHp(1000);
        player.Aisling.UserStatSheet.SetMaxWeight(100);

        return player;
    }

    private static TestPlayer CreateHerbalistAt(string map, int x, int y)
    {
        var player = CreatePlayerAt(map, x, y);
        player.Aisling.SkillBook.TryAddToNextSlot(World.Get<ISkillFactory>().Create("herbal_lore_priest"));

        return player;
    }

    private static void WearGlove(TestPlayer player)
    {
        player.Give("clothGlove");
        player.Aisling.Equip(EquipmentType.Gauntlet, player.Aisling.Inventory["Cloth Glove"]!);
        HerbalismRules.WearsGlove(player.Aisling).Should().BeTrue();
    }

    private static void Use(TestPlayer player, string itemName)
    {
        var item = player.Aisling.Inventory[itemName]!;
        item.Script.OnUse(player.Aisling);
    }

    [Test]
    [Arguments(BaseClass.Monk, 1)]
    [Arguments(BaseClass.Priest, 8)]
    [Arguments(BaseClass.Wizard, 20)]
    [Arguments(BaseClass.Druid, 11)]
    public void Bertil_ShouldTeachHerbalLore_AndSellTheGlove(BaseClass baseClass, int level)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, baseClass);
        player.Aisling.UserStatSheet.AddBonus(new Attributes { Str = 50, Int = 50, Wis = 50, Con = 50, Dex = 50 });
        player.Aisling.TryGiveGold(25_250);
        player.Give("wine");
        player.Give("rawWax");
        var bertil = World.CreateNpc(player.Aisling.MapInstance, "bertil");
        bertil.ItemsForSale.Should().ContainSingle(item => item.Template.TemplateKey == "clothGlove" && item.Template.BuyCost == 250);

        player.Click(bertil);
        player.LastDialog.Should().Contain("<Buy>");
        player.Pick("Learn Skill");
        var dialog = player.Aisling.ActiveDialog.Get()!;
        dialog.Skills.Should().ContainSingle(skill => skill.Template.Name == HerbalismRules.SKILL_NAME);

        dialog.MenuArgs = new ArgumentCollection(dialog.MenuArgs.Append(HerbalismRules.SKILL_NAME));
        player.Next();
        player.Pick("Yes");

        HerbalismRules.KnowsHerbalLore(player.Aisling).Should().BeTrue(player.LastDialog);
        player.Aisling.Gold.Should().Be(250);
        player.Count("wine").Should().Be(0);
        player.Count("rawWax").Should().Be(0);
    }

    [Test]
    public void Bertil_ShouldNotTeachWarriors()
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Warrior);
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "bertil"));
        player.Pick("Learn Skill");
        player.Aisling.ActiveDialog.Get()!.Skills.Should().BeEmpty();
    }

    [Test]
    public void EveryPlant_ShouldBeOnATileThatPlayersCanWalkOn()
    {
        foreach (var (mapKey, x, y, plant) in Plants)
        {
            var map = GetMap(mapKey);
            var point = new Point(x, y);

            map.IsWall(point).Should().BeFalse($"{plant} at {mapKey} {point}");

            var reactor = map.GetDistinctReactorsAtPoint(point).Should().ContainSingle($"{plant} at {mapKey} {point}").Subject;
            ((HerbPlantScript)((IEnumerable<object>)reactor.Script).Single(script => script is HerbPlantScript)).Plant.Key.Should().Be(plant);
        }

        Plants.Select(plant => plant.Plant).Distinct().Should().BeEquivalentTo(HerbPlant.All.Select(plant => plant.Key));
    }

    [Test]
    public void EveryRemedy_ShouldBeMade_AndUseUpTheIngredient()
    {
        foreach (var (map, x, y, key) in Plants)
        {
            var plant = HerbPlant.Get(key);
            TestPlayer player;
            var attempts = 0;

            //a new player every time, because the plant has to grow back for whoever used it
            do
            {
                attempts++;
                player = CreateHerbalistAt(map, x, y);
                WearGlove(player);
                player.Give(plant.Ingredient);
                player.WalkOn(map, x, y);
                player.LastDialog.Should().Contain(plant.Description);
                player.Pick(plant.Ingredient == "wine" ? "Use 1 Wine" : "Use 1 Raw Wax");
                player.Count(plant.Ingredient).Should().Be(0);
                player.Aisling.MapInstance.RemoveEntity(player.Aisling);
            } while ((player.Count(plant.Remedy) == 0) && (attempts < 200));

            player.Count(plant.Remedy).Should().Be(1, $"{key} after {attempts} attempts");
            player.LastDialog.Should().Contain("You made ");
            player.Aisling.SkillBook[HerbalismRules.SKILL_NAME]!.Level.Should().Be(1);
        }
    }

    [Test]
    public void Remedy_ShouldGoToTheBank_WhenThePlayerCannotCarryIt()
    {
        var player = CreateHerbalistAt("milethVillage", 56, 70);
        player.Aisling.UserStatSheet.SetMaxWeight(0);
        player.Aisling.SkillBook[HerbalismRules.SKILL_NAME]!.Level = 100;
        var made = 0;

        for (var i = 0; i < 100; i++)
        {
            player.Give("wine");

            //a different tile every time, so the plant doesn't have to grow back
            player.Aisling.SetLocation(new Point(i % 100, 0));

            if (HerbalismRules.TryMakeRemedy(player.Aisling, HerbPlant.Get("fifleaf"), World.Get<IItemFactory>()) is not null)
                made++;
        }

        //80%, with room for bad luck
        made.Should().BeInRange(60, 97);
        player.Count("fifleafDeum").Should().Be(0);
        player.Aisling.Bank.Single(item => item.Template.TemplateKey == "fifleafDeum").Count.Should().Be(made);
        player.Aisling.Legend.ContainsKey(HerbalismRules.LEGEND_KEY).Should().BeTrue();
    }

    [Test]
    public void Plant_ShouldOnlyShowItselfToHerbalists()
    {
        var player = CreatePlayerAt("milethVillage", 56, 70);
        player.WalkOn("milethVillage", 56, 70);
        player.Dialogs.Should().BeEmpty();
    }

    [Test]
    public void Plant_ShouldSayWhatIsMissing_AndNotBeUsedUpByThat()
    {
        var player = CreateHerbalistAt("milethVillage", 56, 70);
        player.WalkOn("milethVillage", 56, 70);
        player.LastDialog.Should().Contain("Cloth Glove").And.NotContain("<Use 1");

        WearGlove(player);
        player.WalkOn("milethVillage", 56, 70);
        player.LastDialog.Should().Contain("You need 1 Wine").And.NotContain("<Use 1");
        HerbalismRules.HasRegrown(player.Aisling).Should().BeTrue();
    }

    [Test]
    public void Plant_ShouldNeedTimeToGrowBack_WhileOthersAreFree()
    {
        var player = CreateHerbalistAt("milethVillage", 56, 70);
        WearGlove(player);
        player.Give("wine", 5);
        player.WalkOn("milethVillage", 56, 70);
        player.Pick("Use 1 Wine");
        var dialogs = player.Dialogs.Count;

        player.WalkOn("milethVillage", 56, 70);
        player.Dialogs.Should().HaveCount(dialogs);
        player.Events.Should().Contain("This plant needs time to grow back.");
        player.Count("wine").Should().Be(4);

        player.Aisling.SetLocation(new Point(52, 70));
        player.WalkOn("milethVillage", 52, 70);
        player.LastDialog.Should().Contain("<Use 1 Wine>");
    }

    [Test]
    public void WalkingAway_ShouldCloseTheWindow()
    {
        var player = CreateHerbalistAt("milethVillage", 56, 70);
        WearGlove(player);
        player.Give("wine");
        player.WalkOn("milethVillage", 56, 70);
        player.Aisling.SetLocation(new Point(56, 73));
        player.Pick("Use 1 Wine");
        player.Count("wine").Should().Be(1);
    }

    [Test]
    public void SuccessChance_ShouldRiseWithTheSkillAndAnAssistant()
    {
        var player = CreateHerbalistAt("milethVillage", 56, 70);
        var fifleaf = HerbPlant.Get("fifleaf");
        HerbalismRules.GetSuccessChance(player.Aisling, fifleaf).Should().Be(50);
        HerbalismRules.GetSuccessChance(player.Aisling, HerbPlant.Get("hydele")).Should().Be(30);

        var friend = CreatePlayerAt("milethVillage", 57, 70);
        World.CreateGroup(player, friend);
        HerbalismRules.GetSuccessChance(player.Aisling, fifleaf).Should().Be(65);

        friend.Aisling.SetLocation(new Point(60, 70));
        HerbalismRules.GetSuccessChance(player.Aisling, fifleaf).Should().Be(50);

        player.Aisling.SkillBook[HerbalismRules.SKILL_NAME]!.Level = 100;
        HerbalismRules.GetSuccessChance(player.Aisling, fifleaf).Should().Be(80);
    }

    [Test]
    public void HealingRemedies_ShouldChangeHealth()
    {
        var player = CreatePlayerAt("milethVillage", 60, 70);
        var sheet = player.Aisling.UserStatSheet;
        sheet.SetHp(100);

        player.Give("fifleafDeum");
        Use(player, "fifleaf deum");
        sheet.CurrentHp.Should().Be(500);

        player.Give("hydeleDeum", 2);
        Use(player, "hydele deum");
        sheet.CurrentHp.Should().Be((int)sheet.EffectiveMaximumHp);

        player.Give("hemlochDeum");
        Use(player, "hemloch deum");
        sheet.CurrentHp.Should().Be(1);

        //only once a minute
        Use(player, "hydele deum");
        sheet.CurrentHp.Should().Be(1);
        player.Count("hydeleDeum").Should().Be(1);
        player.Count("fifleafDeum").Should().Be(0);
        player.Count("hemlochDeum").Should().Be(0);
    }

    [Test]
    public void Betony_ShouldGiveTheArmachdBuff_WithoutAddingUp()
    {
        var player = CreatePlayerAt("milethVillage", 60, 70);
        var sheet = player.Aisling.UserStatSheet;
        sheet.AddBonus(new Attributes { MaximumMp = 1000 });
        sheet.SetMp(1000);
        var ac = sheet.EffectiveAc;
        World.Get<ISpellFactory>().Create("armachd").Use(new SpellContext(player.Aisling, player.Aisling));
        var acWithArmachd = sheet.EffectiveAc;
        acWithArmachd.Should().BeLessThan(ac);

        //drinking it on top of the spell only starts the time over
        player.Give("betonyDeum", 2);
        Use(player, "betony deum");
        sheet.EffectiveAc.Should().Be(acWithArmachd);
        player.Aisling.Effects.Should().ContainSingle();

        player.Aisling.Effects.Dispel("beag armor");
        sheet.EffectiveAc.Should().Be(ac);

        Use(player, "betony deum");
        sheet.EffectiveAc.Should().Be(acWithArmachd);
        player.Count("betonyDeum").Should().Be(0);
    }

    [Test]
    [Arguments("poison")]
    [Arguments("beagPuinsein")]
    [Arguments("puinsein")]
    [Arguments("morPuinsein")]
    public void Personaca_ShouldCureEveryPoison(string poison)
    {
        var player = CreatePlayerAt("milethVillage", 60, 70);
        var effect = World.Get<IEffectFactory>().Create(poison);
        player.Aisling.Effects.Apply(player.Aisling, effect);
        player.Aisling.Effects.Contains(effect.Name).Should().BeTrue();

        player.Give("personacaDeum");
        Use(player, "personaca deum");
        player.Aisling.Effects.Contains(effect.Name).Should().BeFalse();
        player.Count("personacaDeum").Should().Be(0);
    }

    [Test]
    public void AncusaCeir_ShouldBeAFireBelt_ThatWearsOutQuickly()
    {
        var player = CreatePlayerAt("milethVillage", 60, 70, level: 1);
        player.Give("ancusaCeir");
        var belt = player.Aisling.Inventory["ancusa ceir"]!;
        player.Aisling.Equip(EquipmentType.Belt, belt);
        player.Aisling.Equipment[EquipmentSlot.Belt].Should().Be(belt);
        belt.Script.OnEquipped(player.Aisling);
        player.Aisling.StatSheet.DefenseElement.Should().Be(Element.Fire);
        belt.CurrentDurability.Should().Be(500);
    }
}
