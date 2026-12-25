#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Scripting.QuestScripts.FromTheHeart;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     From the Heart, as far as it is written: Marlin's message, Jean, the faerie in the garden, and the way through the
///     maze below Loures Castle
/// </summary>
[NotInParallel]
public sealed class FromTheHeartTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static QuestService Quests => World.Get<QuestService>();

    private static string Stage(TestPlayer player) => Quests.GetStage(player.Aisling, "fromTheHeart");

    private sealed record Loures(TestPlayer Player, Merchant Marlin, Merchant Jean);

    private static Loures CreateLoures(int level = 12)
    {
        var map = World.CreateMap();

        return new Loures(World.CreatePlayer(map, level, BaseClass.Warrior), World.CreateNpc(map, "marlin"), World.CreateNpc(map, "jean"));
    }

    private static void TakeTheMessage(Loures loures)
    {
        loures.Player.Click(loures.Marlin);
        loures.Player.Pick("From the Heart");
        loures.Player.Next();
        loures.Player.Pick("I will give the message to Bella");
        loures.Player.Next();
    }

    private static void AskJean(Loures loures)
    {
        loures.Player.Click(loures.Jean);
        loures.Player.Pick("From the Heart");
        loures.Player.Pick("Do you love Bella?");
        loures.Player.Next();
    }

    //waits at the red scarf, and sets down faerie wine if asked to
    private static void WaitAtTheScarf(TestPlayer player, bool setDownWine)
    {
        player.WalkOn("enchantedGarden", 80, 7);
        player.Pick("Wait");
        player.Pick(setDownWine ? "Yes" : "No");
    }

    [Test]
    public void FromTheHeart_ShouldLeadThroughTheMaze()
    {
        var loures = CreateLoures();
        var player = loures.Player;

        TakeTheMessage(loures);
        Stage(player).Should().Be("askJean");

        //asking where Bella is tells of the faerie, but only his love for her moves the story on
        player.Click(loures.Jean);
        player.Pick("From the Heart");
        player.Pick("Where is Bella?");
        player.Next(4);
        Stage(player).Should().Be("askJean");

        AskJean(loures);
        Stage(player).Should().Be("findFaerie");
        player.Events.Should().Contain("He stares intently at a painting of a faerie");

        player.Give("komadium");
        WaitAtTheScarf(player, true);
        player.Count("komadium").Should().Be(0);
        player.Pick("Have you seen Bella?");
        player.Pick("Where is she now?");
        Stage(player).Should().Be("tellMarlin");

        player.Click(loures.Marlin);
        player.Pick("From the Heart");
        player.Pick("I found a faerie in the garden who said...");
        player.Next(8);
        Stage(player).Should().Be("findBella");
        player.Events.Should().Contain("He nods softly");

        //the shadow under the bed, and the pulse in the maze's stone
        player.WalkOn("loures1FloorBedRoom", 6, 8);
        player.Pick("Feel it");
        player.WaitForMap("chamber2West");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("chamber2West");

        player.WalkOn("chamber2East", 25, 13);
        player.Pick("Touch the stone");
        player.WaitForMap("heartOfStone");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("heartOfStone");

        //coughing breaks the rite off, and it can be tried again
        StepIntoTheCircle(player);
        player.Pick("*coughs*");
        Stage(player).Should().Be("findBella");
        player.Aisling.Legend.ContainsKey("fromTheHeart").Should().BeFalse();

        StepIntoTheCircle(player);
        player.Pick("I will be the moon");
        player.Next(4);

        Quests.HasCompleted(player.Aisling, "fromTheHeart").Should().BeTrue();
        player.Aisling.Legend.TryGetValue("fromTheHeart", out var mark).Should().BeTrue();
        mark!.Text.Should().Be("Small Heart of Moon");
        player.Aisling.UserStatSheet.TotalExp.Should().Be(100000);

        //only once
        var shown = player.Dialogs.Count;
        player.WalkOn("heartOfStone", 8, 8);
        player.Dialogs.Count.Should().Be(shown);

        //one door leads back into the maze, where the stone still lets the player out again
        player.WalkOn("heartOfStone", 1, 7);
        player.WaitForMap("chamber2East");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("chamber2East");

        player.WalkOn("chamber2East", 25, 13);
        player.Pick("Touch the stone");
        player.WaitForMap("heartOfStone");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("heartOfStone");
    }

    private static void StepIntoTheCircle(TestPlayer player)
    {
        player.WalkOn("heartOfStone", 8, 8);
        player.Next(2);
    }

    [Test]
    public void Faerie_ShouldOnlyCome_ForFaerieWine()
    {
        var loures = CreateLoures();
        var player = loures.Player;
        TakeTheMessage(loures);
        AskJean(loures);
        player.Give("komadium");

        //saying no keeps the wine
        WaitAtTheScarf(player, false);
        player.Count("komadium").Should().Be(1);

        player.Drop("komadium", 1);
        WaitAtTheScarf(player, true);
        player.LastDialog.Should().EndWith("You go to take some from your inventory and then realise that you have none.");
        Stage(player).Should().Be("findFaerie");
    }

    [Test]
    public void Scarf_AndMaze_ShouldWaitForTheirSteps()
    {
        var loures = CreateLoures();
        var player = loures.Player;
        TakeTheMessage(loures);

        var shown = player.Dialogs.Count;
        player.WalkOn("enchantedGarden", 80, 7);
        player.WalkOn("loures1FloorBedRoom", 6, 8);
        player.WalkOn("chamber2East", 25, 13);

        player.Dialogs.Count.Should().Be(shown);
    }

    [Test]
    [Arguments(10, false)]
    [Arguments(11, true)]
    [Arguments(40, true)]
    [Arguments(41, false)] //the maze doesn't let anyone in above level 40
    public void Marlin_ShouldAskForHelp_FromLevel11To40(int level, bool asks)
    {
        var loures = CreateLoures(level);

        loures.Player.Click(loures.Marlin);

        loures.Player.LastDialog.Contains("<From the Heart>").Should().Be(asks);
        loures.Player.LastDialog.Should().Contain("<Why were you imprisoned?>");
    }

    [Test]
    [Arguments(FromTheHeartQuestStatus.SpokenToJean, "findFaerie")]
    [Arguments(FromTheHeartQuestStatus.SpokenToFaerie, "tellMarlin")]
    [Arguments(FromTheHeartQuestStatus.SpokenToMarlinAgain, "findBella")]
    public void Progress_ShouldBeCarriedOverFromTheScriptedVersion(FromTheHeartQuestStatus status, string stage)
    {
        var loures = CreateLoures();
        loures.Player.Aisling.Trackers.Enums.Set(status);

        Stage(loures.Player).Should().Be(stage);
    }
}
