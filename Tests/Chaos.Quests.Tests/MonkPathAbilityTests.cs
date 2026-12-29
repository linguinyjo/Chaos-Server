#region
using System.Text;
using Chaos.Collections.Common;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry.Abstractions.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
using Point = Chaos.Geometry.Point;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The abilities of Druids and Disciples, as planned in the class sheet. Coibhi teaches Druids and Kyros teaches Disciples
/// </summary>
[NotInParallel]
public sealed class MonkPathAbilityTests
{
    private static readonly Dictionary<string, int> DruidSpells = new()
    {
        ["regeneration_1"] = 11, ["beag_root"] = 11, ["druid_creag"] = 11, ["druid_ao_puinsein"] = 11, ["druid_beag_puinsein"] = 11,
        ["druid_cradh"] = 41, ["regeneration_2"] = 41, ["grasping_roots"] = 41, ["spirit_of_wolf"] = 41, ["druid_creag_lamh"] = 41,
        ["druid_puinsein"] = 41, ["druid_pramh"] = 71, ["druid_mor_creag"] = 71, ["druid_teleport"] = 71, ["druid_creag_neart"] = 71,
        ["druid_mor_puinsein"] = 71, ["druid_mor_cradh"] = 97, ["regeneration_3"] = 71, ["druid_ard_creag"] = 97
    };

