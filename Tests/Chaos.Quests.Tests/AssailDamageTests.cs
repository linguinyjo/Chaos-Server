#region
using System.Text;
using Chaos.Geometry;
using Chaos.Geometry.Abstractions.Definitions;
using Chaos.Models.Data;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Services.Factories.Abstractions;
using Chaos.Utilities;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Attacks monsters with the basic attack
/// </summary>
[NotInParallel]
public sealed class AssailDamageTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        //the server does this when it starts
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    /// <summary>
    ///     The damage of a single swing with a Stilla, which has 160 physical attack
    /// </summary>
    private static (int Attack, int Damage, int Uses) Swing(
        int enchantLevel,
        string skillKey = "assail",
        byte? skillLevel = null,
        int playerLevel = 50,
        string monsterKey = "common_rat",
        int extraStrength = 0)
    {
        //enough Dex never to miss the level 1 rat, now that out-levelling a monster no longer helps you hit it
        var map = World.CreateMap();
        var aisling = World.CreatePlayer(map, playerLevel).Aisling;
        var stilla = World.Get<IItemFactory>().Create("stilla");

        for (var i = 0; i < enchantLevel; i++)
            ItemEnchanter.AddLevel(stilla);

        aisling.UserStatSheet.AddBonus(stilla.Modifiers);
        aisling.UserStatSheet.AddBonus(new Attributes { Str = extraStrength, Dex = 11 });
        aisling.UserStatSheet.SetHp(100);
        aisling.Direction = Direction.Right;

        var monster = World.Get<IMonsterFactory>().Create(monsterKey, map, new Point(aisling.X + 1, aisling.Y));
        monster.Direction = Direction.Left;
        map.SimpleAdd(monster);
        monster.StatSheet.AddBonus(new Attributes { MaximumHp = 100_000 });
        monster.StatSheet.SetHp(100_000);

        var skill = World.Get<ISkillFactory>().Create(skillKey);

        if (skillLevel.HasValue)
        {
            skill.Level = skillLevel.Value;
            aisling.SkillBook.TryAddToNextSlot(skill).Should().BeTrue();
        }

        aisling.TryUseSkill(skill).Should().BeTrue();

        aisling.Trackers.Counters.TryGetValue(skillKey, out var uses);

        return (aisling.UserStatSheet.EffectivePhysicalAttack, 100_000 - monster.StatSheet.CurrentHp, uses);
    }

    [Test]
    public void EveryEnchantShouldMakeAWeaponHitHarder()
    {
        var swings = Enumerable.Range(0, ItemEnchanter.MAX_LEVEL + 1)
                               .Select(level => Swing(level))
                               .ToList();

        swings.Select(swing => swing.Damage).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        swings[0].Attack.Should().Be(160);
        //a +16 Stilla goes past the old limit of 255
        swings[16].Attack.Should().BeGreaterThan(255);
    }

    [Test]
    [Arguments("assail", 1.5)]
    [Arguments("wallop", 1.5)]
    [Arguments("crasher", 1.5)]
    public void SkillLevelsShouldRaiseDamage(string skillKey, double expected)
    {
        //without any level the skill isn't in the book, so it gets no bonus
        var without = Swing(0, skillKey).Damage;
        var with = Swing(0, skillKey, 100).Damage;

        ((double)with / without).Should().BeApproximately(expected, 0.03);
    }

    [Test]
    public void AssailsShouldLevelSlowly()
    {
        SkillLevellingConfig.GetSkillRequiredUses(1, AbilityLevellingRate.Fast, true).Should().Be(2_412);
        SkillLevellingConfig.GetSkillRequiredUses(1, AbilityLevellingRate.Medium, true).Should().Be(3_056);

        //skills that aren't assails, and spells
        SkillLevellingConfig.GetSkillRequiredUses(1, AbilityLevellingRate.Fast, false).Should().Be(102);
        SkillLevellingConfig.GetSpellRequiredUses(1, AbilityLevellingRate.VeryFast).Should().Be(204);
    }

    [Test]
    [Arguments(10, 15)]
    [Arguments(41, 61.5)]
    [Arguments(45, 68.5)]
    [Arguments(60, 94.75)]
    [Arguments(70, 112.25)]
    [Arguments(71, 114.25)]
    [Arguments(81, 134.25)]
    [Arguments(99, 170.25)]
    public void AccuracyNeededShouldRiseInBands(int monsterLevel, double expected)
        => AssailAccuracy.AccuracyNeeded(monsterLevel).Should().Be((decimal)expected);

    [Test]
    //a level 41 warrior with 28 Dex + Hit in Karlopos (level 45)
    [Arguments(41, 28, 0, 45, 90.5)]
    [Arguments(41, 3, 0, 45, 65.5)]
    //one Hit counts as two Dex
    [Arguments(41, 20, 4, 45, 90.5)]
    [Arguments(41, 24, 4, 45, 94.5)]
    //being above the monster's level adds nothing: 24 Dex + Hit gives 90.5% against Karlopos at any level from 45
    [Arguments(45, 24, 0, 45, 90.5)]
    [Arguments(49, 24, 0, 45, 90.5)]
    [Arguments(71, 24, 0, 45, 90.5)]
    [Arguments(60, 35, 0, 60, 90.25)]
    [Arguments(60, 25, 0, 60, 80.25)]
    //never above 100, and no floor
    [Arguments(99, 99, 0, 1, 100)]
    [Arguments(71, 5, 0, 10, 90)]
    [Arguments(50, 3, 0, 81, 8.75)]
    [Arguments(1, 3, 0, 81, 0)]
    public void HitChanceShouldFollowTheTable(int level, int dex, int hit, int monsterLevel, double expected)
        => AssailAccuracy.HitChance(level, dex, hit, monsterLevel).Should().Be((decimal)expected);

    [Test]
    public void DexNeededShouldNeverFallAsYouLevel()
    {
        var needed = Enumerable.Range(1, 99)
                               .Select(level => AssailAccuracy.AccuracyNeeded(level) - level)
                               .ToList();

        needed.Should().BeInAscendingOrder();
    }

    [Test]
    public void AssailsShouldMissMonstersFarAboveYou()
    {
        //a level 1 has no chance against a level 81 monster
        for (var i = 0; i < 20; i++)
        {
            var swing = Swing(0, skillLevel: 1, playerLevel: 1, monsterKey: "mummy10");
            swing.Damage.Should().Be(0);

            //a miss doesn't count toward levelling the skill
            swing.Uses.Should().Be(0);
        }
    }

    [Test]
    public void AHitShouldCountTowardLevellingTheSkill()
        => Swing(0, skillLevel: 1).Uses.Should().Be(1);

    [Test]
    public void OtherSkillsShouldNotMiss()
        => Swing(0, "crasher", 1, playerLevel: 1, monsterKey: "mummy10").Damage.Should().BePositive();

    [Test]
    public void StrengthShouldRaiseAssailWeaponDamageByOnePercentAPoint()
    {
        var without = Swing(0, skillLevel: 1).Damage;
        var with = Swing(0, skillLevel: 1, extraStrength: 40).Damage;

        //each point adds 0.5 flat damage and 1% of the Stilla's 160 attack (it was 0.5%)
        //the rat's 100 AC doubles damage and no element against no element is x0.75, so x1.5 in all
        var expected = 40 * (0.5 + 0.01 * 160) * 1.5;
        ((double)(with - without)).Should().BeApproximately(expected, 4);
    }

    [Test]
    public void AllAssailsInOnePressShouldHitOrMissTogether()
    {
        var hits = 0;
        var misses = 0;

        for (var i = 0; i < 40; i++)
        {
            var map = World.CreateMap();
            var aisling = World.CreatePlayer(map, 50).Aisling;

            //level 50 with 43 Dex against a level 81 monster is about a coin flip
            aisling.UserStatSheet.AddBonus(new Attributes { Dex = 40 });
            aisling.UserStatSheet.SetHp(100);
            aisling.Direction = Direction.Right;

            var monster = World.Get<IMonsterFactory>().Create("mummy10", map, new Point(aisling.X + 1, aisling.Y));
            monster.Direction = Direction.Left;
            map.SimpleAdd(monster);
            monster.StatSheet.AddBonus(new Attributes { MaximumHp = 100_000 });
            monster.StatSheet.SetHp(100_000);

            var landed = new List<bool>();

            foreach (var key in new[] { "assail", "assault", "clobber", "wallop" })
            {
                var skill = World.Get<ISkillFactory>().Create(key);
                skill.Level = 1;
                aisling.SkillBook.TryAddToNextSlot(skill).Should().BeTrue();

                var before = monster.StatSheet.CurrentHp;
                aisling.TryUseSkill(skill).Should().BeTrue();
                landed.Add(monster.StatSheet.CurrentHp < before);
            }

            landed.Distinct().Should().ContainSingle("all four assails share one roll");

            if (landed[0])
                hits++;
            else
                misses++;
        }

        //each press rolls again, so over 40 presses there should be both
        hits.Should().BePositive();
        misses.Should().BePositive();
    }
}
