#region
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Chaos.Collections;
using Chaos.Geometry;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Checks that every Karlopos area loads and is joined to its neighbours, as on the island's map:
///     1A to 4A, 1B to 4B and the entrance to 4C each run up-right, and A, B and the entrance/C run down-right
/// </summary>
[NotInParallel]
public sealed partial class KarloposTests
{
    private static QuestWorld World = null!;

    private static readonly string[] Areas =
    [
        "karloposIsland", "karlopos1A", "karlopos1B", "karlopos2A", "karlopos2B", "karlopos2C", "karlopos3A", "karlopos3B",
        "karlopos3C", "karlopos4A", "karlopos4B", "karlopos4C"
    ];

    //every pair of neighbouring areas on the island's map
    private static readonly (string A, string B)[] Neighbours =
    [
        ("karlopos1A", "karlopos1B"), ("karlopos1B", "karloposIsland"), ("karlopos2A", "karlopos2B"), ("karlopos2B", "karlopos2C"),
        ("karlopos1B", "karlopos2B"), ("karlopos2B", "karlopos3B"), ("karlopos3A", "karlopos3B"),
        ("karlopos3B", "karlopos3C"), ("karlopos4A", "karlopos4B"), ("karlopos4B", "karlopos4C"), ("karlopos1A", "karlopos2A"),
        ("karlopos2A", "karlopos3A"), ("karlopos3A", "karlopos4A"), ("karlopos3B", "karlopos4B"), ("karloposIsland", "karlopos2C"),
        ("karlopos2C", "karlopos3C"), ("karlopos3C", "karlopos4C")
    ];

    //the footprints where each trail meets a map edge; warps go on the middle two
    private static readonly int[] FootprintTiles = [10989, 10993, 11020, 11024, 11001, 11000, 11047, 11046];

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static MapInstance Area(string id) => World.Get<ISimpleCache>().Get<MapInstance>(id);

    private sealed record Warp(string From, Point Source, string To, Point Landing);

    [GeneratedRegex(@"^([\w-]+):\((\d+), *(\d+)\)$")]
    private static partial Regex DestinationPattern();

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberPattern();

    private static List<Warp> Warps()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MapInstances", "karlopos");
        var warps = new List<Warp>();

