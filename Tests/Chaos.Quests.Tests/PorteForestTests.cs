#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Scripting.QuestScripts.PorteForest;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Porte Forest, from Goran's story to Rennie, and easing her father's suffering with her ring
/// </summary>
[NotInParallel]
public sealed class PorteForestTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static QuestService Quests => World.Get<QuestService>();

    private static Quest PorteForest
    {
        get
        {
            World.Get<QuestRegistry>()
                 .TryGetQuest("porteForest", out var quest)
                 .Should()
                 .BeTrue();

            return quest!;
        }
    }

    private sealed record Suomi(TestPlayer Player, Merchant Goran, Merchant Torbjorn, Merchant Bertil, Merchant Rennie, Merchant Lureca);

    private static Suomi CreateSuomi(int level = 30)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level, BaseClass.Warrior);
        player.Aisling.UserStatSheet.SetMaxWeight(100);

        //standing on the map, as Torbjorn's spoken shop looks around it for the closest shopkeeper
        Merchant Stand(string key)
        {
            var npc = World.CreateNpc(map, key);
            map.SimpleAdd(npc);

            return npc;
        }

        return new Suomi(
            player,
            Stand("goran"),
            Stand("torbjorn"),
            Stand("bertil"),
            Stand("rennie"),
            Stand("lureca"));
    }

    private static void HearTheStory(Suomi suomi)
    {
        suomi.Player.Click(suomi.Goran);
        suomi.Player.Pick("Porte Forest");
        suomi.Player.Next(PorteForest.Data.Start.Pages.Count - 1);
        suomi.Player.Pick("What happened next?");
        suomi.Player.Next();
    }

    //everything up to the summit: the story, Torbjorn, his trent roots and the pendant
    private static void ReachTheSummit(Suomi suomi)
    {
        var player = suomi.Player;
        HearTheStory(suomi);

        suomi.Torbjorn.Script.OnPublicMessage(player.Aisling, "What do you know of porte forest?");
        player.Next(2);

        player.Give("trentRoot", 3);
        player.Click(suomi.Torbjorn);
        player.Pick("Porte Forest");
        player.Next(4);

        player.WalkOn("porteForest4R", 11, 37);
        player.Next();
    }

    [Test]
    public void PorteForest_ShouldBePlayedFromGoranToRennie()
    {
        var suomi = CreateSuomi();
        var player = suomi.Player;
        var quest = PorteForest;

        HearTheStory(suomi);
        Quests.GetStage(player.Aisling, quest).Should().Be("askTorbjorn");

        //Torbjorn only answers to the forest's name
        suomi.Torbjorn.Script.OnPublicMessage(player.Aisling, "hello");
        Quests.GetStage(player.Aisling, quest).Should().Be("askTorbjorn");
        suomi.Torbjorn.Script.OnPublicMessage(player.Aisling, "Tell me about PORTE FOREST");
        player.Next(2);
        Quests.GetStage(player.Aisling, quest).Should().Be("bringRoots");

        player.Click(suomi.Torbjorn);
        player.Pick("Porte Forest");
        player.LastDialog.Should().Contain("Still no trent roots");
        player.LastDialog.Should().NotContain("Ask about Porte Forest");

        player.Give("trentRoot", 3);
        player.Click(suomi.Torbjorn);
        player.Pick("Porte Forest");
        player.Next(4);
        player.Count("trentRoot").Should().Be(0);
        Quests.GetStage(player.Aisling, quest).Should().Be("findPendant");

        //now he tells what he knows whenever asked
        player.Click(suomi.Torbjorn);
        player.LastDialog.Should().Contain("<Ask about Porte Forest>");

        player.WalkOn("porteForest4R", 11, 37);
        player.Next();
        player.Count("turucPendant").Should().Be(1);
        Quests.GetStage(player.Aisling, quest).Should().Be("killMantis");

        //the summit only opens while the mantis waits
        player.WalkOn("porteForestPeakWaitingRoom", 4, 0);
        player.WaitForMap("porteForestPeak");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("porteForestPeak");

        player.Kill("giantMantis");
        player.WaitForMap("giantMantisUnderGround");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().BeEquivalentTo("giantMantisUnderGround");
        Quests.GetStage(player.Aisling, quest).Should().Be("meetRennie");

        player.Click(suomi.Rennie);
        player.Pick("Porte Forest");
        player.Next(2);

        Quests.HasCompleted(player.Aisling, "porteForest").Should().BeTrue();
        player.Count("tristarRing").Should().Be(1);
        player.Count("turucPendant").Should().Be(0);
        player.Aisling.Legend.ContainsKey("porteForest").Should().BeTrue();
        player.WaitForMap("porteForestShop");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("porteForestShop");

        player.Click(suomi.Goran);
        player.LastDialog.Should().NotContain("Porte Forest");
    }

    [Test]
    public void Summit_ShouldBeClosed_UntilThePendantIsFound()
    {
        var suomi = CreateSuomi();
        HearTheStory(suomi);

        suomi.Player.WalkOn("porteForestPeakWaitingRoom", 4, 0);

        suomi.Player.LastDialog.Should().EndWith("An unknown force blocks you from entering.");
        suomi.Player.Aisling.MapInstance.LoadedFromInstanceId.Should().NotBe("porteForestPeak");
    }

    [Test]
    public void Pendant_ShouldOnlyBeFound_AfterTorbjornTellsOfIt()
    {
        var suomi = CreateSuomi();
        HearTheStory(suomi);

        suomi.Player.WalkOn("porteForest4R", 11, 37);

        suomi.Player.Count("turucPendant").Should().Be(0);
        Quests.GetStage(suomi.Player.Aisling, PorteForest).Should().Be("askTorbjorn");
    }

    [Test]
    [Arguments(20, false)]
    [Arguments(21, true)]
    [Arguments(40, true)]
    [Arguments(41, false)]
    public void Goran_ShouldTellTheStory_ToLevels21To40(int level, bool tells)
    {
        var suomi = CreateSuomi(level);

        suomi.Player.Click(suomi.Goran);

        suomi.Player.LastDialog.Contains("<Porte Forest>").Should().Be(tells);
    }

    [Test]
    public void Bertil_ShouldMakeATarp_OnlyInTheDeepWood()
    {
        var suomi = CreateSuomi();
        var player = suomi.Player;
        player.Aisling.Gold = 20_000;
        player.Give("silverFur", 2);

        //before Torbjorn's directions she doesn't take the order
        var shown = player.Dialogs.Count;
        suomi.Bertil.Script.OnPublicMessage(player.Aisling, "can you make me a tarp?");
        player.Dialogs.Count.Should().Be(shown);

        ReachTheSummit(suomi);
        suomi.Bertil.Script.OnPublicMessage(player.Aisling, "can you make me a tarp?");
        player.LastDialog.Should().Contain("special Tarps");
        player.Next(2);
        player.Pick("Yes please, I have the stuff");

        player.Count("silverFurTarp").Should().Be(1);
        player.Count("silverFur").Should().Be(0);
        player.Aisling.Gold.Should().Be(10_000);
    }

    [Test]
    public void Lureca_ShouldTakeTheRing_ForExperience()
    {
        var suomi = CreateSuomi();
        var player = suomi.Player;

        //nothing to give her before Rennie is saved
        player.Click(suomi.Lureca);
        player.LastDialog.Should().NotContain("<Ease the Suffering>");

        player.Aisling.Trackers.Enums.Set(PorteForestQuestStatus.Completed);
        player.Give("tristarRing");
        var before = player.Aisling.UserStatSheet.TotalExp;

        player.Click(suomi.Lureca);
        player.Pick("Ease the Suffering");
        player.Pick("She gave me this ring to give to you");
        player.Click(suomi.Lureca);
        player.Pick("Ease the Suffering");
        player.Next();

        Quests.HasCompleted(player.Aisling, "easedTheSuffering").Should().BeTrue();
        player.Count("tristarRing").Should().Be(0);
        (player.Aisling.UserStatSheet.TotalExp - before).Should().Be(200_000);
        player.Aisling.Legend.ContainsKey("easedTheSuffering").Should().BeTrue();
    }

    [Test]
    [Arguments(PorteForestQuestStatus.SpokenToTorbjorn, "bringRoots")]
    [Arguments(PorteForestQuestStatus.FoundThePendant, "killMantis")]
    [Arguments(PorteForestQuestStatus.KilledTheMantis, "meetRennie")]
    [Arguments(PorteForestQuestStatus.Completed, Quest.COMPLETED)]
    public void Progress_ShouldBeCarriedOverFromTheScriptedVersion(PorteForestQuestStatus status, string stage)
    {
        var suomi = CreateSuomi();
        suomi.Player.Aisling.Trackers.Enums.Set(status);

        Quests.GetStage(suomi.Player.Aisling, PorteForest).Should().Be(stage);
    }

    [Test]
    public void EasedSuffering_ShouldBeCarriedOverFromTheScriptedVersion()
    {
        var suomi = CreateSuomi();
        suomi.Player.Aisling.Trackers.Enums.Set(EasedSufferingQuestStatus.Completed);

        Quests.HasCompleted(suomi.Player.Aisling, "easedTheSuffering").Should().BeTrue();
    }
}
