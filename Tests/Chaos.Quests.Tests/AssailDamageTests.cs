#region
using System.Text;
using Chaos.Geometry;
using Chaos.Geometry.Abstractions.Definitions;
using Chaos.Models.Data;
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
    private static (int Attack, int Damage) Swing(int enchantLevel)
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

        aisling.TryUseSkill(World.Get<ISkillFactory>().Create("assail")).Should().BeTrue();

        return (aisling.UserStatSheet.EffectivePhysicalAttack, 100_000 - monster.StatSheet.CurrentHp);
    }

    [Test]
    public void EveryEnchantShouldMakeAWeaponHitHarder()
    {
        var swings = Enumerable.Range(0, ItemEnchanter.MAX_LEVEL + 1)
                               .Select(Swing)
                               .ToList();

        swings.Select(swing => swing.Damage).Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        swings[0].Attack.Should().Be(160);
        swings[11].Attack.Should().Be(264);
        swings[16].Attack.Should().Be(344);
    }
}