        foreach (var area in Areas)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, area, "reactors.json")));

            foreach (var reactor in json.RootElement.EnumerateArray())
            {
                if (!reactor.GetProperty("scriptVars").TryGetProperty("warp", out var vars))
                    continue;

                var source = NumberPattern().Matches(reactor.GetProperty("source").GetString()!).Select(m => int.Parse(m.Value)).ToList();
                var match = DestinationPattern().Match(vars.GetProperty("destination").GetString()!);
                match.Success.Should().BeTrue();

                warps.Add(new Warp(area, new Point(source[0], source[1]), match.Groups[1].Value,
                    new Point(int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value))));
            }
        }

        return warps;
    }

    [Test]
    public void EveryAreaShouldLoad()
    {
        foreach (var area in Areas)
            Area(area).Template.Width.Should().Be(50, area);
    }

    [Test]
    public void EveryWarpShouldStartAndLandSomewhereYouCanStand()
    {
        foreach (var warp in Warps())
        {
            Area(warp.From).Template.IsWall(warp.Source).Should().BeFalse($"{warp.From} has a warp on a wall at {warp.Source}");
            Area(warp.To).Template.IsWall(warp.Landing).Should().BeFalse($"{warp.From} {warp.Source} lands on a wall in {warp.To}");
        }
    }

    [Test]
    public void NeighboursShouldBeJoinedBothWays()
    {
        var warps = Warps();

        foreach (var (a, b) in Neighbours)
        {
            warps.Should().Contain(w => w.From == a && w.To == b, $"{a} should lead to {b}");
            warps.Should().Contain(w => w.From == b && w.To == a, $"{b} should lead back to {a}");
        }

        //and nothing joins areas that aren't neighbours
        foreach (var warp in warps.Where(w => w.To.StartsWith("karlopos", StringComparison.Ordinal)))
            (Neighbours.Contains((warp.From, warp.To)) || Neighbours.Contains((warp.To, warp.From)))
                .Should()
                .BeTrue($"{warp.From} and {warp.To} aren't neighbours");
    }

    [Test]
    public void EveryWarpShouldBeOnTheFootprints()
    {
        //2B's map only has footprints toward 2A. Its warps to 1B and 2C mirror the footprints leading to it, and its warps to 3B
        //are by the signpost at (12, 1)
        foreach (var warp in Warps().Where(w => (w.From != "karlopos2B") || (w.To == "karlopos2A")))
            FootprintTiles.Should()
                          .Contain(Area(warp.From).Template.Tiles[warp.Source.X, warp.Source.Y].Background,
                              $"{warp.From} {warp.Source} isn't on a footprint trail");
    }

    [Test]
    [Arguments("karlopos1B", "karlopos2B")]
    [Arguments("karlopos2C", "karlopos2B")]
    public void TwoBShouldMirrorTheFootprintsLeadingToIt(string neighbour, string twoB)
    {
        var warps = Warps();
        var there = warps.Where(w => w.From == neighbour && w.To == twoB).Select(w => w.Source).ToList();
        var back = warps.Where(w => w.From == twoB && w.To == neighbour).Select(w => w.Source).ToList();

        //the same spots along the shared edge, on the facing sides
        back.Select(p => p.X == 0 || p.X == 49 ? p.Y : p.X)
            .Should()
            .BeEquivalentTo(there.Select(p => p.X == 0 || p.X == 49 ? p.Y : p.X));
    }

    [Test]
    public void TwoBShouldCrossTo3BByTheSignpost()
        => Warps().Where(w => w.From == "karlopos2B" && w.To == "karlopos3B")
                  .Select(w => w.Source)
                  .Should()
                  .BeEquivalentTo([new Point(13, 0), new Point(14, 0)]);

    [Test]
    public void EachCrossingShouldBeTwoTilesWide()
    {
        foreach (var group in Warps().GroupBy(w => (w.From, w.To)))
            group.Should().HaveCount(2, $"{group.Key.From} to {group.Key.To}");
    }

    [Test]
    public void LandingNextToAnEdgeShouldNotWarpYouStraightBack()
    {
        var warps = Warps();
        var sources = warps.Select(w => (w.From, w.Source)).ToHashSet();

        foreach (var warp in warps.Where(w => w.To.StartsWith("karlopos", StringComparison.Ordinal)))
            sources.Should().NotContain((warp.To, warp.Landing), $"{warp.From} {warp.Source} lands on another warp in {warp.To}");
    }

    private static Monster[] MonstersOf(string area)
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MapInstances", "karlopos");
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, area, "monsters.json")));

        return json.RootElement
                   .EnumerateArray()
                   .Select(spawn => World.Get<IMonsterFactory>()
                                         .Create(spawn.GetProperty("monsterTemplateKey").GetString()!, Area(area), new Point(10, 10)))
                   .ToArray();
    }

    [Test]
    public void EachBandShouldBeHarderThanTheLast_AndBringSomethingNew()
    {
        var bands = Enumerable.Range(1, 4)
                              .Select(band => Areas.Where(area => area.StartsWith($"karlopos{band}", StringComparison.Ordinal))
                                                   .SelectMany(MonstersOf)
                                                   .ToArray())
                              .ToArray();

        for (var i = 1; i < bands.Length; i++)
        {
            bands[i].Min(m => m.StatSheet.Level).Should().BeGreaterThan(bands[i - 1].Max(m => m.StatSheet.Level));
            bands[i].Min(m => m.StatSheet.MaximumHp).Should().BeGreaterThan(bands[i - 1].Max(m => m.StatSheet.MaximumHp) - 1000);
            bands[i].Min(m => m.Experience).Should().BeGreaterThan(bands[i - 1].Max(m => m.Experience));
            bands[i].Select(m => m.Name).Except(bands[i - 1].Select(m => m.Name)).Should().NotBeEmpty();
        }
    }

    [Test]
    public void OnlyTheBeachShouldBeOpenToEveryLevel()
    {
        foreach (var area in Areas)
            (Area(area).MinimumLevel, Area(area).MaximumLevel)
                .Should()
                .Be(
                    area switch
                    {
                        "karloposIsland"             => (null, null),
                        "karlopos1A" or "karlopos1B" => (41, 70),
                        _                            => (50, 70)
                    },
                    area);
    }

    [Test]
    [Arguments(49, false)]
    [Arguments(50, true)]
    public void TheSecondBandShouldBeForLevel50AndUp_FromBothSides(int level, bool letsIn)
    {
        foreach (var from in (string[])["karlopos1A", "karlopos1B", "karloposIsland"])
        {
            var warp = Warps().First(w => (w.From == from) && w.To.StartsWith("karlopos2", StringComparison.Ordinal));
            var player = World.CreatePlayer(Area(from), level);
            player.WalkOn(from, warp.Source.X, warp.Source.Y);

            if (letsIn)
                player.WaitForMap(warp.To);
            else
                Thread.Sleep(300);

            player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(letsIn ? warp.To : from);
        }
    }

    //the way back to the first band is closed to them, but the beach isn't
    [Test]
    public void OutgrowingTheIslandShouldNotTrapThePlayer()
    {
        var warps = Warps();

        foreach (var (from, to) in (ValueTuple<string, string>[])[("karlopos4C", "karlopos3C"), ("karlopos3C", "karlopos2C"), ("karlopos2C", "karloposIsland")])
        {
            var warp = warps.First(w => (w.From == from) && (w.To == to));
            var player = World.CreatePlayer(Area(from), 71);
            player.WalkOn(from, warp.Source.X, warp.Source.Y);
            player.WaitForMap(to);
            player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(to);
        }
    }

    [Test]
    public void MonstersShouldCastMorSpells_FromTheThirdBandOn()
    {
        foreach (var area in Areas.Where(area => area != "karloposIsland"))
            foreach (var monster in MonstersOf(area))
            {
                var spells = monster.Template.SpellTemplateKeys;
                var nukes = area.StartsWith("karlopos1", StringComparison.Ordinal) || area.StartsWith("karlopos2", StringComparison.Ordinal)
                    ? new[] { "sal", "athar", "creag", "srad" }
                    : ["mor_sal", "mor_athar", "mor_creag", "mor_srad"];

                spells.Where(key => key.Contains("sal") || key.Contains("athar") || key.Contains("creag") || key.Contains("srad"))
                      .Should()
                      .BeEquivalentTo(nukes, monster.Name);
            }
    }
}
