#region
using System.Text;
using Chaos.Models.Templates;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Experience = 0.6 x difficulty^0.77 x area bonus x spell tier: 1.15 for monsters with mor attack spells, 1.3 with ard ones
/// </summary>
[NotInParallel]
public sealed class SpellTierExperienceTests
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

    [Test]
    [Arguments("karl1Kraken", 1.33, 1.5, 1.0)]
    [Arguments("karl2Crab", 1.33, 1.5, 1.0)]
    [Arguments("karl4Gog", 1.33, 2, 1.15)]
    [Arguments("ew14Hobgoblin", 1.2, 2, 1.15)]
    [Arguments("ew20Shrieker", 1.2, 2, 1.15)]
    [Arguments("scarletbeetle1", 1.25, 2, 1.15)]
    [Arguments("qualgeist2", 1.25, 2, 1.15)]
    [Arguments("hmQualgeist", 1.25, 2, 1.15)]
    [Arguments("hmLich", 1.2, 2, 1.15)]
    [Arguments("hmNikuru", 1.2, 2, 1.15)]
    [Arguments("hmWalkingZombie", 1.2, 2, 1.15)]
    [Arguments("scarletbeetle6", 1.25, 3, 1.3)]
    [Arguments("scarletbeetle10", 1.25, 3, 1.3)]
    [Arguments("qualgeist6", 1.25, 3, 1.3)]
    [Arguments("qualgeist8", 1.25, 3, 1.3)]
    [Arguments("qualgeist10", 1.25, 3, 1.3)]
    [Arguments("bonecollector6", 1.25, 3, 1.3)]
    [Arguments("bonecollector10", 1.25, 3, 1.3)]
    [Arguments("sw7Viper", 1.0, 1.5, 1.0)]
    [Arguments("sw7Mantis", 1.0, 1.5, 1.0)]
    [Arguments("sw7Centipede", 1.0, 1.5, 1.0)]
    public void StrongerSpells_ShouldGiveMoreExperience(string monsterKey, double areaBonus, double spellMultiplier, double tier)
    {
        var monster = World.Get<ISimpleCache>().Get<MonsterTemplate>(monsterKey);
        var stats = monster.StatSheet;

        //all but the bosses cast 6 seconds slower since their experience was set
        var interval = monster.SpellIntervalMs / 1000.0 - (monsterKey == "hmQualgeist" ? 0 : 6);

        var threat = stats.PhysicalAttack / (monster.AssailIntervalMs / 1000.0)
                     + stats.MagicAttack * spellMultiplier / interval;
        var difficulty = stats.MaximumHp / (1 + stats.Ac / 100.0) * Math.Pow(threat, 0.7);
        var expected = 0.6 * Math.Pow(difficulty, 0.77) * areaBonus * tier;

        ((double)monster.ExpReward).Should().BeApproximately(expected, expected * 0.01);
    }

    //a monster only casts the attack spell of its own element, so without all four some would never attack with spells
    [Test]
    public void DeepCthonicMonsters_ShouldHaveAnAttackSpellForEveryElement()
    {
        var monsters = World.Get<ISimpleCache<MonsterTemplate>>();
        monsters.ForceLoad();

        var casters = monsters.Where(monster => monster.SpellTemplateKeys.Contains("ard_sal")).ToList();
        casters.Should().NotBeEmpty();

        foreach (var monster in casters)
        {
            monster.SpellTemplateKeys.Should().Contain(["ard_sal", "ard_athar", "ard_creag", "ard_srad"], monster.TemplateKey);
            monster.SpellTemplateKeys.Should().OnlyHaveUniqueItems(monster.TemplateKey);
        }
    }

    [Test]
    public void HouseMacabreMonsters_ShouldCastMorSpells()
    {
        var monsters = World.Get<ISimpleCache<MonsterTemplate>>();
        monsters.ForceLoad();

        var templates = monsters.Where(monster => monster.TemplateKey.StartsWith("hm", StringComparison.Ordinal)).ToList();
        templates.Should().HaveCount(13);

        foreach (var template in templates)
            template.SpellTemplateKeys.Should().Contain(["mor_sal", "mor_athar", "mor_creag", "mor_srad"], template.TemplateKey);
    }

    //the bosses keep their fast spells
    [Test]
    [Arguments("ew13GoblinChief", 14, 8)]
    [Arguments("hearthGrimlockQueen", 14, 8)]
    [Arguments("giantMantis", 20, 10)]
    [Arguments("corruptedWolf", 14, 12)]
    [Arguments("sw8Dragon", 12, 8)]
    [Arguments("hmQualgeist", 12, 15)]
    [Arguments("cryptTerror", 14, 6)]
    [Arguments("gardenTerror", 14, 6)]
    [Arguments("nightTerror", 14, 6)]
    [Arguments("hearthGrimlockWarrior", 12, 18)]
    [Arguments("shallowGrimlockWorker", 12, 20)]
    [Arguments("mummy6", 12, 18)]
    [Arguments("scarletbeetle1", 12, 21)]
    [Arguments("guardianOfPorteForest", 20, 18)]
    [Arguments("karl2Crab", 12, 21)]
    [Arguments("ew14Hobgoblin", 12, 21)]
    [Arguments("ew13GoblinWarrior", 12, 26)]
    public void Monsters_ShouldNoticeAndCastAtTheirOwnPace(string monsterKey, int aggroRange, int spellSeconds)
    {
        var monster = World.Get<ISimpleCache>().Get<MonsterTemplate>(monsterKey);
        monster.AggroRange.Should().Be(aggroRange);
        monster.SpellIntervalMs.Should().Be(spellSeconds * 1000);
    }

    [Test]
    [Arguments("qualgeist", 5)]
    [Arguments("scarletbeetle", 5)]
    [Arguments("bonecollector", 6)]
    public void CthonicMonsters_ShouldGetTougherEveryFloor(string monster, int firstFloor)
    {
        for (var floor = firstFloor; floor < 10; floor++)
        {
            var current = World.Get<ISimpleCache>().Get<MonsterTemplate>($"{monster}{floor}").StatSheet;
            var next = World.Get<ISimpleCache>().Get<MonsterTemplate>($"{monster}{floor + 1}").StatSheet;

            next.MaximumHp.Should().BeGreaterThan(current.MaximumHp, $"{monster} {floor + 1} should have more health");
            next.Ac.Should().BeLessThan(current.Ac, $"{monster} {floor + 1} should have better armor");
        }
    }
}
