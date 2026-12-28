#region
using System.Text;
using System.Text.Json;
using Chaos.Collections.Common;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Devlin in Mileth teaches priests and Bishops up to level 21, Narve in Piet the level 41 spells and Bertil in Suomi
///     the level 71 ones. Mioas in Suomi Tavern teaches Bards their songs
/// </summary>
[NotInParallel]
public sealed class PriestTrainerTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static TestPlayer CreatePlayer(BaseClass baseClass, int level)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, baseClass);
        player.Aisling.UserStatSheet.AddBonus(new Attributes { Str = 100, Int = 100, Wis = 100, Con = 100, Dex = 100 });
        player.Aisling.TryGiveGold(1_000_000);

        return player;
    }

    //the spells a trainer offers to a player
    private static List<string> Offers(TestPlayer player, string trainer)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, trainer));
        player.Pick(trainer == "mioas" ? "Learn a song" : "Learn Spell");

        return player.Aisling
                     .ActiveDialog
                     .Get()!
                     .Spells
                     .Select(spell => spell.Template.TemplateKey)
                     .ToList();
    }

    [Test]
    [Arguments(BaseClass.Bishop, "devlin", "luth_ioc_1")]
    [Arguments(BaseClass.Bishop, "narve", "ao_mor_cradh mor_ioc solas")]
    public void Trainers_ShouldOfferPriestSpells_AndTheSpellsOfThePlayersPath(BaseClass path, string trainer, string pathSpells)
    {
        var priestSpells = Offers(CreatePlayer(BaseClass.Priest, 41), trainer);

        priestSpells.Should().Contain(trainer == "narve" ? "ao_suain" : "ioc");
        priestSpells.Should().NotContain(pathSpells.Split(' '));

        Offers(CreatePlayer(path, 41), trainer).Should().BeEquivalentTo(priestSpells.Concat(pathSpells.Split(' ')));
        Offers(CreatePlayer(BaseClass.Wizard, 41), trainer).Should().BeSubsetOf(["meas"]);
    }

    [Test]
    [Arguments("devlin", 21)]
    [Arguments("narve", 41)]
    public void Trainers_ShouldTeachTheirLevels(string trainer, int highest)
    {
        var levels = World.CreateNpc(World.CreateMap(), trainer)
                          .SpellsToTeach
                          .Select(spell => spell.Template.Level)
                          .ToList();

        levels.Max().Should().Be(highest);

        if (trainer == "narve")
            levels.Should().OnlyContain(level => level == 41);
    }

    [Test]
    [Arguments(BaseClass.Bard, "mioas", "oran_cruinn", 11)]
    [Arguments(BaseClass.Bard, "mioas", "oran_luth_1", 71)]
    [Arguments(BaseClass.Bishop, "narve", "mor_ioc", 41)]
    [Arguments(BaseClass.Bishop, "bertil", "ard_ioc", 71)]
    public void Learning_ShouldNeedTheLevel_AndCostGold(BaseClass path, string trainer, string spellKey, int level)
    {
        Learn(CreatePlayer(path, level - 1), trainer, spellKey).Should().Be(0);

        var player = CreatePlayer(path, level);
        var spell = World.CreateNpc(player.Aisling.MapInstance, trainer).SpellsToTeach.First(s => s.Template.TemplateKey == spellKey);
        var price = spell.Template.LearningRequirements!.RequiredGold!.Value;

        Learn(player, trainer, spellKey).Should().Be(price);
        player.Aisling.SpellBook.ContainsByTemplateKey(spellKey).Should().BeTrue();
        spell.Template.Description.Should().Contain($"Gold required: {price}");
    }

    //returns the gold it cost
    private static int Learn(TestPlayer player, string trainer, string spellKey)
    {
        var before = player.Aisling.Gold;
        Offers(player, trainer).Should().Contain(spellKey);
        var dialog = player.Aisling.ActiveDialog.Get()!;
        var name = dialog.Spells.First(spell => spell.Template.TemplateKey == spellKey).Template.Name;
        //as the server does when a player picks a spell from the list
        dialog.MenuArgs = new ArgumentCollection(dialog.MenuArgs.Append(name));
        player.Next();
        player.LastDialog.Should().Contain("Do you wish to learn this spell?");
        player.Pick("Yes");

        return before - player.Aisling.Gold;
    }

    [Test]
    public void Mioas_ShouldOnlyTeachBards_AndKnowEverySong()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates", "Spells", "songs");
        var songs = Directory.GetFiles(folder, "*.json").Select(Path.GetFileNameWithoutExtension);
        Offers(CreatePlayer(BaseClass.Bard, 99), "mioas").Should().BeEquivalentTo(songs);

        foreach (var other in (BaseClass[])[BaseClass.Priest, BaseClass.Bishop, BaseClass.Warrior])
        {
            var player = CreatePlayer(other, 99);
            player.Click(World.CreateNpc(player.Aisling.MapInstance, "mioas"));
            player.LastDialog.Should().NotContain("a song>");
        }

        //the other trainers have no songs, not even for a Bard
        foreach (var trainer in (string[])["devlin", "narve"])
            Offers(CreatePlayer(BaseClass.Bard, 99), trainer).Should().NotContain(songs);
    }

    /// <summary>
    ///     Every skill and spell of an advanced class costs 25,000 at level 11, 100,000 at 41, 250,000 at 71 and
    ///     500,000 at 97, when circle 5 starts
    /// </summary>
    [Test]
    public void AdvancedSkillsAndSpells_ShouldHaveTheSamePrices()
    {
        string[] basic = ["peasant", "warrior", "rogue", "wizard", "priest", "monk", "diacht"];
        var checkedPrices = 0;

        foreach (var folder in (string[])["Skills", "Spells"])
            foreach (var path in Directory.GetFiles(
                         Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates", folder),
                         "*.json",
                         SearchOption.AllDirectories))
            {
                using var json = JsonDocument.Parse(File.ReadAllText(path));
                var root = json.RootElement;

                if (!root.TryGetProperty("level", out var levelProperty)
                    || !root.TryGetProperty("class", out var classProperty)
                    || (classProperty.ValueKind != JsonValueKind.String))
                    continue;

                var level = levelProperty.GetInt32();
                level.Should().BeLessThanOrEqualTo(97, path);

                if (basic.Contains(classProperty.GetString()!.ToLower()) || level is not (11 or 41 or 71 or 97))
                    continue;

                var price = level switch { 11 => 25_000, 41 => 100_000, 71 => 250_000, _ => 500_000 };
                root.GetProperty("learningRequirements").GetProperty("requiredGold").GetInt32().Should().Be(price, path);

                var description = root.TryGetProperty("description", out var text) ? text.GetString()! : string.Empty;

                if (description.Contains("Gold required"))
                    description.Should().Contain($"Gold required: {price}", path);

                checkedPrices++;
            }

        checkedPrices.Should().BeGreaterThan(75);
    }

    [Test]
    [Arguments("ard_sal", 71)]
    [Arguments("ard_srad", 71)]
    [Arguments("ard_athar", 71)]
    [Arguments("ard_creag", 71)]
    [Arguments("ard_creag_lamh", 97)]
    public void ArdElementalSpells_ShouldComeLate(string spellKey, int level)
        => World.Get<ISpellFactory>().Create(spellKey).Template.Level.Should().Be(level);

    [Test]
    public void EveryBishopAndBardSpell_ShouldHaveATrainer()
    {
        var map = World.CreateMap();

        var taught = ((string[])["devlin", "narve", "bertil", "mioas"]).SelectMany(npc => World.CreateNpc(map, npc).SpellsToTeach)
                                                                       .Select(spell => spell.Template.TemplateKey)
                                                                       .ToList();

        taught.Should().OnlyHaveUniqueItems();

        var spells = Directory.GetFiles(
                                  Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates", "Spells"),
                                  "*.json",
                                  SearchOption.AllDirectories)
                              .Select(path => World.Get<ISpellFactory>().Create(Path.GetFileNameWithoutExtension(path)).Template)
                              .Where(template => template.Class is BaseClass.Bishop or BaseClass.Bard)
                              .Select(template => template.TemplateKey)
                              .ToList();

        spells.Should().HaveCountGreaterThan(20);
        taught.Should().Contain(spells);

        Offers(CreatePlayer(BaseClass.Bishop, 71), "bertil").Should().HaveCount(4);
        Offers(CreatePlayer(BaseClass.Bard, 71), "bertil").Should().BeEmpty();
    }

    [Test]
    public void NarvesRoom_ShouldBeInPietVillage()
    {
        var player = CreatePlayer(BaseClass.Priest, 41);

        player.WalkOn("pietVillage", 29, 55);
        player.WaitForMap("pietWhiteMagicMaster");

        player.Aisling
              .MapInstance
              .GetEntities<Merchant>()
              .Should()
              .ContainSingle(merchant => merchant.Template.TemplateKey == "narve");

        player.WalkOn("pietWhiteMagicMaster", 14, 7);
        player.WaitForMap("pietVillage");
        (player.Aisling.X, player.Aisling.Y).Should().Be((30, 55));
    }
}
