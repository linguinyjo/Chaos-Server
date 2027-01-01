#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming an Assassin: Dislaidir, on the road to House Macabre, hands out a bottle for the blood of four monsters, one at
///     a time. Aoife makes the change for their letter
/// </summary>
[NotInParallel]
public sealed class PathOfTheAssassinTests
{
    private const string QUEST = "pathOfTheAssassin";
    private const string BOTTLE = "emptyBloodBottle";
    private const string LETTER = "rogueLetterOfRecommendation";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player) => World.Get<QuestService>().GetStage(player.Aisling, QUEST);

    private static void Ask(TestPlayer player, Merchant npc, int pages)
    {
        player.Click(npc);
        player.Pick("Path of the Assassin");
        player.Next(pages);
    }

    [Test]
    public void TheWholeQuest_ShouldFillFourBottles_AndMakeARogueAnAssassin()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Rogue);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        var dislaidir = World.CreateNpc(map, "dislaidir");

        player.Click(World.CreateNpc(map, "keefe"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick("I want to become an Assassin");
        player.Pick("I will walk in the shadows");
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Rogue);

        //nothing counts before Dislaidir has asked for it
        player.Kill("crypt9Mimic");
        StageOf(player).Should().Be("findDislaidir");
        Ask(player, dislaidir, 3);

        (string Name, string Blood, string[] Monsters)[] hunts =
        [
            ("Mimic", "mimicBlood", ["crypt9Mimic"]),
            ("Hobgoblin", "hobgoblinBlood", ["ew14Hobgoblin", "ew18Hobgoblin"]),
            ("Brawlfish", "brawlfishBlood", ["pd6Brawlfish", "pd7Brawlfish"]),
            ("Lich", "lichBlood", ["hmLich"])
        ];

        for (var i = 0; i < hunts.Length; i++)
        {
            (var name, var blood, var monsters) = hunts[i];
            StageOf(player).Should().Be($"kill{name}");
            player.Count(BOTTLE).Should().Be(1);

            //a lost bottle is replaced, but nobody gets two
            player.Drop(BOTTLE, 1);
            Ask(player, dislaidir, 0);
            Ask(player, dislaidir, 0);
            player.Count(BOTTLE).Should().Be(1);

            //only the monster that was asked for will do
            player.Kill(hunts[(i + 1) % hunts.Length].Monsters[0]);
            player.Count(BOTTLE).Should().Be(1);

            //the empty bottle becomes a full one
            player.Kill(monsters[0]);
            player.Count(BOTTLE).Should().Be(0);
            player.Count(blood).Should().Be(1);

            //lost blood takes another kill
            player.Drop(blood, 1);
            Ask(player, dislaidir, 0);
            player.LastDialog.Should().Contain("Kill another");
            player.Count(blood).Should().Be(0);
            player.Kill(monsters[^1], 2);
            player.Count(blood).Should().Be(1);

            Ask(player, dislaidir, 1);
            player.Count(blood).Should().Be(0);
        }

        player.Count(BOTTLE).Should().Be(0);
        player.Count(LETTER).Should().Be(1);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Rogue);

        Ask(player, World.CreateNpc(map, "aoife"), 1);
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Assassin");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Assassin);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
    }

    [Test]
    public void Dislaidir_ShouldBeOnTheRoad_WherePlayersCanWalk()
    {
        var map = World.Get<Chaos.Storage.Abstractions.ISimpleCache>().Get<Chaos.Collections.MapInstance>("roadToHouseMacabre");
        var dislaidir = map.GetEntities<Merchant>().Single(merchant => merchant.Template.TemplateKey == "dislaidir");
        (dislaidir.X, dislaidir.Y, dislaidir.Sprite).Should().Be((4, 12, 678));

        //every tile that can be reached from the way in
        var reached = new HashSet<(int X, int Y)> { (10, 18) };
        var queue = new Queue<(int X, int Y)>(reached);

        while (queue.TryDequeue(out var tile))
            foreach (var next in new[] { (tile.X + 1, tile.Y), (tile.X - 1, tile.Y), (tile.X, tile.Y + 1), (tile.X, tile.Y - 1) })
                if (map.IsWithinMap(new Chaos.Geometry.Point(next.Item1, next.Item2))
                    && !map.IsWall(new Chaos.Geometry.Point(next.Item1, next.Item2))
                    && reached.Add(next))
                    queue.Enqueue(next);

        Console.WriteLine(string.Join('\n', Enumerable.Range(0, 20).Select(y => string.Concat(Enumerable.Range(0, 20).Select(x => (x, y) == (4, 12) ? 'D' : reached.Contains((x, y)) ? '.' : '#')))));
        reached.Should().Contain((5, 12)).And.Contain((4, 12));
    }
}
