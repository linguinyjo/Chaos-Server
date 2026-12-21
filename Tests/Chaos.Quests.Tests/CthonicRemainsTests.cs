#region
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Chaos.Collections;
using Chaos.Geometry;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Checks that every Cthonic Remains floor loads, and that its stairs lead somewhere sensible
/// </summary>
[NotInParallel]
public sealed partial class CthonicRemainsTests
{
    private const int FLOORS = 15;
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static MapInstance Floor(int floor) => World.Get<ISimpleCache>().Get<MapInstance>($"cthonicRemains{floor}");

    private sealed record Warp(int Floor, Point Source, string Destination, Point Landing);

    [GeneratedRegex(@"^([\w-]+):\((\d+), *(\d+)\)$")]
    private static partial Regex DestinationPattern();

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberPattern();

    /// <summary>
    ///     Every warp on the Cthonic floors, read from their reactors.json
    /// </summary>
    private static List<Warp> Warps()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MapInstances", "cthonicRemains");
        var warps = new List<Warp>();

        for (var floor = 1; floor <= FLOORS; floor++)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, $"cthonicRemains{floor}", "reactors.json")));

            foreach (var reactor in json.RootElement.EnumerateArray())
            {
                if (!reactor.GetProperty("scriptVars").TryGetProperty("warp", out var vars))
                    continue;

                var source = NumberPattern().Matches(reactor.GetProperty("source").GetString()!).Select(m => int.Parse(m.Value)).ToList();
                var match = DestinationPattern().Match(vars.GetProperty("destination").GetString()!);
                match.Success.Should().BeTrue();

                warps.Add(new Warp(
                    floor,
                    new Point(source[0], source[1]),
                    match.Groups[1].Value,
                    new Point(int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value))));
            }
        }

        return warps;
    }

    [Test]
    [MethodDataSource(nameof(AllFloors))]
    public void EveryFloorShouldLoad(int floor)
    {
        var map = Floor(floor);
        map.Name.Should().Be($"Cthonic Remains {floor}");
        map.Template.Width.Should().Be(100);
    }

    public static IEnumerable<int> AllFloors() => Enumerable.Range(1, FLOORS);

    [Test]
    public void EveryCthonicWarpShouldLandOnAWalkableTile()
    {
        foreach (var warp in Warps().Where(w => w.Destination.StartsWith("cthonicRemains", StringComparison.Ordinal)))
        {
            var destination = World.Get<ISimpleCache>().Get<MapInstance>(warp.Destination);

            destination.Template.IsWall(warp.Landing).Should().BeFalse($"floor {warp.Floor} {warp.Source} lands on {warp.Destination} {warp.Landing}");
        }
    }

    [Test]
    public void EveryCthonicWarpShouldBeSomewhereYouCanStand()
    {
        //some walls have a stairs picture on them as part of the stairs next to them, but you can't walk onto them
        foreach (var warp in Warps())
            Floor(warp.Floor).Template.IsWall(warp.Source).Should().BeFalse($"floor {warp.Floor} has a warp on a wall at {warp.Source}");
    }

    [Test]
    //floor 11 has a third stairs down at (28, 76), but floor 12 has only two stairs up, so it isn't joined to anything yet
    [Arguments(10, 3)]
    [Arguments(11, 2)]
    [Arguments(12, 3)]
    [Arguments(13, 3)]
    [Arguments(14, 3)]
    public void EveryStairsDownShouldHaveAWayBackUp(int floor, int stairs)
    {
        var warps = Warps();
        var down = warps.Where(w => w.Floor == floor && w.Destination == $"cthonicRemains{floor + 1}").ToList();

        down.Should().HaveCount(stairs);

        foreach (var warp in down)
        {
            //on the floor below, a warp up sits next to where you land, and brings you back next to the stairs you took
            var back = warps.SingleOrDefault(w => w.Floor == floor + 1
                                                  && w.Destination == $"cthonicRemains{floor}"
                                                  && Math.Abs(w.Source.X - warp.Landing.X) + Math.Abs(w.Source.Y - warp.Landing.Y) == 1);

            back.Should().NotBeNull($"stairs down at {warp.Source} on floor {floor} need stairs back up next to {warp.Landing}");
            (Math.Abs(back!.Landing.X - warp.Source.X) + Math.Abs(back.Landing.Y - warp.Source.Y)).Should().Be(1);
        }
    }
}
