#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming a Bard: Erin sends a priest to Mioas in Suomi Tavern, who tells of a wandering Bard. The Bard's lute is
///     buried next to a bench on Karlopos Island. The player keeps it, and Aoife makes the change for Mioas's letter
/// </summary>
[NotInParallel]
public sealed class PathOfTheBardTests
{
    private const string QUEST = "pathOfTheBard";
    private const string LUTE = "wanderersLute";
    private const string LETTER = "priestLetterOfRecommendation";
    private const string ISLAND = "karlopos3A";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player, string quest = QUEST)
        => World.Get<QuestService>()
                .GetStage(player.Aisling, quest);

    private static void AskErin(TestPlayer player, string path, string answer)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "erin"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.LastDialog.Should().Contain($"<I want to become a {path}>");
        player.Pick($"I want to become a {path}");
        player.Pick(answer);
    }

    private static void Ask(TestPlayer player, Merchant npc, int pages)
    {
        player.Click(npc);
        player.Pick("Path of the Bard");
        player.Next(pages);
    }

    //a priest who has to find the bench
    private static (TestPlayer Player, Merchant Mioas) StartSearch()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Priest);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        var mioas = World.CreateNpc(map, "mioas");

        //the sand is just sand to anyone who hasn't heard the story
        player.WalkOn(ISLAND, 31, 26);
        player.Dialogs.Should().BeEmpty();

        AskErin(player, "Bard", "I will go and listen");
        Ask(player, mioas, 4);
        StageOf(player).Should().Be("digUpTheLute");

        return (player, mioas);
    }

    [Test]
    public void TheWholeQuest_ShouldMakeAPriestABard_WhoKeepsTheLute()
    {
        (var player, var mioas) = StartSearch();

        player.WalkOn(ISLAND, 31, 26);
        player.LastDialog.Should().Contain("sticking out of the sand");
        player.Pick("Leave it alone");
        player.Count(LUTE).Should().Be(0);

        player.WalkOn(ISLAND, 31, 26);
        player.Pick("Dig it up");
        player.LastDialog.Should().Contain("old lute");
        player.Count(LUTE).Should().Be(1);

        //there is only one
        player.WalkOn(ISLAND, 31, 26);
        player.Count(LUTE).Should().Be(1);

        Ask(player, mioas, 2);
        player.Count(LUTE).Should().Be(1);
        player.Count(LETTER).Should().Be(1);

        Ask(player, World.CreateNpc(player.Aisling.MapInstance, "aoife"), 1);
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Bard");
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Bard);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Count(LETTER).Should().Be(0);

        //they can play it straight away
        EquipLute(player).Should().BeTrue();
    }

    [Test]
    public void ALostLute_ShouldBeInTheSandAgain()
    {
        (var player, var mioas) = StartSearch();
        player.WalkOn(ISLAND, 31, 26);
        player.Pick("Dig it up");
        player.Drop(LUTE, 1);

        Ask(player, mioas, 0);
        player.LastDialog.Should().Contain("look in the sand");
        StageOf(player).Should().Be("returnToMioas");

        player.WalkOn(ISLAND, 31, 26);
        player.Count(LUTE).Should().Be(1);
    }

    [Test]
    public void ChoosingBishopInstead_ShouldGiveUpTheLute()
    {
        (var player, _) = StartSearch();
        player.WalkOn(ISLAND, 31, 26);
        player.Pick("Dig it up");
        EquipLute(player).Should().BeFalse();

        AskErin(player, "Bishop", "I will serve the Church");

        player.Count(LUTE).Should().Be(0);
        StageOf(player, "pathOfTheBishop").Should().Be("visitMilethChurch");

        AskErin(player, "Bard", "I will go and listen");
        StageOf(player).Should().Be("hearTheTale");
    }

    [Test]
    [Arguments(74, 21, 10, 14, 74, 22)]
    [Arguments(81, 15, 14, 4, 82, 15)]
    public void SuomiTavern_ShouldHaveTwoDoors_AndMioasInside(int doorX, int doorY, int exitX, int exitY, int outX, int outY)
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Priest);

        player.WalkOn("suomiVillage", doorX, doorY);
        player.WaitForMap("suomiTavern");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("suomiTavern");

        player.Aisling
              .MapInstance
              .GetEntities<Merchant>()
              .Should()
              .ContainSingle(merchant => merchant.Template.TemplateKey == "mioas");

        player.WalkOn("suomiTavern", exitX, exitY);
        player.WaitForMap("suomiVillage");
        (player.Aisling.X, player.Aisling.Y).Should().Be((outX, outY));
    }

    //uses the lute from the bag, as a double click would
    private static bool EquipLute(TestPlayer player)
    {
        player.Aisling
              .Inventory
              .First(item => item.Template.TemplateKey == LUTE)
              .Script
              .OnUse(player.Aisling);

        return player.Aisling.Equipment.Any(item => item.Template.TemplateKey == LUTE);
    }
}
