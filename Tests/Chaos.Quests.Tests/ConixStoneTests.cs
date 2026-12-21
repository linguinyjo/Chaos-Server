#region
using Chaos.DarkAges.Definitions;
using Chaos.Scripting.QuestScripts.ConixStones;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The Pravat caves: Phailin gives experience for conix stones, and the goblin alliance is switched off
/// </summary>
[NotInParallel]
public sealed class ConixStoneTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    public void Phailin_ShouldGiveExperienceForEveryStone()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 30, BaseClass.Warrior);
        var phailin = World.CreateNpc(map, "phailin");
        player.Give("conixStone", 3);

        var exp = player.Aisling.UserStatSheet.TotalExp;
        player.Click(phailin);
        player.Pick("Conix stones");
        player.Pick("I have some here");

        player.Count("conixStone").Should().Be(0);
        (player.Aisling.UserStatSheet.TotalExp - exp).Should().Be(3 * ConixStonesScript.EXP_PER_STONE);

        //and again, as often as the player likes
        player.Give("conixStone");
        player.Click(phailin);
        player.Pick("Conix stones");
        player.Pick("I have some here");
        player.Count("conixStone").Should().Be(0);
    }

    [Test]
    public void Phailin_ShouldSayIfThePlayerHasNoStones()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 30, BaseClass.Warrior);

        player.Click(World.CreateNpc(map, "phailin"));
        player.Pick("Conix stones");
        player.Pick("I have some here");

        player.LastDialog.Should().Be("Phailin: You return to me empty handed?");
    }

    [Test]
    [Arguments(20, false)]
    [Arguments(21, true)]
    [Arguments(40, true)]
    [Arguments(41, false)]
    public void Trade_ShouldOnlyBeOfferedFromLevel21To40(int level, bool isOffered)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level, BaseClass.Warrior);
        player.Click(World.CreateNpc(map, "phailin"));

        if (!player.LastDialog.Contains("<Conix stones>"))
        {
            isOffered.Should().BeFalse();

            return;
        }

        player.Pick("Conix stones");
        player.LastDialog.Contains("<I have some here>").Should().Be(isOffered);
    }

    [Test]
    public void Ozkan_ShouldNotOfferTheGoblinAlliance()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 30, BaseClass.Warrior);

        player.Click(World.CreateNpc(map, "ozkan"));
        player.LastDialog.Should().NotContain("Goblin alliance");
    }
}
