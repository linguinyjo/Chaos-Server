#region
using System.Text;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry;
using Chaos.Models.World;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming a Druid: Coibhi, hidden in the Druid Circle, sends a monk after a corrupted wolf. Its trail leads through
///     Shinewood 9 and 10, and it attacks in 11. Aoife makes the change for Coibhi's letter. Donnan starts it, but doesn't say who to look for
/// </summary>
[NotInParallel]
public sealed class PathOfTheDruidTests
{
    private const string QUEST = "pathOfTheDruid";
    private const string LETTER = "monkLetterOfRecommendation";
    private const string WOLF = "corruptedWolf";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static MapInstance GetMap(string key) => World.Get<ISimpleCache>().Get<MapInstance>(key);

    private static string StageOf(TestPlayer player) => World.Get<QuestService>().GetStage(player.Aisling, QUEST);

    private static List<Monster> Wolves() => GetMap("shinewoodForest11").GetEntities<Monster>().Where(m => m.Template.TemplateKey == WOLF).ToList();

    private static void GoTo(TestPlayer player, string map, int x, int y)
    {
        player.Aisling.TraverseMap(GetMap(map), new Point(x, y));
        player.WaitForMap(map);
        player.WalkOn(map, x, y);
    }

    [Test]
    public void TheWholeQuest_ShouldFollowTheTrail_AndMakeAMonkADruid()
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Monk);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        var coibhi = GetMap("druidCircle").GetEntities<Merchant>().Single(npc => npc.Template.TemplateKey == "coibhi");

        player.Click(World.CreateNpc(player.Aisling.MapInstance, "donnan"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.LastDialog.Should().Contain("<I want to become a Druid>").And.Contain("<I want to become a Disciple>");
        player.Pick("I want to become a Druid");
        player.Pick("I will serve the balance");
        StageOf(player).Should().Be("findTheDruids");

        //the spots mean nothing yet
        GoTo(player, "shinewoodForest9", 28, 39);
        GoTo(player, "shinewoodForest11", 88, 53);
        StageOf(player).Should().Be("findTheDruids");
        Wolves().Should().BeEmpty();

        player.Click(coibhi);
        player.Next(3);
        player.LastDialog.Should().Contain("one great tree");
        StageOf(player).Should().Be("theLoneTree");

        //the trail can't be skipped
        GoTo(player, "shinewoodForest10", 42, 14);
        GoTo(player, "shinewoodForest11", 88, 53);
        StageOf(player).Should().Be("theLoneTree");
        Wolves().Should().BeEmpty();
        player.Click(coibhi);
        player.LastDialog.Should().Contain("one great tree");

        GoTo(player, "shinewoodForest9", 28, 39);
        player.LastDialog.Should().Contain("lone tree");
        player.Next();
        player.LastDialog.Should().Contain("hollow stump");
        StageOf(player).Should().Be("theHollowStump");
        player.Click(coibhi);
        player.LastDialog.Should().EndWith("Follow it.");

        GoTo(player, "shinewoodForest10", 42, 14);
        player.Next();
        player.LastDialog.Should().Contain("east");
        StageOf(player).Should().Be("endItsPain");
        player.Click(coibhi);
        player.LastDialog.Should().EndWith("Follow it.");

        GoTo(player, "shinewoodForest11", 88, 53);
        player.WalkOn("shinewoodForest11", 88, 54);
        player.Events.Should().Contain("The Corrupted Wolf leaps out from behind the hollow stump!");
        var wolf = Wolves().Should().ContainSingle().Subject;
        wolf.Script.OnAttacked(player.Aisling, 100);
        wolf.Script.OnDeath();
        StageOf(player).Should().Be("returnToTheCircle");

        player.Click(coibhi);
        player.Next(2);
        player.Count(LETTER).Should().Be(1);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Monk);

        //Coibhi writes another if it gets lost
        player.Drop(LETTER, 1);
        player.Click(coibhi);
        player.Count(LETTER).Should().Be(1);

        player.Click(World.CreateNpc(player.Aisling.MapInstance, "aoife"));
        player.Pick("Path of the Druid");
        player.Next();
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Druid");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Druid);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
        player.Animations.Should().ContainSingle(animation => animation == 50, "the class change shows it, not the quest as well");

        //the player has to follow the clues: nobody names the part of the forest
        player.Dialogs.Should().NotContain(dialog => dialog.Contains("Forest 9") || dialog.Contains("Forest 1"));

        //Coibhi goes back to the usual pages
        player.Click(coibhi);
        player.LastDialog.Should().Contain("ancient order known as the Druids");
    }

    [Test]
    [Arguments("shinewoodForest9", 1, 10)]
    [Arguments("shinewoodForest10", 29, 48)]
    [Arguments("shinewoodForest11", 38, 98)]
    public void EverySpot_ShouldBeReachable(string key, int x, int y)
    {
        var map = GetMap(key);
        var quest = World.Get<QuestRegistry>().Quests.Single(q => q.Data.TemplateKey == QUEST);

        var tiles = quest.Data.Steps.SelectMany(step => step.Map == key ? step.Tiles : step.Summon?.Map == key ? step.Summon.Tiles.Append(step.Summon.At) : [])
                         .ToList();
        tiles.Should().NotBeEmpty();

        var reached = new HashSet<Point> { new(x, y) };
        var queue = new Queue<Point>(reached);

        while (queue.TryDequeue(out var tile))
            foreach (var next in new Point[] { new(tile.X + 1, tile.Y), new(tile.X - 1, tile.Y), new(tile.X, tile.Y + 1), new(tile.X, tile.Y - 1) })
                if (map.IsWithinMap(next) && !map.IsWall(next) && reached.Add(next))
                    queue.Enqueue(next);

        reached.Should().Contain(tiles);
    }
}
