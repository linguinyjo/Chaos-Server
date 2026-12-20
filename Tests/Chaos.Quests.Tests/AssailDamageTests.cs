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
    private static (int Attack, int Damage) Swing(int enchantLevel, string skillKey = "assail", byte? skillLevel = null)
    {
        var map = World.CreateMap();
        var aisling = World.CreatePlayer(map, 50).Aisling;
        var stilla = World.Get<IItemFactory>().Create("stilla");

        for (var i = 0; i < enchantLevel; i++)
            ItemEnchanter.AddLevel(stilla);

        aisling.UserStatSheet.AddBonus(stilla.Modifiers);
        aisling.UserStatSheet.SetHp(100);
        aisling.Direction = Direction.Right;

        var monster = World.Get<IMonsterFactory>().Create("common_rat", map, new Point(aisling.X + 1, aisling.Y));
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

        return (aisling.UserStatSheet.EffectivePhysicalAttack, 100_000 - monster.StatSheet.CurrentHp);
    }

    [Test]
    public void EveryEnchantShouldMakeAWeaponHitHarder()
    {
        var swings = Enumerable.Range(0, ItemEnchanter.MAX_LEVEL + 1)
                               .Select(level => Swing(level))
                               .ToList();

        swings.Select(swing => swing.Damage).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        swings[0].Attack.Should().Be(160);
        swings[11].Attack.Should().Be(264);
        swings[16].Attack.Should().Be(344);
    }

    [Test]
    [Arguments("assail", 1.5)]
    [Arguments("wallop", 1.5)]
    [Arguments("crasher", 1.2)]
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

        //other skills didn't change
        SkillLevellingConfig.GetSkillRequiredUses(1, AbilityLevellingRate.Fast, false).Should().Be(51);
    }
}
