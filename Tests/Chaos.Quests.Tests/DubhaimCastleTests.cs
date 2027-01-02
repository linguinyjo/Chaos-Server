#region
using System.Text;
using Chaos.Collections;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
using Point = Chaos.Geometry.Point;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The wings of Dubhaim Castle: West (monsters 21 to 41, players 21 to 50), East (50 to 70, easy enough to play alone) and North (71 to 99)
/// </summary>
[NotInParallel]
public sealed class DubhaimCastleTests
{
    private static readonly string[] East = ["1-1", "2-1", "2-2", "3-1", "3-2", "4-1", "4-2", "5-1", "5-2", "6-1", "6-2"];
    private static readonly string[] North = [.. East, "2-3", "3-3", "4-3"];
    private static readonly string[] West = ["Corr", "1-1", "2-1", "3-1", "4-1", "5-1", "6-1"];
    private static readonly string[] Rooms = [.. West.Select(room => $"West{room}"), .. East.Select(room => $"East{room}"), .. North.Select(room => $"North{room}")];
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

    private static void Walk(TestPlayer player, string from, int x, int y, string to, int arriveX, int arriveY)
    {
        player.Aisling.MapInstance.InstanceId.Should().Be(Id(from));
        player.WalkOn(Id(from), x, y);
        player.WaitForMap(Id(to));
        player.Aisling.MapInstance.InstanceId.Should().Be(Id(to), $"the door at ({x}, {y}) of {from} leads there");
        Point.From(player.Aisling).Should().Be(new Point(arriveX, arriveY));
    }

    private static string Id(string room) => room == "castle" ? "dubhaimCastle" : $"dubhaimCastle{room}";

    //the same walk as in the recording of the original game
    [Test]
    public void TheRecordedWalkInTheEast_ShouldWork()
    {
        var player = World.CreatePlayer(GetMap("dubhaimCastle"), 50);

        Walk(player, "castle", 25, 31, "East1-1", 9, 20);
        Walk(player, "East1-1", 0, 13, "East2-1", 20, 12);
        Walk(player, "East2-1", 13, 0, "East3-1", 9, 20);
        Walk(player, "East3-1", 9, 0, "East4-1", 10, 20);
        Walk(player, "East4-1", 0, 10, "East5-1", 20, 12);
        Walk(player, "East5-1", 0, 9, "East6-1", 20, 12);
        Walk(player, "East6-1", 21, 12, "East5-1", 1, 9);
        Walk(player, "East5-1", 13, 0, "East6-2", 9, 20);
        Walk(player, "East6-2", 10, 21, "East5-2", 9, 1);
        Walk(player, "East5-2", 9, 0, "East6-2", 9, 20);
        Walk(player, "East6-2", 10, 21, "East5-2", 9, 1);
        Walk(player, "East5-2", 9, 21, "East4-2", 12, 1);
        Walk(player, "East4-2", 10, 21, "East3-2", 12, 1);
        Walk(player, "East3-2", 9, 21, "East2-2", 11, 1);
        Walk(player, "East2-2", 11, 21, "East1-1", 9, 1);
        Walk(player, "East1-1", 9, 21, "castle", 25, 32);
    }

    [Test]
    public void TheRecordedWalkInTheNorth_ShouldWork()
    {
        var player = World.CreatePlayer(GetMap("dubhaimCastle"), 71);

        Walk(player, "castle", 34, 10, "North1-1", 9, 20);
        Walk(player, "North1-1", 0, 13, "North2-1", 19, 12);
        Walk(player, "North2-1", 13, 0, "North3-1", 11, 20);
        Walk(player, "North3-1", 11, 0, "North4-1", 10, 20);
        Walk(player, "North4-1", 12, 0, "North5-1", 11, 20);
        Walk(player, "North5-1", 21, 9, "North4-2", 1, 13);
        Walk(player, "North4-2", 0, 13, "North5-1", 20, 9);
        Walk(player, "North5-1", 12, 0, "North6-1", 9, 20);
        Walk(player, "North6-1", 9, 0, "North6-2", 11, 20);

        player.WalkOn("dubhaimCastleNorth6-2", 11, 0);
        player.LastDialog.Should().Contain("This passage does not concern you.");
    }

