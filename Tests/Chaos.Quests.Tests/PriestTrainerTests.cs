#region
using Chaos.Formulae;
using System.Text.RegularExpressions;
using Chaos.Models.World.Abstractions;
using Chaos.Geometry;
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
    [Arguments(BaseClass.Bishop, "devlin", "luth_ioc_1 beag_deo_searg")]
    [Arguments(BaseClass.Bishop, "narve", "ao_mor_cradh mor_ioc solas deo_searg athbheatha")]
    public void Trainers_ShouldOfferPriestSpells_AndTheSpellsOfThePlayersPath(BaseClass path, string trainer, string pathSpells)
    {
        var priestSpells = Offers(CreatePlayer(BaseClass.Priest, 41), trainer);

        priestSpells.Should().Contain(trainer == "narve" ? "ao_suain" : "ioc");
        priestSpells.Should().NotContain(pathSpells.Split(' '));

        Offers(CreatePlayer(path, 41), trainer).Should().BeEquivalentTo(priestSpells.Concat(pathSpells.Split(' ')));
        Offers(CreatePlayer(BaseClass.Wizard, 41), trainer).Should().BeSubsetOf(["meas"]);
    }

    [Test]
    [Arguments("devlin", 11)]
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

    private static Aisling CreateCaster(BaseClass path)
    {
        var caster = CreatePlayer(path, 99).Aisling;
        caster.UserStatSheet.AddBonus(new Attributes { MaximumHp = 1000, MaximumMp = 5000, Wis = 60 });
        caster.UserStatSheet.SetHp(1000);

        return caster;
    }

    private static void Cast(Aisling caster, string spellKey, Creature target)
    {
        caster.UserStatSheet.SetMp(5000);
        World.Get<ISpellFactory>().Create(spellKey).Use(new SpellContext(caster, target));
    }

    private static Monster CreateMonster(Aisling near)
    {
        var monster = World.Get<IMonsterFactory>().Create("common_rat", near.MapInstance, new Point(near.X + 2, near.Y));
        monster.StatSheet.AddBonus(new Attributes { MaximumHp = 100_000 });
        monster.StatSheet.SetHp(100_000);
        near.MapInstance.SimpleAdd(monster);

        return monster;
    }

    [Test]
    public void Priests_ShouldLearnTheWayHome()
        => Learn(CreatePlayer(BaseClass.Priest, 41), "narve", "priest_dachaidh").Should().BePositive();

    [Test]
    public void LightSpells_ShouldHurt_AndDeoSeargMore()
    {
        var bishop = CreateCaster(BaseClass.Bishop);

        int Damage(string spellKey)
        {
            var monster = CreateMonster(bishop);

            //monsters sometimes resist
            for (var i = 0; (i < 50) && (monster.StatSheet.CurrentHp == 100_000); i++)
                Cast(bishop, spellKey, monster);

            return 100_000 - monster.StatSheet.CurrentHp;
        }

        var weak = Damage("beag_deo_searg");
        weak.Should().BePositive();
        Damage("deo_searg").Should().BeGreaterThan(weak);
    }

    [Test]
    [Arguments(Element.Holy, Element.Fire, 1000, 1000)]
    [Arguments(Element.Holy, Element.Water, 1000, 1000)]
    [Arguments(Element.Holy, Element.Wind, 1000, 1000)]
    [Arguments(Element.Holy, Element.Earth, 1000, 1000)]
    [Arguments(Element.Holy, Element.Darkness, 1480, 1880)]
    [Arguments(Element.Fire, Element.Earth, 1000, 1000)]
    [Arguments(Element.Fire, Element.Wind, 1330, 1730)]
    [Arguments(Element.Fire, Element.Water, 830, 430)]
    public void MorFasNadur_ShouldLeaveEvenElementsAlone(Element attack, Element defense, int normal, int cursed)
    {
        var bishop = CreateCaster(BaseClass.Bishop);
        var monster = CreateMonster(bishop);
        monster.StatSheet.AddBonus(new Attributes { Ac = -monster.StatSheet.EffectiveAc });
        monster.StatSheet.SetDefenseElement(defense);

        Damage().Should().Be(normal);
        monster.Effects.Apply(bishop, World.Get<IEffectFactory>().Create("morFasNadur"));
        Damage().Should().Be(cursed);

        return;

        int Damage() => DamageFormulae.Default.Calculate(bishop, monster, null!, 1000, attack);
    }

    [Test]
    public void Athbheatha_ShouldReviveADyingPlayer()
    {
        var bishop = CreateCaster(BaseClass.Bishop);
        var dying = World.CreatePlayer(bishop.MapInstance).Aisling;
        dying.UserStatSheet.AddBonus(new Attributes { MaximumHp = 1000 });
        dying.Effects.Apply(dying, World.Get<IEffectFactory>().Create("skulled"));
        dying.Effects.Contains("Skulled").Should().BeTrue();

        Cast(bishop, "athbheatha", dying);
        dying.Effects.Contains("Skulled").Should().BeFalse();
        dying.IsAlive.Should().BeTrue();
    }

    [Test]
    public void SongOfCurse_ShouldDoTheSameAsCradh()
    {
        var bard = CreateCaster(BaseClass.Bard);
        var monster = CreateMonster(bard);
        monster.StatSheet.AddBonus(new Attributes { Ac = -60 });
        var ac = monster.StatSheet.EffectiveAc;

        for (var i = 0; (i < 50) && !monster.Effects.Any(); i++)
            Cast(bard, "song_of_curse", monster);

        monster.Effects.Should().ContainSingle().Which.Name.Should().Be("Cradh");
        monster.StatSheet.EffectiveAc.Should().Be((sbyte)(ac + 30));
    }

    [Test]
    [Arguments("holyKronos", "beag_ioc", 1, 1)]
    [Arguments("holyKronos", "ioc", 2, 1)]
    [Arguments("holyDiana", "beag_ioc", 1, 1)]
    [Arguments("holyDiana", "ioc", 2, 1)]
    public void AHealingStaff_ShouldNotGoBelowOneLine(string staffKey, string key, int lines, int linesWithStaff)
    {
        var priest = World.CreatePlayer(World.CreateMap(), 99, BaseClass.Priest).Aisling;
        var spell = World.Get<ISpellFactory>().Create(key);
        priest.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();
        spell.CastLines.Should().Be((byte)lines);

        var staff = World.Get<IItemFactory>().Create(staffKey);
        staff.Script.OnEquipped(priest);
        spell.CastLines.Should().Be((byte)linesWithStaff);
        staff.Script.OnUnEquipped(priest);
        spell.CastLines.Should().Be((byte)lines);
    }

    [Test]
    [Arguments("magusKronos", "beag_sal", 2, 2)]
    [Arguments("magusKronos", "beag_srad", 2, 2)]
    [Arguments("magusKronos", "beag_athar", 2, 2)]
    [Arguments("magusKronos", "beag_creag", 2, 2)]
    [Arguments("magusKronos", "beag_sal_lamh", 2, 2)]
    [Arguments("magusKronos", "sal", 3, 2)]
    [Arguments("magusKronos", "mor_sal", 3, 2)]
    [Arguments("magusDiana", "beag_sal", 2, 2)]
    [Arguments("magusDiana", "beag_srad", 2, 2)]
    [Arguments("magusDiana", "beag_athar", 2, 2)]
    [Arguments("magusDiana", "beag_creag", 2, 2)]
    [Arguments("magusDiana", "beag_sal_lamh", 2, 2)]
    [Arguments("magusDiana", "sal", 3, 2)]
    [Arguments("magusDiana", "mor_sal", 3, 2)]
    public void AnAttackStaff_ShouldNotGoBelowTwoLines(string staff, string key, int lines, int linesWithStaff)
    {
        var wizard = World.CreatePlayer(World.CreateMap(), 99, BaseClass.Wizard).Aisling;
        var spell = World.Get<ISpellFactory>().Create(key);
        wizard.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();
        spell.CastLines.Should().Be((byte)lines);

        World.Get<IItemFactory>().Create(staff).Script.OnEquipped(wizard);
        spell.CastLines.Should().Be((byte)linesWithStaff);
    }

    [Test]
    public void CreagNeart_ShouldBeTaughtInMileth_AndGiveThreeStrength()
    {
        Offers(CreatePlayer(BaseClass.Priest, 11), "devlin").Should().Contain("creag_neart");

        var priest = World.CreatePlayer(World.CreateMap(), 99, BaseClass.Priest).Aisling;
        priest.UserStatSheet.AddBonus(new Attributes { MaximumMp = 1000 });
        priest.UserStatSheet.SetMp(1000);
        priest.UserStatSheet.SetHp(100);
        var strength = priest.StatSheet.EffectiveStr;

        World.Get<ISpellFactory>().Create("creag_neart").Use(new SpellContext(priest, priest));
        priest.StatSheet.EffectiveStr.Should().Be((byte)(strength + 3));
    }

    [Test]
    [Arguments("kelberothStance", "fas_deireas")]
    [Arguments("fas_deireas", "kelberothStance")]
    [Arguments("kelberothStance", "creag_neart")]
    [Arguments("creag_neart", "kelberothStance")]
    public void KelberothStance_ShouldWorkTogetherWithPriestBuffs(string first, string second)
    {
        var monk = World.CreatePlayer(World.CreateMap(), 99, BaseClass.Monk).Aisling;
        monk.UserStatSheet.AddBonus(new Attributes { MaximumMp = 1000 });
        monk.UserStatSheet.SetMp(1000);
        monk.UserStatSheet.SetHp(100);
        var strength = monk.StatSheet.EffectiveStr;

        foreach (var key in new[] { first, second })
            World.Get<ISpellFactory>().Create(key).Use(new SpellContext(monk, monk));

        monk.Effects.Contains("Kelberoth Stance").Should().BeTrue();
        monk.Effects.Contains(first == "creag_neart" || second == "creag_neart" ? "creag neart" : "Fas Deireas").Should().BeTrue();

        //casting the stance again while it's on doesn't add its bonus a second time
        World.Get<ISpellFactory>().Create("kelberothStance").Use(new SpellContext(monk, monk));
        monk.Effects.Terminate("Kelberoth Stance");
        monk.Effects.Terminate("creag neart");
        monk.StatSheet.EffectiveStr.Should().Be(strength);
        monk.StatSheet.EffectiveDmg.Should().Be(0);

        //and it can be renewed while the priest's buff is still there
        World.Get<ISpellFactory>().Create("kelberothStance").Use(new SpellContext(monk, monk));
        monk.Effects.Contains("Kelberoth Stance").Should().BeTrue();
    }

    [Test]
    public void DescribedPrices_ShouldBeThePricesTrainersAsk()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates");

        foreach (var file in new[] { "Skills", "Spells" }.SelectMany(kind => Directory.GetFiles(Path.Combine(folder, kind), "*.json", SearchOption.AllDirectories)))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

            if (!json.RootElement.TryGetProperty("description", out var description)
                || !json.RootElement.TryGetProperty("learningRequirements", out var requirements)
                || (requirements.ValueKind != JsonValueKind.Object)
                || !requirements.TryGetProperty("requiredGold", out var gold))
                continue;

            var price = Regex.Match(description.GetString() ?? string.Empty, @"Gold required: *([\d,]+)");

            if (price.Success)
                int.Parse(price.Groups[1].Value.Replace(",", "")).Should().Be(gold.GetInt32(), file);
        }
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
    [Arguments("ard_creag_lamh", 71)]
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
