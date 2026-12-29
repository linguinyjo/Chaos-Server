#region
using System.Text.Json;
using System.Text.RegularExpressions;
using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Filippo's Tower Maze in Oren: the right way through each floor, the wrong turns that send you back to the start, and
///     the prize at the end, a bandanna for men and a scarf for women
/// </summary>
[NotInParallel]
public sealed partial class OrenTowerMazeTests
{
    private static QuestWorld World = null!;

    private static readonly string Instances = Path.Combine(
        QuestWorld.RepositoryRoot,
        "Data",
        "Configuration",
        "MapInstances",
        "orenIsland");

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [GeneratedRegex(@"^(\w+):\((\d+), *(\d+)\)$")]
    private static partial Regex DestinationPattern();

    //every warp of a map, from its source tile to where it leads
    private static Dictionary<(int, int), string> Warps(string instance)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Instances, instance, "reactors.json")));

        return json.RootElement
                   .EnumerateArray()
                   .Where(reactor => reactor.GetProperty("scriptVars").TryGetProperty("warp", out _))
                   .ToDictionary(
                       reactor =>
                       {
                           var numbers = Regex.Matches(reactor.GetProperty("source").GetString()!, @"\d+");

                           return (int.Parse(numbers[0].Value), int.Parse(numbers[1].Value));
                       },
                       reactor => reactor.GetProperty("scriptVars")
                                         .GetProperty("warp")
                                         .GetProperty("destination")
                                         .GetString()!);
    }

    private static (string Map, int X, int Y) Parse(string destination)
    {
        var match = DestinationPattern().Match(destination);
        match.Success.Should().BeTrue(destination);

        return (match.Groups[1].Value, int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value));
    }

    [Test]
    public void TheRightWay_ShouldLeadFromTheCityToTheTopAndBackToFilippo()
    {
        //the way through, as vorlof.com gives it, with the doorway itself where it gives the tile in front of a door
        (string Map, int X, int Y)[] route =
        [
            ("orenIslandCity", 35, 50), ("orenTower11", 0, 16), ("orenTower21", 5, 7), ("orenTower12", 0, 3), ("orenTower22", 9, 0),
            ("orenTower13", 16, 0), ("orenTower23", 5, 7), ("orenTower14", 0, 3), ("orenTower24", 9, 0), ("orenTower31", 37, 38),
            ("orenTower31", 0, 4), ("orenTower41", 26, 1)
        ];

        string[] expected =
        [
            "orenTower11", "orenTower21", "orenTower12", "orenTower22", "orenTower13", "orenTower23", "orenTower14", "orenTower24",
            "orenTower31", "orenTower31", "orenTower41", "orenTower11"
        ];

        for (var i = 0; i < route.Length; i++)
        {
            var step = route[i];
            Warps(step.Map)
                .Should()
                .ContainKey((step.X, step.Y), $"{step.Map} should have a warp at ({step.X}, {step.Y})");

            Parse(Warps(step.Map)[(step.X, step.Y)])
                .Map
                .Should()
                .Be(expected[i], $"the warp at {step.Map} ({step.X}, {step.Y}) leads on");
        }
    }

    [Test]
    public void EveryWrongTurn_ShouldGoBackToTheStart_OrOutOfTheMaze()
    {
        string[] floors = ["orenTower12", "orenTower13", "orenTower14", "orenTower21", "orenTower22", "orenTower23", "orenTower24", "orenTower31"];
        string[] forward = ["orenTower12", "orenTower13", "orenTower14", "orenTower22", "orenTower23", "orenTower24", "orenTower31", "orenTower41"];

        foreach (var floor in floors)
        {
            var leads = Warps(floor).Values.Select(destination => Parse(destination).Map).ToList();

            //one way on, and every other warp goes back to the start or out to Filippo, or inside 3-1 to its stairs
            leads.Where(map => forward.Contains(map) && (map != floor))
                 .Distinct()
                 .Should()
                 .HaveCount(1, $"{floor} should have one way on");

            leads.Where(map => !forward.Contains(map) || (map == floor))
                 .Should()
                 .OnlyContain(map => (map == "orenTower21") || (map == "orenTower11") || (map == floor), floor);
        }
    }

    [Test]
    public void Filippo_ShouldOnlyOfferTheMaze_FromLevel11()
    {
        World.Get<QuestRegistry>()
             .TryGetQuest("orenTowerMaze", out var quest)
             .Should()
             .BeTrue();

        var map = World.CreateMap();
        var filippo = World.CreateNpc(map, "filippo");
        var quests = World.Get<QuestService>();

        quests.Start(World.CreatePlayer(map, 10).Aisling, quest!).Should().BeFalse();
        quests.Start(World.CreatePlayer(map, 11).Aisling, quest!).Should().BeTrue();

        var tooLow = World.CreatePlayer(map, 10);
        tooLow.Click(filippo);
        tooLow.LastDialog.Should().NotContain("Tower Maze");
    }

    [Test]
    [Arguments(Gender.Male, "Red Pirate Bandanna", "Red Pirate Scarf")]
    [Arguments(Gender.Female, "Red Pirate Scarf", "Red Pirate Bandanna")]
    public void FinishingTheMaze_ShouldGiveTheHatForYourGender(Gender gender, string hat, string otherHat)
    {
        World.Get<QuestRegistry>()
             .TryGetQuest("orenTowerMaze", out var quest)
             .Should()
             .BeTrue();

        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 20);
        player.Aisling.Gender = gender;
        player.Aisling.UserStatSheet.SetMaxWeight(100);
        var filippo = World.CreateNpc(map, "filippo");

        player.Click(filippo);
        player.Pick(quest!.Data.Start.OptionText!);
        player.Next(quest.Data.Start.Pages.Count - 1);
        player.Pick("Piece of cake.");
        player.Next(quest.Data.Start.Choices[0].Pages.Count - 1);

        //the top of the tower also takes you back down to Filippo
        player.WalkOn("orenTower41", 26, 1);
        player.WaitForMap("orenTower11");

        player.Click(filippo);
        player.Pick(quest.Data.Title);
        player.Next(quest.Data.Steps[1].Pages.Count - 1);

        //in the bag, and nothing in the bank
        player.Aisling.Inventory.CountOf(hat).Should().Be(1);
        (player.Aisling.Inventory.CountOf(otherHat) + player.Aisling.Bank.CountOf(otherHat) + player.Aisling.Bank.CountOf(hat)).Should().Be(0);
    }
}