    //nobody should get stuck: every room can be reached from the courtyard, and has a way back
    [Test]
    public void EveryRoom_ShouldHaveAWayInAndOut()
    {
        var doors = Rooms.Append("castle")
                         .ToDictionary(
                             Id,
                             room => GetMap(Id(room)).GetEntities<ReactorTile>()
                                                     .Where(tile => tile.ScriptVars.ContainsKey("warp"))
                                                     .Select(tile => tile.ScriptVars["warp"].GetRequired<Chaos.Geometry.Location>("destination").Map)
                                                     .ToHashSet());

        HashSet<string> Reach(string from)
        {
            var seen = new HashSet<string> { from };
            var queue = new Queue<string>(seen);

            while (queue.TryDequeue(out var map))
                foreach (var next in doors.GetValueOrDefault(map, []).Where(seen.Add))
                    queue.Enqueue(next);

            return seen;
        }

        Reach("dubhaimCastle").Should().Contain(Rooms.Select(Id));

        foreach (var room in Rooms)
            Reach(Id(room)).Should().Contain("dubhaimCastle", room);
    }

    [Test]
    [Arguments(12, 26, 20, null)]
    [Arguments(12, 26, 21, "WestCorr")]
    [Arguments(12, 26, 50, "WestCorr")]
    [Arguments(12, 26, 51, null)]
    [Arguments(25, 31, 49, null)]
    [Arguments(25, 31, 50, "East1-1")]
    [Arguments(25, 31, 70, "East1-1")]
    [Arguments(25, 31, 71, null)]
    [Arguments(34, 10, 70, null)]
    [Arguments(34, 10, 71, "North1-1")]
    [Arguments(34, 10, 99, "North1-1")]
    public void Entrances_ShouldCheckTheLevel(int x, int y, int level, string? room)
    {
        var player = World.CreatePlayer(GetMap("dubhaimCastle"), level);
        player.WalkOn("dubhaimCastle", x, y);

        if (room is not null)
            player.WaitForMap(Id(room));
        else
            Thread.Sleep(200);

        player.Aisling.MapInstance.InstanceId.Should().Be(Id(room ?? "castle"));
        player.Events.Any(text => text.Contains("to enter this area")).Should().Be(room is null);
    }

    [Test]
    public void EveryDoor_ShouldArriveOnFreeFloor_ThatIsNotADoor()
    {
        foreach (var room in Rooms.Append("castle"))
        {
            var map = GetMap(Id(room));

            if (room != "castle")
                (map.MinimumLevel, map.MaximumLevel).Should().Be(room.StartsWith("West") ? (21, 50) : room.StartsWith("East") ? (50, 70) : (71, null));

            foreach (var door in map.GetEntities<ReactorTile>().Where(tile => tile.ScriptVars.ContainsKey("warp")))
            {
                door.ScriptVars["warp"].GetRequired<Chaos.Geometry.Location>("destination").Should().NotBeNull();
                var destination = door.ScriptVars["warp"].GetRequired<Chaos.Geometry.Location>("destination");
                var target = GetMap(destination.Map);
                target.IsWall(destination).Should().BeFalse($"{room} {Point.From(door)}");
                target.GetDistinctReactorsAtPoint(destination).Should().BeEmpty($"{room} {Point.From(door)}");
                map.IsWall(door).Should().BeFalse($"{room} {Point.From(door)}");
            }
        }
    }

