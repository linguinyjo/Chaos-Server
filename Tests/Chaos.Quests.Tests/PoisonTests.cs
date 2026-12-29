#region
using System.Text;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.FunctionalScripts.NaturalRegeneration;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The poison of players and monsters
/// </summary>
[NotInParallel]
public sealed class PoisonTests
{
    private const int HP = 1_000_000;
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static Aisling CreatePlayer(int @int = 40, int dex = 25)
    {
        var aisling = World.CreatePlayer(World.CreateMap(), 99, BaseClass.Druid).Aisling;
        var sheet = aisling.UserStatSheet;
        sheet.AddBonus(new Attributes { Int = @int - sheet.EffectiveInt, Dex = dex - sheet.EffectiveDex, MaximumHp = HP, MaximumMp = 10_000 });
        sheet.SetHp(HP);
        sheet.SetMp(10_000);

        return aisling;
    }

    private static Monster CreateMonster(Creature near)
    {
        var monster = World.Get<IMonsterFactory>().Create("common_rat", near.MapInstance, new Point(near.X + 1, near.Y));
        monster.StatSheet.AddBonus(new Attributes { MaximumHp = HP });
        monster.StatSheet.SetHp(HP);
        near.MapInstance.SimpleAdd(monster);

        return monster;
    }

    private static int LostUntilItEnds(Creature target)
    {
        var before = target.StatSheet.CurrentHp;

        for (var i = 0; i < 100; i++)
            target.Effects.Update(TimeSpan.FromSeconds(1));

        target.Effects.Should().BeEmpty();

        return before - target.StatSheet.CurrentHp;
    }

    private static void Cast(Creature caster, string key, Creature target, byte level = 0)
    {
        var spell = World.Get<ISpellFactory>().Create(key);
        spell.Level = level;
        spell.Use(new SpellContext(caster, target));
    }

    [Test]
    [Arguments("druid_beag_puinsein", 12)]
    [Arguments("poison", 15)]
    [Arguments("druid_puinsein", 18)]
    [Arguments("druid_mor_puinsein", 24)]
    public void PlayerPoison_ShouldTakeIntAndDexEverySecond_StrongerOnesForLonger(string spell, int seconds)
    {
        var player = CreatePlayer();
        var monster = CreateMonster(player);

        Cast(player, spell, monster);
        monster.Effects.Should().ContainSingle();

        //the last second may fall together with the end
        LostUntilItEnds(monster).Should().BeInRange(65 * (seconds - 1), 65 * (seconds + 1));
    }

    [Test]
    public void PlayerPoison_ShouldGainHalf_AtLevel100()
    {
        var player = CreatePlayer();
        var monster = CreateMonster(player);

        Cast(player, "druid_puinsein", monster);
        var untrained = LostUntilItEnds(monster);
        Cast(player, "druid_puinsein", monster, 100);
        LostUntilItEnds(monster).Should().BeCloseTo(untrained * 3 / 2, 20);
    }

    [Test]
    [Arguments(100, 0, 90)]
    [Arguments(0, 100, 90)]
    [Arguments(100, 60, 90)] //only the higher one counts
    public void PlayerPoison_ShouldAddAQuarterOfTheHigherAttack(int attack, int magicAttack, int perSecond)
    {
        var player = CreatePlayer();
        player.UserStatSheet.AddBonus(new Attributes { PhysicalAttack = attack, MagicAttack = magicAttack });
        var monster = CreateMonster(player);

        Cast(player, "druid_puinsein", monster);
        LostUntilItEnds(monster).Should().BeInRange(perSecond * 17, perSecond * 19);
    }

    [Test]
    [Arguments("lay_poison_trap", 12)]
    [Arguments("lay_poison_snare", 15)]
    public void Traps_ShouldPoisonWithTheStatsOfTheRogue(string spell, int seconds)
    {
        var rogue = CreatePlayer();
        var monster = CreateMonster(rogue);

        Cast(rogue, spell, rogue, 100);
        rogue.MapInstance.GetEntities<ReactorTile>().Single().Script.OnWalkedOn(monster);
        monster.Effects.Should().ContainSingle();

        //65 + 50%
        LostUntilItEnds(monster).Should().BeInRange(97 * (seconds - 1), 98 * (seconds + 1));
    }

    [Test]
    [Arguments("beagPuinsein")]
    [Arguments("poison")]
    [Arguments("puinsein")]
    [Arguments("morPuinsein")]
    public void Poison_ShouldStopRegeneration_AndNeverKill(string poison)
    {
        var player = CreatePlayer();
        var monster = CreateMonster(player);
        var regeneration = DefaultNaturalRegenerationScript.Create();
        monster.StatSheet.SetHp(100);

        monster.Effects.Apply(player, World.Get<IEffectFactory>().Create(poison));
        regeneration.Regenerate(monster);
        monster.StatSheet.CurrentHp.Should().Be(100);

        LostUntilItEnds(monster).Should().Be(65);
        regeneration.Regenerate(monster);
        monster.StatSheet.CurrentHp.Should().BeGreaterThan(35);
    }

    [Test]
    [Arguments("beagPuinsein")]
    [Arguments("poison")]
    [Arguments("puinsein")]
    [Arguments("morPuinsein")]
    public void ScorpionStance_ShouldCurePoison_AndKeepItAway(string poison)
    {
        var player = CreatePlayer();
        var monster = CreateMonster(player);
        var effects = World.Get<IEffectFactory>();

        var ac = player.StatSheet.AcMod;

        player.Effects.Apply(monster, effects.Create(poison));
        Cast(player, "scorpionStance", player);
        player.StatSheet.AcMod.Should().Be(ac - 20);
        player.Effects.Single().Name.Should().Be("Scorpion Stance");

        player.Effects.Apply(monster, effects.Create(poison));
        player.Effects.Should().ContainSingle();

        for (var i = 0; i < 121; i++)
            player.Effects.Update(TimeSpan.FromSeconds(1));

        player.Effects.Should().BeEmpty();
        player.StatSheet.AcMod.Should().Be(ac);
        player.Effects.Apply(monster, effects.Create(poison));
        player.Effects.Should().ContainSingle();
    }

    [Test]
    [Arguments(1_000)]
    [Arguments(10_000)]
    public void MonsterPoison_ShouldTakeThreePercentEverySecond(int maximumHp)
    {
        var player = CreatePlayer();
        var sheet = player.UserStatSheet;
        sheet.AddBonus(new Attributes { MaximumHp = maximumHp - (int)sheet.EffectiveMaximumHp });
        sheet.SetHp(maximumHp);
        var monster = CreateMonster(player);

        Cast(monster, "puinsein", player);
        player.Effects.Should().ContainSingle();
        var perSecond = maximumHp * 3 / 100;
        LostUntilItEnds(player).Should().BeInRange(perSecond * 17, perSecond * 19);
    }
}
