#region
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Scripting.QuestScripts.FromTheHeart;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The levels that quests and the zones they lead to are for
/// </summary>
[NotInParallel]
public sealed class LevelLimitTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    [Arguments(20, false)]
    [Arguments(21, true)]
    [Arguments(50, true)]
    [Arguments(51, false)]
    public void Thibault_ShouldOfferGeneralsOfDarkness_FromLevel21To50(int level, bool isOffered)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level);

        player.Click(World.CreateNpc(map, "thibault"));

        player.LastDialog
              .Contains("<Generals of Darkness>")
              .Should()
              .Be(isOffered);
    }

    [Test]
    [Arguments(40, true)]
    [Arguments(41, false)]
    public void PorteForest_ShouldLetNobodyIn_AboveLevel40(int level, bool letsIn)
    {
        var player = World.CreatePlayer(GetMap("suomiVillage"), level);

        Warp(player, "suomiVillage", "porteForestWaitingRoom");
        Settle(player, "porteForestWaitingRoom", letsIn);

        player.Events
              .Contains("You must be at most level 40 to enter this area.")
              .Should()
              .Be(!letsIn);
    }

    [Test]
    [Arguments("porteForest1L", "porteForestWaitingRoom")]
    [Arguments("chamber2West", "chamber2North")]
    public void ReachingLevel41Inside_ShouldNotTrapThePlayer(string from, string to)
    {
        var player = World.CreatePlayer(GetMap(from), 41);

        Warp(player, from, to);

        Settle(player, to, true);
    }

    [Test]
    [Arguments(40, true)]
    [Arguments(41, false)]
    public void Maze_ShouldLetNobodyIn_AboveLevel40(int level, bool letsIn)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, BaseClass.Warrior);

        player.Aisling.Trackers.Enums.Set(FromTheHeartQuestStatus.SpokenToMarlinAgain);

        player.WalkOn("loures1FloorBedRoom", 6, 8);
        player.Pick("Feel it");

        Settle(player, "chamber2West", letsIn);
    }

    [Test]
    [Arguments(59, false)]
    [Arguments(60, true)]
    public void CthonicRemains_ShouldLetNobodyIn_BelowLevel60(int level, bool letsIn)
    {
        var player = World.CreatePlayer(GetMap("macabreCellar4-5"), level);

        Warp(player, "macabreCellar4-5", "cthonicRemains1");

        Settle(player, "cthonicRemains1", letsIn);
    }

    [Test]
    public void EveryCthonicFloor_ShouldHaveTheSameLimit()
    {
        for (var floor = 1; floor <= 15; floor++)
            (GetMap($"cthonicRemains{floor}").MinimumLevel, GetMap($"cthonicRemains{floor}").MaximumLevel).Should().Be((60, null));
    }

    private static MapInstance GetMap(string key)
        => World.Get<ISimpleCache>()
                .Get<MapInstance>(key);

    private static void Settle(TestPlayer player, string mapKey, bool arrives)
    {
        if (arrives)
            player.WaitForMap(mapKey);
        else
            Thread.Sleep(300);

        (player.Aisling.MapInstance.LoadedFromInstanceId == mapKey).Should().Be(arrives);
    }

    //steps on the first warp that leads from one map to the other
    private static void Warp(TestPlayer player, string from, string to)
    {
        using var reactors = System.Text.Json.JsonDocument.Parse(
            File.ReadAllText(
                Directory.EnumerateFiles(
                             Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MapInstances"),
                             "reactors.json",
                             SearchOption.AllDirectories)
                         .Single(path => Path.GetFileName(Path.GetDirectoryName(path)) == from)));

        var source = reactors.RootElement
                             .EnumerateArray()
                             .First(reactor => reactor.GetRawText().Contains($"\"{to}:"))
                             .GetProperty("source")
                             .GetString()!
                             .Trim('(', ')')
                             .Split(',');

        player.WalkOn(from, int.Parse(source[0]), int.Parse(source[1]));
    }
}