    [Test]
    [Arguments("West", 1.1, 21, 41)]
    [Arguments("East", 1.1, 50, 70)]
    [Arguments("North", 1.1, 71, 99)]
    public void Monsters_ShouldCoverTheLevels_WithExperienceForTheAreaBonus(string wing, double areaBonus, int lowest, int highest)
    {
        var map = World.CreateMap();
        var levels = new List<int>();
        string[] names = wing == "West" ? ["FiendPupa", "Ghast", "Cruel"] : wing == "East" ? ["Ghast", "Cruel", "Gargoyle"] : ["Cruel", "Gargoyle", "GargoyleFiend"];

        foreach (var ring in Enumerable.Range(1, 6))
            foreach (var name in names)
            {
                var monster = World.Get<IMonsterFactory>().Create($"dc{wing}{name}{ring}", map, new Point(1, 1));
                var sheet = monster.StatSheet;
                levels.Add(sheet.Level);

                //they only curse, and curses do not count as damage
                var threat = sheet.PhysicalAttack / 1.5;
                var difficulty = sheet.EffectiveMaximumHp / (1 + sheet.Ac / 100.0) * Math.Pow(threat, 0.7);
                ((double)monster.Experience).Should().BeApproximately(areaBonus * 0.6 * Math.Pow(difficulty, 0.77), 10, $"{name} {ring}");
            }

        levels.Min().Should().Be(lowest);
        levels.Max().Should().Be(highest);
    }

    //every wing, the West one too: dark attack and dark defense
    [Test]
    public void EveryMonster_ShouldBeDarkDark_AndCastOneCurse()
    {
        var map = World.CreateMap();
        var folder = Path.Combine(Environment.GetEnvironmentVariable("CHAOS_REPOSITORY")!, "Data/Configuration/Templates/Monsters/dubhaimCastle");
        var keys = Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories).Select(file => Path.GetFileNameWithoutExtension(file)!).ToList();
        keys.Should().HaveCount(54);

        foreach (var key in keys)
        {
            var monster = World.Get<IMonsterFactory>().Create(key, map, new Point(1, 1));
            monster.Script.OnSpawn();

            var curse = key.StartsWith("dcWest") ? "beag_cradh" : key.StartsWith("dcEast") ? "cradh" : "mor_cradh";
            monster.Spells.Select(spell => spell.Template.TemplateKey).Should().Equal([curse], key);
            monster.Template.SpellIntervalMs.Should().Be(38000);

            (monster.StatSheet.OffenseElement, monster.StatSheet.DefenseElement)
                .Should().Be((Chaos.DarkAges.Definitions.Element.Darkness, Chaos.DarkAges.Definitions.Element.Darkness), key);
        }
    }

    //new kinds join along the corridor: ghasts from room 3, cruels from room 5
    [Test]
    [Arguments("Corr", 10, 0, 0)]
    [Arguments("1-1", 10, 0, 0)]
    [Arguments("2-1", 10, 0, 0)]
    [Arguments("3-1", 6, 4, 0)]
    [Arguments("4-1", 6, 4, 0)]
    [Arguments("5-1", 4, 3, 3)]
    [Arguments("6-1", 4, 3, 3)]
    public void WestRooms_ShouldAddNewKindsOneByOne(string room, int pupas, int ghasts, int cruels)
    {
        var spawns = GetMap($"dubhaimCastleWest{room}").MonsterSpawns;
        int Count(string name) => spawns.Where(spawn => spawn.MonsterTemplate.Name == name).Sum(spawn => spawn.MaxAmount);

        (Count("Fiend Pupa"), Count("Ghast"), Count("Cruel")).Should().Be((pupas, ghasts, cruels));
    }

    [Test]
    public void EveryRoom_ShouldFillWithItsMonsters()
    {
        foreach (var room in Rooms)
        {
            var map = GetMap(Id(room));
            map.Update(TimeSpan.FromMinutes(7));
            var monsters = map.GetEntities<Monster>().ToList();
            monsters.Count.Should().Be(room.StartsWith("North") ? 13 : 10, room);
            var ring = room == "WestCorr" ? "1" : room.Split('-')[0].Substring(room.IndexOf('-') - 1);
            monsters.Should().OnlyContain(monster => monster.Template.TemplateKey.EndsWith(ring));
        }
    }
}
