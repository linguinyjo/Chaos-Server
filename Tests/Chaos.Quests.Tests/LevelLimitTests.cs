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

    //the blossom for The Sick Child grows in the swamp, and that quest starts at level 11
    [Test]
    [Arguments(11)]
    [Arguments(99)]
    public void MehadiSwamp_ShouldLetInEveryone_OnTheSickChildQuest(int level)
    {
        var player = World.CreatePlayer(World.CreateMap(), level);

        Warp(player, "mehadiEntrance", "mehadiHema");
        Settle(player, "mehadiHema", true);

        Warp(player, "shiftingSwampSouth", "mehadiHeartWest");
        Settle(player, "mehadiHeartWest", true);
    }

    //players walk through the swamp, past the vipers and around everything else
    [Test]
    [Arguments("msMaliniViper", false)]
    [Arguments("msAnalaViper", false)]
    [Arguments("msFrog", true)]
    [Arguments("msGruesomefly", true)]
    public void MehadiVipers_ShouldLeavePlayersAlone_UntilAttacked(string monsterKey, bool attacksOnSight)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 11);
        player.Aisling.UserStatSheet.SetHp(100);

        var monster = World.Get<Chaos.Services.Factories.Abstractions.IMonsterFactory>()
                           .Create(monsterKey, map, new Chaos.Geometry.Point(player.Aisling.X + 2, player.Aisling.Y));

        map.SimpleAdd(monster);

        //monsters notice a player after a moment. Only the targeting runs, because this map has nowhere to walk
        monster.ApproachTime[player.Aisling] = DateTime.UtcNow.AddSeconds(-5);
        var targeting = new Chaos.Scripting.MonsterScripts.AggroTargetingScript(monster);
        targeting.Update(TimeSpan.FromSeconds(1));

        (monster.Target is not null).Should().Be(attacksOnSight);

        targeting.OnAttacked(player.Aisling, 1, null);
        targeting.Update(TimeSpan.FromSeconds(1));

        monster.Target.Should().Be(player.Aisling);
    }

    [Test]
    [Arguments("msFrog", "frogLeg")]
    [Arguments("msLeech", "leechsTail")]
    [Arguments("msGruesomefly", "gruesomeflyWing", "gruesomeflyAntenna")]
    [Arguments("msTurtle", "turtleShell")]
    [Arguments("msShrieker", "mushroom")]
    [Arguments("msMaliniViper", "vipersGland", "vipersEgg")]
    [Arguments("msAnalaViper", "vipersGland", "vipersEgg")]
    [Arguments("msChandiMukul", "magusKronos")]
    public void MehadiMonsters_ShouldDropOnlyTheirOwnParts(string monsterKey, params string[] itemKeys)
    {
        var monster = World.Get<Chaos.Services.Factories.Abstractions.IMonsterFactory>()
                           .Create(monsterKey, World.CreateMap(), new Chaos.Geometry.Point(5, 5));

        var drops = Enumerable.Range(0, 20_000)
                              .SelectMany(_ => monster.LootTable!.GenerateLoot())
                              //every monster from level 45 drops these as well
                              .Where(item => !item.Template.TemplateKey.EndsWith("Scroll3rd", StringComparison.OrdinalIgnoreCase))
                              .ToList();

        drops.Select(item => item.Template.TemplateKey)
             .Distinct(StringComparer.OrdinalIgnoreCase)
             .Should()
             .BeEquivalentTo(itemKeys);

        //parts found elsewhere drop as often as they do there, everything else stays rare
        var expectedPercent = monsterKey switch
        {
            "msFrog"                         => 10,
            "msTurtle"                       => 15,
            "msMaliniViper" or "msAnalaViper" => 30,
            _                                => 0
        };

        if (expectedPercent == 0)
            drops.Count.Should().BeLessThan(20_000 * 4 / 100);
        else
            drops.Count.Should().BeCloseTo(20_000 * expectedPercent / 100, 20_000 * 2 / 100);

        //Dar buys all the creature parts
        if (monsterKey != "msChandiMukul")
            World.CreateNpc(World.CreateMap(), "dar")
                 .Template
                 .ItemsToBuy
                 .Should()
                 .Contain(itemKeys);
    }

    [Test]
    [Arguments("mehadiHema", 6, "msAnalaViper,msMaliniViper")]
    [Arguments("mehadiEllama", 6, "msAnalaViper,msMaliniViper,msTurtle")]
    [Arguments("mehadiSashi", 8, "msAnalaViper,msMaliniViper,msFrog")]
    [Arguments("rishiMukulGathering", 6, "msMaliniViper,msFrog")]
    [Arguments("chandiMukulGathering", 10, "msAnalaViper,msChandiMukul,msFrog,msGruesomefly,msLeech,msTurtle")]
    [Arguments("mehadiHeartEast", 2, "msFrog,msMaliniViper")]
    [Arguments("shiftingSwampNorth", 7, "msAnalaViper,msFrog,msLeech,msTurtle")]
    [Arguments("shiftingSwampEast", 6, "msFrog,msLeech,msTurtle")]
    [Arguments("shiftingSwampWest", 7, "msFrog,msLeech,msShrieker,msTurtle")]
    [Arguments("shiftingSwampSouth", 7, "msFrog,msGruesomefly,msLeech,msTurtle")]
    public void MehadiMonsters_ShouldBeOnTheirOwnMaps(string mapKey, int amount, string monsterKeys)
    {
        var map = GetMap(mapKey);

        map.MonsterSpawns.Select(spawn => spawn.MonsterTemplate.TemplateKey).Should().BeEquivalentTo(monsterKeys.Split(','));
        map.Update(TimeSpan.FromMinutes(12));

        var monsters = map.GetEntities<Chaos.Models.World.Monster>().ToList();
        monsters.Count.Should().Be(amount);
        monsters.Should().OnlyContain(monster => !map.IsWall(monster));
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