    private static readonly Dictionary<string, int> DiscipleAbilities = new()
    {
        ["tripleKick"] = 11, ["massStrike1"] = 41, ["catsHearing"] = 41, ["doubleRake1"] = 71, ["ao_beag_suain"] = 71, ["pounce"] = 71,
        ["avoidance_discipline"] = 77, ["hundred_fists_discipline"] = 88
    };

    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static TestPlayer CreatePlayer(BaseClass baseClass, int level = 99)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, baseClass);
        var sheet = player.Aisling.UserStatSheet;
        sheet.AddBonus(new Attributes { Str = 100, Int = 100, Wis = 100, Con = 100, Dex = 100, MaximumHp = 100_000, MaximumMp = 100_000 });
        sheet.SetHp(100_000);
        sheet.SetMp(100_000);
        player.Aisling.TryGiveGold(10_000_000);

        return player;
    }

    private static Monster CreateMonster(Aisling near, string key = "hmLich")
    {
        var monster = World.Get<IMonsterFactory>().Create(key, near.MapInstance, new Point(near.X + 1, near.Y));
        near.MapInstance.SimpleAdd(monster);

        return monster;
    }

    private static void Cast(Creature caster, string spell, Creature target)
        => World.Get<ISpellFactory>().Create(spell).Use(new SpellContext(caster, target));

    private static void Learn(TestPlayer player, string trainer, string key, bool isSkill)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, trainer));
        player.Pick(isSkill ? "Learn Skill" : "Learn Spell");
        var dialog = player.Aisling.ActiveDialog.Get()!;

        var name = isSkill
            ? dialog.Skills.Single(skill => skill.Template.TemplateKey == key).Template.Name
            : dialog.Spells.Single(spell => spell.Template.TemplateKey == key).Template.Name;
        dialog.MenuArgs = new ArgumentCollection(dialog.MenuArgs.Append(name));
        player.Next();
        player.Pick("Yes");
    }

    [Test]
    [Arguments("monkAssail")]
    [Arguments("doublePunch")]
    [Arguments("tripleKick")]
    public void TheUnarmedBonus_ShouldNeedBothHandsFree(string skillKey)
    {
        var unarmed = Hit(null);
        var withShield = Hit("woodenShield");

        withShield.Should().BePositive();
        unarmed.Should().BeGreaterThan(withShield);

        return;

        int Hit(string? shield)
        {
            var aisling = CreatePlayer(BaseClass.Disciple).Aisling;
            aisling.Direction = Direction.Right;

            if (shield is not null)
                aisling.Equipment.TryEquip(EquipmentType.Shield, World.Get<IItemFactory>().Create(shield), out _).Should().BeTrue();

            var monster = CreateMonster(aisling, "common_rat");
            monster.Direction = Direction.Left;
            monster.StatSheet.AddBonus(new Attributes { MaximumHp = 1_000_000 });
            monster.StatSheet.SetHp(1_000_000);

            aisling.TryUseSkill(World.Get<ISkillFactory>().Create(skillKey)).Should().BeTrue();

            return 1_000_000 - monster.StatSheet.CurrentHp;
        }
    }

    [Test]
    [Arguments(BaseClass.Druid, "coibhi", "Druid Circle")]
    [Arguments(BaseClass.Disciple, "kyros", "Sapphire Stream")]
    public void EveryAbility_ShouldBeLearnable_AtTheLevelOfTheSheet(BaseClass path, string trainer, string place)
    {
        var expected = path == BaseClass.Druid ? DruidSpells : DiscipleAbilities;
        var npc = World.CreateNpc(World.CreateMap(), trainer);
        npc.SkillsToTeach.Select(s => s.Template.TemplateKey).Concat(npc.SpellsToTeach.Select(s => s.Template.TemplateKey))
           .Should().BeEquivalentTo(expected.Keys);

        foreach ((var key, var level) in expected)
        {
            var isSkill = npc.SkillsToTeach.Any(skill => skill.Template.TemplateKey == key);
            bool Knows(TestPlayer p) => isSkill ? p.Aisling.SkillBook.ContainsByTemplateKey(key) : p.Aisling.SpellBook.ContainsByTemplateKey(key);

            var tooLow = CreatePlayer(path, level - 1);
            Learn(tooLow, trainer, key, isSkill);
            Knows(tooLow).Should().BeFalse(key);

            var player = CreatePlayer(path, level);
            var gold = player.Aisling.Gold;
            Learn(player, trainer, key, isSkill);
            Knows(player).Should().BeTrue(key);
            var price = level switch { 11 => 25_000, 41 => 100_000, 97 => 500_000, _ => 250_000 };
            (gold - player.Aisling.Gold).Should().Be(price, key);

            var description = isSkill
                ? World.Get<ISkillFactory>().Create(key).Template.Description
                : World.Get<ISpellFactory>().Create(key).Template.Description;
            description.Should().Contain($"Gold required: {price}", key).And.EndWith($"Location: {place}", key);
        }
    }

    /// <summary>
    ///     Players start with 3 in every stat, get 2 points a level and carry 10 over from their first class
    /// </summary>
    [Test]
    public void StatRequirements_ShouldBeWithinReach_AtTheLevelOfTheAbility()
    {
        var map = World.CreateMap();

        foreach (var npc in new[] { World.CreateNpc(map, "coibhi"), World.CreateNpc(map, "kyros") })
            foreach ((var key, var level, var requirements) in npc.SkillsToTeach
                                                                  .Select(s => (s.Template.TemplateKey, s.Template.Level, s.Template.LearningRequirements))
                                                                  .Concat(npc.SpellsToTeach.Select(s => (s.Template.TemplateKey, s.Template.Level, s.Template.LearningRequirements))))
            {
                var stats = requirements!.RequiredStats!;
                var points = new[] { stats.Str, stats.Int, stats.Wis, stats.Con, stats.Dex }.Sum(stat => stat - 3);
                points.Should().BeLessThanOrEqualTo((level - 1) * 2 + 10, key);
            }
    }

    [Test]
    public void TheTeachers_ShouldOnlyTeachTheirOwnPath()
    {
        foreach (var other in (BaseClass[])[BaseClass.Monk, BaseClass.Disciple, BaseClass.Warrior])
        {
            var player = CreatePlayer(other, 30);
            player.Click(World.CreateNpc(player.Aisling.MapInstance, "coibhi"));
            player.LastDialog.Should().Contain("ancient order known as the Druids").And.NotContain("Learn");
        }

        foreach (var other in (BaseClass[])[BaseClass.Monk, BaseClass.Druid, BaseClass.Warrior])
        {
            var player = CreatePlayer(other, 30);
            player.Click(World.CreateNpc(player.Aisling.MapInstance, "kyros"));
            player.LastDialog.Should().Contain("Welcome to the Sapphire Stream").And.NotContain("Learn");
        }

        var druid = CreatePlayer(BaseClass.Druid);
        druid.Click(World.CreateNpc(druid.Aisling.MapInstance, "coibhi"));
        druid.Pick("Tell me about the Druids");
        druid.LastDialog.Should().Contain("Necromancy");
    }

    //in all, over 3 seconds
    [Test]
    [Arguments(1, 150, 3, 1.5, "beag_ioc")]
    [Arguments(2, 300, 6, 6, "ioc")]
    [Arguments(3, 600, 6, 6, "mor_ioc")]
    public void Regeneration_ShouldHealInThreeSeconds(int tier, int baseHeal, double perWis, double perMagicAttack, string ioc)
    {
        var druid = CreatePlayer(BaseClass.Druid).Aisling;
        var sheet = druid.UserStatSheet;
        sheet.AddBonus(new Attributes { MagicAttack = 60 });
        sheet.SetHp(1);

        Cast(druid, $"regeneration_{tier}", druid);

        //another one can't be added to it
        foreach (var other in (int[])[1, 2, 3])
            Cast(druid, $"regeneration_{other}", druid);

        druid.Effects.Should().ContainSingle();

        for (var i = 0; i < 50; i++)
            druid.Effects.Update(TimeSpan.FromMilliseconds(100));

        druid.Effects.Should().BeEmpty();
        var healed = sheet.CurrentHp - 1;
        healed.Should().BeCloseTo((int)(baseHeal + perWis * sheet.EffectiveWis + perMagicAttack * sheet.EffectiveMagicAttack), 3);

        sheet.SetHp(1);
        Cast(druid, ioc, druid);
        var direct = sheet.CurrentHp - 1;

        if (tier == 3)
            healed.Should().BeCloseTo(direct, 3);
        else
            healed.Should().BeGreaterThan(direct);
    }

    [Test]
    public void BeagRoot_ShouldHoldTheFeetForTenSeconds()
    {
        var druid = CreatePlayer(BaseClass.Druid).Aisling;
        var monster = CreateMonster(druid);
        monster.Script.CanMove().Should().BeTrue();

        Cast(druid, "beag_root", monster);
        monster.Script.CanMove().Should().BeFalse();
        monster.Script.CanTurn().Should().BeTrue();

        Cast(druid, "grasping_roots", monster);
        monster.Effects.Should().ContainSingle();

        monster.Effects.Update(TimeSpan.FromSeconds(10));
        monster.Script.CanMove().Should().BeTrue();
    }

    [Test]
    [Arguments("poison")]
    [Arguments("beagPuinsein")]
    [Arguments("puinsein")]
    [Arguments("morPuinsein")]
    public void AoPuinsein_ShouldCureEveryPoison_ForDruidsAndPriests(string poison)
    {
        foreach ((var path, var spell) in new[] { (BaseClass.Druid, "druid_ao_puinsein"), (BaseClass.Priest, "ao_puinsein") })
        {
            var healer = CreatePlayer(path).Aisling;
            healer.Effects.Apply(healer, World.Get<IEffectFactory>().Create(poison));
            healer.Effects.Should().ContainSingle();

            Cast(healer, spell, healer);
            healer.Effects.Should().BeEmpty(spell);
        }
    }

    [Test]
    public void Disciplines_ShouldBeSwitchedOnAndOff_OneAtATime()
    {
        var disciple = CreatePlayer(BaseClass.Disciple).Aisling;

        Cast(disciple, "avoidance_discipline", disciple);
        disciple.Effects.Single().Name.Should().Be("Avoidance Discipline");
        disciple.Effects.Update(TimeSpan.FromHours(10));
        disciple.Effects.Should().ContainSingle();

        Cast(disciple, "hundred_fists_discipline", disciple);
        disciple.Effects.Single().Name.Should().Be("Hundred Fists Discipline");

        Cast(disciple, "hundred_fists_discipline", disciple);
        disciple.Effects.Should().BeEmpty();
    }

    private static int DamageOf(Aisling attacker, string skillKey, Creature target)
    {
        var skill = World.Get<ISkillFactory>().Create(skillKey);

        //only assails that are in the book count as assails
        if (!attacker.SkillBook.ContainsByTemplateKey(skillKey))
            attacker.SkillBook.TryAddToNextSlot(skill);

        target.StatSheet.SetHp(100_000);

        //skills start from the attacker and hit whatever is in front
        skill.Use(new ActivationContext(attacker, attacker));

        return 100_000 - target.StatSheet.CurrentHp;
    }

    [Test]
    public void HundredFists_ShouldOnlyRaiseAssails()
    {
        var disciple = CreatePlayer(BaseClass.Disciple).Aisling;
        var target = CreateMonster(disciple, "common_rat"); //never missed by a level 99 with this much Dex
        target.StatSheet.AddBonus(new Attributes { MaximumHp = 100_000 });
        disciple.Direction = Direction.Right;
        (var assail, var skill) = (DamageOf(disciple, "tripleKick", target), DamageOf(disciple, "massStrike1", target));
        assail.Should().BePositive();
        skill.Should().BePositive();

        Cast(disciple, "hundred_fists_discipline", disciple);
        DamageOf(disciple, "tripleKick", target).Should().BeCloseTo((int)(assail * 1.2), 2);
        DamageOf(disciple, "massStrike1", target).Should().Be(skill);
    }

    [Test]
    public void Avoidance_ShouldLowerPhysicalDamage_ButNotSpells()
    {
        var disciple = CreatePlayer(BaseClass.Disciple).Aisling;
        var monster = CreateMonster(disciple);
        monster.Direction = Direction.Left;

        int Hit(bool spell)
        {
            disciple.UserStatSheet.SetHp(100_000);

            if (spell)
                Cast(monster, "beag_creag", disciple);
            else
                World.Get<ISkillFactory>().Create("massStrike1").Use(new ActivationContext(monster, monster));

            return 100_000 - disciple.UserStatSheet.CurrentHp;
        }

        (var physical, var magic) = (Hit(false), Hit(true));
        physical.Should().BePositive();
        magic.Should().BePositive();

        Cast(disciple, "avoidance_discipline", disciple);
        Hit(false).Should().BeCloseTo((int)(physical * 0.8), 2);
        Hit(true).Should().Be(magic);
    }

    [Test]
    public void CatsHearing_ShouldShowHiddenEnemies()
    {
        var disciple = CreatePlayer(BaseClass.Disciple).Aisling;
        var rogue = World.CreatePlayer(disciple.MapInstance, 50, BaseClass.Rogue).Aisling;
        rogue.SetVisibility(Chaos.Definitions.VisibilityType.Hidden);
        disciple.Script.CanSee(rogue).Should().BeFalse();

        World.Get<ISkillFactory>().Create("catsHearing").Use(new ActivationContext(disciple, disciple));
        disciple.Script.CanSee(rogue).Should().BeTrue();
    }
}
