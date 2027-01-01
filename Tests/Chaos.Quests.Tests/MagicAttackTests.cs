#region
using System.Text;
using Chaos.Geometry;
using Chaos.Models.Data;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Magic attack counts for more in stronger spells
/// </summary>
[NotInParallel]
public sealed class MagicAttackTests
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

    private static int Cast(string spellKey, int magicAttack, byte spellLevel = 0, int intelligence = 100)
    {
        var map = World.CreateMap();
        var aisling = World.CreatePlayer(map, 50).Aisling;
        aisling.UserStatSheet.AddBonus(new Attributes { Int = intelligence - aisling.StatSheet.EffectiveInt, MagicAttack = magicAttack, MaximumMp = 10_000 });
        aisling.UserStatSheet.SetMp(10_000);
        aisling.UserStatSheet.SetHp(100);

        var monster = World.Get<IMonsterFactory>().Create("common_rat", map, new Point(aisling.X + 1, aisling.Y));
        map.SimpleAdd(monster);
        monster.StatSheet.AddBonus(new Attributes { MaximumHp = 100_000, Ac = -monster.StatSheet.EffectiveAc });
        monster.StatSheet.SetHp(100_000);

        var spell = World.Get<ISpellFactory>().Create(spellKey);
        spell.Level = spellLevel;
        aisling.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();
        aisling.TryUseSpell(spell, monster.Id).Should().BeTrue();

        return 100_000 - monster.StatSheet.CurrentHp;
    }

    [Test]
    [Arguments("beag_sal")]
    [Arguments("ard_sal")]
    public void SpellLevelsShouldRaiseDamageByHalf(string spellKey)
    {
        double untrained = Cast(spellKey, 200);

        (Cast(spellKey, 200, 50) / untrained).Should().BeApproximately(1.25, 0.02);
        (Cast(spellKey, 200, 100) / untrained).Should().BeApproximately(1.5, 0.02);
    }

    [Test]
    public void SpellsShouldNeverBeResistedAtFullAccuracy()
    {
        //with a 1 in 100 chance to resist, 1000 casts would all land only 1 in 23,000 times
        for (var i = 0; i < 1000; i++)
            Cast("beag_sal", 0).Should().BePositive();
    }

    [Test]
    [Arguments("beag_sal", 0.5)]
    [Arguments("beag_sal_lamh", 0.5)]
    [Arguments("sal", 1.5)]
    [Arguments("mor_sal", 2)]
    [Arguments("ard_sal", 3)]
    public void StrongerSpellsShouldGainMoreFromMagicAttack(string spellKey, double times)
    {
        var without = Cast(spellKey, 0);
        var with = Cast(spellKey, 1200);
        var normal = (Cast("sal", 1200) - Cast("sal", 0)) / 1.5;

        without.Should().BePositive();
        ((double)(with - without) / normal).Should().BeApproximately(times, 0.02);
    }

    [Test]
    public void IntShouldRaiseMagicAttackTwiceAsMuch_ForPlayersAsForMonsters()
    {
        //1% for each int: magic attack counts 3 times at 200 int and twice at 100 int
        Gain(Cast("sal", 1000, 0, 200), Cast("sal", 0, 0, 200), Cast("sal", 1000), Cast("sal", 0)).Should().BeApproximately(3 / 2.0, 0.01);

        //0.5% for each int: twice at 200 int and 1.5 times at 100 int
        Gain(CastByMonster(1000, 200), CastByMonster(0, 200), CastByMonster(1000, 100), CastByMonster(0, 100))
            .Should().BeApproximately(2 / 1.5, 0.01);

        static double Gain(int highWith, int highWithout, int lowWith, int lowWithout)
            => (highWith - highWithout) / (double)(lowWith - lowWithout);

        static int CastByMonster(int magicAttack, int intelligence)
        {
            var map = World.CreateMap();
            var target = World.CreatePlayer(map, 50).Aisling;
            target.UserStatSheet.AddBonus(new Attributes { MaximumHp = 100_000, Ac = -target.StatSheet.EffectiveAc });
            target.UserStatSheet.SetHp(100_000);

            var monster = World.Get<IMonsterFactory>().Create("common_rat", map, new Point(target.X + 1, target.Y));
            map.SimpleAdd(monster);

            monster.StatSheet.AddBonus(
                new Attributes
                {
                    Int = intelligence - monster.StatSheet.EffectiveInt,
                    MagicAttack = magicAttack - monster.StatSheet.EffectiveMagicAttack,
                    MaximumMp = 10_000
                });
            monster.StatSheet.SetMp(10_000);

            monster.TryUseSpell(World.Get<ISpellFactory>().Create("sal"), target.Id).Should().BeTrue();

            return 100_000 - target.StatSheet.CurrentHp;
        }
    }
}
