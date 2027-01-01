#region
using System.Text;
using Chaos.Collections.Common;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry.Abstractions.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Panel;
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
        ["druid_cradh"] = 41, ["regeneration_2"] = 41, ["grasping_roots"] = 41, ["spirit_of_wolf"] = 71, ["druid_creag_lamh"] = 41,
        ["druid_puinsein"] = 41, ["druid_pramh"] = 71, ["druid_mor_creag"] = 71, ["druid_teleport"] = 71, ["druid_creag_neart"] = 71,
        ["druid_mor_puinsein"] = 71, ["druid_mor_cradh"] = 97, ["regeneration_3"] = 71, ["druid_ard_creag"] = 97, ["root_3"] = 71
    };

    private static readonly Dictionary<string, int> DiscipleAbilities = new()
    {
        ["tripleKick"] = 11, ["massStrike1"] = 41, ["catsHearing"] = 41, ["doubleRake1"] = 71, ["ao_beag_suain"] = 71, ["pounce"] = 71,
        ["avoidance_discipline"] = 41, ["hundred_fists_discipline"] = 71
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
    public void KelberothStrike_ShouldGrowWithHealthConAndPhysicalAttack()
    {
        var plain = Strike(1000);

        //15% of the health the monk has right now
        (Strike(5000) - plain).Should().BeCloseTo(600, 5);

        //the same as Mantis Kick: 5 for each con, and one and a half times the physical attack
        (Strike(1000, con: 40) - plain).Should().BeCloseTo(200, 5);
        (Strike(1000, physicalAttack: 100) - plain).Should().BeCloseTo(150, 5);

        return;

        static int Strike(int health, int con = 0, int physicalAttack = 0)
        {
            var aisling = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Monk).Aisling;
            aisling.Direction = Direction.Right;
            aisling.UserStatSheet.AddBonus(new Attributes { MaximumHp = 10_000, Con = con, PhysicalAttack = physicalAttack });
            aisling.UserStatSheet.SetHp(health);
            aisling.UserStatSheet.SetOffenseElement(Element.Fire);

            //fire does exactly its normal damage to earth
            var monster = CreateMonster(aisling, "common_rat");
            monster.Direction = Direction.Left;
            monster.StatSheet.AddBonus(new Attributes { MaximumHp = 1_000_000, Ac = -monster.StatSheet.EffectiveAc });
            monster.StatSheet.SetHp(1_000_000);
            monster.StatSheet.SetDefenseElement(Element.Earth);

            var strike = World.Get<ISkillFactory>().Create("kelberothStrike");
            strike.Use(new ActivationContext(aisling, aisling));

            //it still costs 75% of the health
            aisling.StatSheet.CurrentHp.Should().Be(health / 4);

            return 1_000_000 - monster.StatSheet.CurrentHp;
        }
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
    [Arguments("beag_root", "beagDall", 10)]
    [Arguments("grasping_roots", "dall", 14)]
    [Arguments("root_3", "dall", 20)]
    public void Roots_ShouldDoTheSameAsABlind_AndHurt(string root, string blind, int seconds)
    {
        var druid = CreatePlayer(BaseClass.Druid).Aisling;
        var blinded = CreateMonster(druid);
        blinded.Effects.Apply(druid, World.Get<IEffectFactory>().Create(blind));
        var rooted = CreateMonster(druid);
        Cast(druid, root, rooted);

        rooted.IsBlind.Should().Be(blinded.IsBlind).And.BeTrue();
        rooted.Script.CanMove().Should().Be(blinded.Script.CanMove()).And.BeFalse();
        rooted.Script.CanTurn().Should().Be(blinded.Script.CanTurn()).And.BeTrue();

        rooted.Effects.Update(TimeSpan.FromSeconds(seconds - 0.5));
        rooted.Script.CanMove().Should().BeFalse();
        rooted.Effects.Update(TimeSpan.FromSeconds(1));
        rooted.Script.CanMove().Should().BeTrue();
        rooted.IsBlind.Should().BeFalse();
    }

    [Test]
    [Arguments("beag_root", 3)]
    [Arguments("grasping_roots", 4)]
    [Arguments("root_3", 6)]
    public void Roots_ShouldHurtMore_WithIntAndMagicAttack(string root, int hits)
    {
        var normal = Damage(new Attributes());
        normal.Damage.Should().BePositive();
        normal.Hits.Should().Be(hits);
        Damage(new Attributes { Int = 50 }).Damage.Should().BeGreaterThan(normal.Damage);
        Damage(new Attributes { MagicAttack = 200 }).Damage.Should().BeGreaterThan(normal.Damage);

        return;

        (int Damage, int Hits) Damage(Attributes bonus)
        {
            var druid = CreatePlayer(BaseClass.Druid).Aisling;
            druid.UserStatSheet.AddBonus(bonus);
            var monster = CreateMonster(druid);
            monster.StatSheet.AddBonus(new Attributes { MaximumHp = 1_000_000 });
            monster.StatSheet.SetHp(1_000_000);
            Cast(druid, root, monster);
            (var count, var last) = (0, monster.StatSheet.CurrentHp);
            var start = last;

            for (var i = 0; i < 300; i++)
            {
                monster.Effects.Update(TimeSpan.FromMilliseconds(100));

                if (monster.StatSheet.CurrentHp < last)
                    count++;

                last = monster.StatSheet.CurrentHp;
            }

            return (start - last, count);
        }
    }

    [Test]
    [Arguments("karl3Octopus", 40, 125)]
    [Arguments("karl4Octopus", 40, 125)]
    [Arguments("mummy6", 120, 290)]
    [Arguments("mummy7", 120, 290)]
    [Arguments("mummy8", 120, 290)]
    [Arguments("mummy9", 120, 290)]
    [Arguments("mummy10", 120, 290)]
    public void OctopusesAndMummies_ShouldRarelyDropAWolfClaw(string key, int least, int most)
    {
        var monster = CreateMonster(CreatePlayer(BaseClass.Monk).Aisling, key);

        //1 in 500 for an octopus, 1 in 200 for a mummy
        var claws = Enumerable.Range(0, 40_000)
                              .Sum(_ => monster.LootTable.GenerateLoot().Count(item => item.Template.TemplateKey == "wolfClaw"));
        claws.Should().BeInRange(least, most);
    }

    [Test]
    [Arguments("marlon")]
    [Arguments("torbjorn")]
    [Arguments("callough")]
    [Arguments("shay")]
    public void WeaponSellers_ShouldBuyTheWeaponsMonstersDrop(string key)
    {
        var player = CreatePlayer(BaseClass.Monk);
        var merchant = World.CreateNpc(player.Aisling.MapInstance, key);

        foreach (var item in (string[])
                 [
                     "hatchet", "moonDagger", "moonSecret", "blossomDagger", "blossomSecret", "wolfClaw", "holyKronos", "magusKronos",
                     "magusApollo", "holyDiana", "magusDiana"
                 ])
            merchant.IsBuying(World.Get<IItemFactory>().Create(item)).Should().BeTrue(item);
    }

    private static Spell Know(Aisling aisling, string key, byte level = 0)
    {
        var spell = World.Get<ISpellFactory>().Create(key);
        spell.Level = level;
        aisling.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();

        return spell;
    }

    [Test]
    [Arguments("beag_root", BaseClass.Druid)]
    [Arguments("grasping_roots", BaseClass.Druid)]
    [Arguments("root_3", BaseClass.Druid)]
    [Arguments("regeneration_1", BaseClass.Druid)]
    [Arguments("regeneration_2", BaseClass.Druid)]
    [Arguments("regeneration_3", BaseClass.Druid)]
    [Arguments("cursed_tune_1", BaseClass.Bard)]
    [Arguments("cursed_tune_2", BaseClass.Bard)]
    public void EffectSpells_ShouldGainLevels_AndBeHalfAsStrongAgainAtLevel100(string key, BaseClass path)
    {
        var caster = CreatePlayer(path).Aisling;
        var spell = Know(caster, key);

        for (var i = 0; (i < 1000) && (spell.Level == 0); i++)
        {
            Creature target = key.StartsWith("regeneration") ? caster : CreateMonster(caster);
            caster.UserStatSheet.SetMp(100_000);
            spell.Use(new SpellContext(caster, target));
            target.Effects.ToList().ForEach(effect => target.Effects.Dispel(effect.Name));

            if (target is Monster monster)
                monster.MapInstance.RemoveEntity(monster);
        }

        spell.Level.Should().Be(1);

        double untrained = Strength(0);
        untrained.Should().BePositive();
        (Strength(100) / untrained).Should().BeApproximately(1.5, 0.02);

        return;

        int Strength(byte level)
        {
            var player = CreatePlayer(path).Aisling;
            var leveled = Know(player, key, level);
            Creature target = key.StartsWith("regeneration") ? player : CreateMonster(player);
            target.StatSheet.AddBonus(new Attributes { MaximumHp = 1_000_000 });
            target.StatSheet.SetHp(500_000);
            leveled.Use(new SpellContext(player, target));

            for (var i = 0; i < 300; i++)
                target.Effects.Update(TimeSpan.FromMilliseconds(100));

            return Math.Abs(target.StatSheet.CurrentHp - 500_000);
        }
    }

    [Test]
    [Arguments("dracoStance")]
    [Arguments("kelberothStance")]
    [Arguments("scorpionStance")]
    [Arguments("whiteBatStance")]
    public void Stances_ShouldNotHaveLevels(string key)
        => World.Get<ISpellFactory>().Create(key).Template.LevelsUp.Should().BeFalse();

    //the AC is what makes a Gladiator take more damage
    [Test]
    [Arguments("frenzy_1", 20, 10)]
    [Arguments("frenzy_2", 30, 20)]
    [Arguments("frenzy_3", 40, 30)]
    public void Frenzy_ShouldTradeAcForDamage(string key, int ac, int damage)
    {
        var sheet = CreatePlayer(BaseClass.Gladiator).Aisling;
        var (acBefore, damageBefore) = (sheet.StatSheet.EffectiveAc, sheet.StatSheet.EffectiveDmg);
        Cast(sheet, key, sheet);
        (sheet.StatSheet.EffectiveAc - acBefore).Should().Be(ac);
        (sheet.StatSheet.EffectiveDmg - damageBefore).Should().Be(damage);
    }

    [Test]
    public void ATarget_ShouldOnlyHaveOneRoot()
    {
        var druid = CreatePlayer(BaseClass.Druid).Aisling;
        var monster = CreateMonster(druid);
        Cast(druid, "beag_root", monster);
        Cast(druid, "root_3", monster);
        monster.Effects.Should().ContainSingle();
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
        disciple.Effects.Single().Name.Should().Be("Shadow Discipline");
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
    public void ShadowDiscipline_ShouldDodgeSomePhysicalAttacks_ButNoSpells()
    {
        var disciple = CreatePlayer(BaseClass.Disciple).Aisling;
        var monster = CreateMonster(disciple);
        monster.Direction = Direction.Left;
        var skill = World.Get<ISkillFactory>().Create("massStrike1");

        bool IsHit(bool spell)
        {
            monster.StatSheet.AddMp(100_000);
            disciple.UserStatSheet.SetHp(100_000);

            if (spell)
                Cast(monster, "beag_creag", disciple);
            else
                skill.Use(new ActivationContext(monster, monster));

            return disciple.UserStatSheet.CurrentHp < 100_000;
        }

        int Hits(bool spell) => Enumerable.Range(0, 2000).Count(_ => IsHit(spell));

        Hits(false).Should().Be(2000);
        Cast(disciple, "avoidance_discipline", disciple);

        //15% of 2000 are 300 dodges; 5 standard deviations are 80
        Hits(false).Should().BeInRange(1620, 1780);
        Hits(true).Should().Be(2000);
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
