#region
using System.Text;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.World;
using Chaos.Storage.Abstractions;
using FluentAssertions;
using Point = Chaos.Geometry.Point;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Piet's and Suomi's shops, Astrid, and the music, as recorded in the original game
/// </summary>
[NotInParallel]
public sealed class RecordedPlacesTests
{
    private static readonly string[] Astrid = ["Entrance", "SouthEast", "South", "NorthEast", "Center", "SouthWest", "North", "NorthWest"];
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

    private static List<(Point From, Chaos.Geometry.Location To)> Doors(string key)
        => GetMap(key).GetEntities<ReactorTile>()
                      .Where(tile => tile.ScriptVars.ContainsKey("warp"))
                      .Select(tile => (Point.From(tile), tile.ScriptVars["warp"].GetRequired<Chaos.Geometry.Location>("destination")))
                      .ToList();

    private static void Walk(TestPlayer player, string from, int x, int y, string to, int arriveX, int arriveY)
    {
        player.Aisling.MapInstance.InstanceId.Should().Be(from);
        player.WalkOn(from, x, y);
        player.WaitForMap(to);
        player.Aisling.MapInstance.InstanceId.Should().Be(to, $"the door at ({x}, {y}) of {from} leads there");
        Point.From(player.Aisling).Should().Be(new Point(arriveX, arriveY));
    }

    [Test]
    //both piers of Rucesion
    [Arguments(21)]
    [Arguments(22)]
    [Arguments(27)]
    [Arguments(28)]
    public void ThePiersOfRucesion_ShouldTakeYouToTheDockOfAbel(int x)
    {
        var rucesion = GetMap("rucesionVillage");
        var player = World.CreatePlayer(rucesion, 29);
        rucesion.IsWall(new Point(x, 44)).Should().BeFalse();

        player.WalkOn("rucesionVillage", x, 44);
        var worldMap = player.Aisling.ActiveObject.TryGet<WorldMap>();
        worldMap.Should().NotBeNull("the pier opens the world map");

        worldMap!.Nodes.Values.Single(node => node.Text == "Abel").OnClick(player.Aisling);
        player.WaitForMap("abelPort");

        var abel = GetMap("abelPort");
        player.Aisling.MapInstance.Should().BeSameAs(abel);
        var arrival = Point.From(player.Aisling);
        arrival.Should().Be(new Point(15, 65));
        abel.IsWall(arrival).Should().BeFalse();

        //arriving must not open the world map again
        abel.GetDistinctReactorsAtPoint(arrival).Should().BeEmpty();
    }

    [Test]
    [Arguments("rucesionVillage", 21, 44, "Oren Island", "orenIslandCity")]
    [Arguments("rucesionVillage", 22, 44, "Oren Island", "orenIslandCity")]
    [Arguments("rucesionVillage", 27, 44, "Oren Island", "orenIslandCity")]
    [Arguments("rucesionVillage", 28, 44, "Oren Island", "orenIslandCity")]
    [Arguments("orenIslandCity", 57, 173, "Rucesion", "rucesionVillage")]
    [Arguments("orenIslandCity", 58, 173, "Rucesion", "rucesionVillage")]
    public void RucesionAndOren_ShouldBeConnected(string from, int x, int y, string choice, string to)
    {
        var player = World.CreatePlayer(GetMap(from), 29);
        player.WalkOn(from, x, y);
        player.Aisling.ActiveObject.TryGet<WorldMap>()!.Nodes.Values.Single(node => node.Text == choice).OnClick(player.Aisling);
        player.WaitForMap(to);

        var map = GetMap(to);
        player.Aisling.MapInstance.Should().BeSameAs(map);
        map.IsWall(Point.From(player.Aisling)).Should().BeFalse();
        map.GetDistinctReactorsAtPoint(Point.From(player.Aisling)).Should().BeEmpty("arriving must not open the world map again");
    }

    [Test]
    public void TheRecordedWalkThroughPiet_ShouldWork()
    {
        var player = World.CreatePlayer(GetMap("pietVillage"), 29);

        Walk(player, "pietVillage", 39, 13, "pietInn", 6, 10);
        Walk(player, "pietInn", 5, 11, "pietVillage", 38, 14);
        Walk(player, "pietVillage", 17, 40, "pietTavern", 13, 5);
        Walk(player, "pietTavern", 10, 14, "pietRestaurant", 13, 1);
        Walk(player, "pietRestaurant", 9, 14, "pietVillage", 11, 47);
        Walk(player, "pietVillage", 44, 49, "pietMagicShop", 7, 13);
        Walk(player, "pietMagicShop", 7, 14, "pietVillage", 44, 50);

        //one track for the whole village, so it never starts over
        player.Events.Count(message => message.StartsWith("[sound")).Should().BeLessThanOrEqualTo(1);
    }

    [Test]
    public void TheRecordedWalkThroughSuomi_ShouldWork()
    {
        var player = World.CreatePlayer(GetMap("suomiVillage"), 29);

        Walk(player, "suomiVillage", 74, 21, "suomiRestaurant", 8, 13);
        Walk(player, "suomiRestaurant", 12, 0, "suomiTavern", 10, 13);
        Walk(player, "suomiTavern", 14, 5, "suomiVillage", 82, 15);
    }

    [Test]
    public void TheRecordedWalkIntoAstrid_ShouldWork()
    {
        //the entrance is too small for the spot where CreatePlayer puts a player
        var player = World.CreatePlayer(GetMap("astridSouth"), 29);

        Walk(player, "astridSouth", 39, 5, "astridEntrance", 1, 15);
        Walk(player, "astridEntrance", 0, 16, "astridSouth", 38, 6);
        Walk(player, "astridSouth", 39, 5, "astridEntrance", 1, 15);
    }

    [Test]
    public void TheRecordedWalkToTheDruidCircle_ShouldWork()
    {
        var player = World.CreatePlayer(GetMap("eastWoodlandCrossroads"), 29);

        Walk(player, "eastWoodlandCrossroads", 0, 7, "enchantedGarden", 98, 50);
        player.Events.Should().Contain("[sound 11]");
        player.Events.Clear();

        Walk(player, "enchantedGarden", 0, 2, "druidCircle", 22, 20);
        player.Events.Should().NotContain(message => message.StartsWith("[sound"));

        var coibhi = GetMap("druidCircle").GetEntities<Merchant>().Single(npc => npc.Template.TemplateKey == "coibhi");
        player.Click(coibhi);
        player.LastDialog.Should().Contain("ancient order known as the Druids");

        var pages = World.Get<ISimpleCache>();
        var page = pages.Get<Chaos.Models.Templates.DialogTemplate>("coibhi_initial");

        for (var i = 1; i < 5; i++)
            page = pages.Get<Chaos.Models.Templates.DialogTemplate>(page.NextDialogKey!);

        page.Text.Should().StartWith("From time to time");

        Walk(player, "druidCircle", 23, 20, "enchantedGarden", 1, 2);
    }

    [Test]
    public void EveryDoor_ShouldLeadToFreeGroundAndBack()
    {
        string[] maps = [.. Astrid.Select(name => $"astrid{name}"), "pietTavern", "pietRestaurant", "pietMagicShop", "suomiTavern", "suomiRestaurant", "druidCircle"];
        var problems = new List<string>();

        foreach (var map in maps)
            foreach (var (from, to) in Doors(map))
            {
                var target = GetMap(to.Map);
                var point = new Point(to.X, to.Y);
                var door = $"{map} {from} -> {to}";

                if (GetMap(map).IsWall(from))
                    problems.Add($"{door}: the door is in a wall");

                if (!target.IsWithinMap(point) || target.IsWall(point))
                    problems.Add($"{door}: arrives in a wall");

                if (target.GetEntitiesAtPoints<ReactorTile>(point).Any())
                    problems.Add($"{door}: arrives on another door");

                if (Doors(to.Map).All(back => back.To.Map != map))
                    problems.Add($"{door}: no way back");
            }

        problems.Should().BeEmpty();
    }

    [Test]
    public void EveryPartOfAstrid_ShouldBeReachable()
    {
        var seen = new HashSet<string> { "astridEntrance" };
        var queue = new Queue<string>(seen);

        while (queue.TryDequeue(out var map))
            foreach (var next in Doors(map).Select(door => door.To.Map).Where(seen.Add))
                queue.Enqueue(next);

        seen.Should().BeEquivalentTo(Astrid.Select(name => $"astrid{name}"));
    }

    //Kyros teaches the Disciples there, so they have to be able to come back
    [Test]
    [Arguments(BaseClass.Monk, true)]
    [Arguments(BaseClass.Disciple, true)]
    [Arguments(BaseClass.Druid, false)]
    [Arguments(BaseClass.Peasant, false)]
    [Arguments(BaseClass.Warrior, false)]
    [Arguments(BaseClass.Rogue, false)]
    [Arguments(BaseClass.Wizard, false)]
    [Arguments(BaseClass.Priest, false)]
    public void SapphireStream_ShouldOnlyLetInMonksAndDisciples(BaseClass baseClass, bool letsIn)
    {
        var player = World.CreatePlayer(GetMap("suomiVillageWay"), 30, baseClass);
        player.WalkOn("suomiVillageWay", 16, 0);

        var worldMap = player.Aisling.ActiveObject.TryGet<WorldMap>()!;
        worldMap.Nodes.Values.Single(node => node.NodeKey == "sapphireStreamPass").OnClick(player.Aisling);

        if (letsIn)
            player.WaitForMap("sapphireStreamPass");
        else
            Thread.Sleep(300);

        (player.Aisling.MapInstance.InstanceId == "sapphireStreamPass").Should().Be(letsIn);
        player.Events.Contains("Only monks may enter the Sapphire Stream.").Should().Be(!letsIn);

        if (letsIn)
            return;

        //the world map opens a second time, and the other places on it still work
        Moq.Mock.Get(player.Aisling.Client).Verify(client => client.SendWorldMap(worldMap), Moq.Times.Exactly(2));
        worldMap.Nodes.Values.Single(node => node.NodeKey == "astridEntrance").OnClick(player.Aisling);
        player.WaitForMap("astridEntrance");
        player.Aisling.MapInstance.InstanceId.Should().Be("astridEntrance");
    }

    [Test]
    public void TheWorldMap_ShouldPlayItsOwnTrack()
    {
        var player = World.CreatePlayer(GetMap("suomiVillageWay"), 29);

        player.WalkOn("suomiVillageWay", 16, 0);
        player.Events.Should().Contain("[sound 15]");
        player.Events.Clear();

        var worldMap = player.Aisling.ActiveObject.TryGet<WorldMap>()!;
        worldMap.Nodes.Values.Single(node => node.NodeKey == "astridEntrance").OnClick(player.Aisling);
        player.WaitForMap("astridEntrance");

        //the entrance has the same track as the world map, so it plays on
        player.Events.Should().NotContain(message => message.StartsWith("[sound"));

        Walk(player, "astridEntrance", 0, 16, "astridSouth", 38, 6);
        player.Events.Should().Contain("[sound 7]");
    }

    [Test]
    [Arguments(20, false)]
    [Arguments(21, true)]
    [Arguments(40, true)]
    [Arguments(41, false)]
    public void Astrid_ShouldOnlyLetInLevels21To40(int level, bool letsIn)
    {
        foreach (var to in new[] { "astridSouth", "astridSouthEast" })
        {
            var player = World.CreatePlayer(GetMap("suomiVillage"), level);

            //anyone may stand in the entrance, which has no monsters
            player.Aisling.TraverseMap(GetMap("astridEntrance"), new Point(5, 10));
            player.WaitForMap("astridEntrance");

            var door = GetMap("astridEntrance").GetEntities<ReactorTile>()
                                               .First(tile => tile.ScriptVars.ContainsKey("warp")
                                                              && (tile.ScriptVars["warp"].GetRequired<Chaos.Geometry.Location>("destination").Map == to));

            player.WalkOn("astridEntrance", door.X, door.Y);

            if (letsIn)
                player.WaitForMap(to);
            else
                Thread.Sleep(300);

            player.Aisling.MapInstance.InstanceId.Should().Be(letsIn ? to : "astridEntrance");
        }
    }

    [Test]
    [Arguments("pravatHeart", "pricha", "Careful where you step")]
    [Arguments("pravatWestEntrance", "bahadir", "take it to Ozkan")]
    public void PravatsPeople_ShouldNotBeBanks(string map, string npc, string says)
    {
        var player = World.CreatePlayer(GetMap(map), 29);
        player.Click(GetMap(map).GetEntities<Merchant>().Single(merchant => merchant.Template.TemplateKey == npc));
        player.LastDialog.Should().Contain(says).And.NotContain("Deposit");
    }

    /// <summary>
    ///     Monsters use a door like players do, so without this they wander off to other maps
    /// </summary>
    [Test]
    public void Doors_ShouldKeepMonstersOnTheirOwnMap()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MapInstances");
        var doors = 0;

        foreach (var path in Directory.GetFiles(folder, "monsters.json", SearchOption.AllDirectories))
        {
            var reactors = Path.Combine(Path.GetDirectoryName(path)!, "reactors.json");
            using var monsters = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));

            if ((monsters.RootElement.GetArrayLength() == 0) || !File.Exists(reactors))
                continue;

            using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(reactors));

            foreach (var door in json.RootElement.EnumerateArray())
            {
                if (!door.GetProperty("scriptKeys").EnumerateArray().Any(key => key.GetString()!.EqualsI("warp")))
                    continue;

                door.GetProperty("shouldBlockPathfinding").GetBoolean().Should().BeTrue($"{reactors} {door.GetProperty("source")}");
                doors++;
            }
        }

        doors.Should().BeGreaterThan(1000);
    }

    [Test]
    public void AstridsMonsters_ShouldFitTheLevelLimits()
    {
        GetMap("astridEntrance").MonsterSpawns.Should().BeEmpty();

        foreach (var name in Astrid.Where(name => name != "Entrance"))
        {
            var map = GetMap($"astrid{name}");
            (map.MinimumLevel, map.MaximumLevel).Should().Be((21, 40), name);
            map.MonsterSpawns.Should().NotBeEmpty(name);

            foreach (var spawn in map.MonsterSpawns)
            {
                var monster = World.Get<Chaos.Services.Factories.Abstractions.IMonsterFactory>()
                                   .Create(spawn.MonsterTemplate.TemplateKey, World.CreateMap(), new Point(5, 5));

                monster.StatSheet.Level.Should().BeInRange(21, 40, monster.Name);
                monster.Name.Should().MatchRegex("^(Wolf|Kobold|Goblin)");
                monster.Skills.Should().NotBeEmpty(monster.Name);
                monster.Spells.Should().NotBeEmpty(monster.Name);

                //every item in the loot table exists
                for (var i = 0; i < 500; i++)
                    monster.LootTable?.GenerateLoot().ToList();
            }

            map.Update(TimeSpan.FromMinutes(9));
            map.GetEntities<Monster>().Count().Should().Be(30, name);
            map.GetEntities<Monster>().Should().OnlyContain(monster => !map.IsWall(monster), name);
        }
    }

    [Test]
    [Arguments("South", "Wolf,Kobold Pup,Kobold Shaman Pup")]
    [Arguments("SouthEast", "Kobold,Kobold Shaman Pup,Kobold Shaman")]
    [Arguments("NorthEast", "Wolf,Kobold Pup,Kobold,Kobold Shaman Pup,Kobold Shaman")]
    [Arguments("Center", "Kobold,Kobold Shaman")]
    [Arguments("SouthWest", "Wolf,Kobold,Kobold Shaman")]
    [Arguments("North", "Goblin Warrior,Goblin Guard,Goblin Shaman")]
    [Arguments("NorthWest", "Goblin Warrior,Goblin Guard,Goblin Shaman")]
    public void AstridsMonsters_ShouldBeOnTheirOwnFloors(string map, string names)
        => GetMap($"astrid{map}").MonsterSpawns.Select(spawn => spawn.MonsterTemplate.Name).Should().BeEquivalentTo(names.Split(','));

    [Test]
    [Arguments("astridKoboldShaman30", true)]
    [Arguments("astridKoboldShamanPup23", false)]
    public void AKoboldShaman_ShouldLookLikeAWolfUntilItFights(string key, bool attacked)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 29);
        player.Aisling.UserStatSheet.AddBonus(new Chaos.Models.Data.Attributes { MaximumHp = 1000 });
        player.Aisling.UserStatSheet.SetHp(1000);
        var shaman = World.Get<Chaos.Services.Factories.Abstractions.IMonsterFactory>().Create(key, map, new Point(5, 5));
        map.AddEntity(shaman, new Point(5, 5));

        shaman.Script.Update(TimeSpan.FromMilliseconds(10));
        shaman.Sprite.Should().Be(2);

        if (attacked)
            shaman.Script.OnAttacked(player.Aisling, 1);
        else
        {
            //monsters notice someone after they've been close for a while
            shaman.ApproachTime[player.Aisling] = DateTime.UtcNow.AddSeconds(-2);
            shaman.Script.Update(TimeSpan.FromMilliseconds(300));
            shaman.Target.Should().Be(player.Aisling);
        }

        shaman.Sprite.Should().Be(50);
    }

    [Test]
    [Arguments("pietTavern", "lia", "brandy,wine", "brandy,wine")]
    [Arguments("pietRestaurant", "alleen", "baguette,grapes,chicken,beef,cherry", "")]
    [Arguments("pietMagicShop", "appie", "uncutRuby,hybrasylFragment,uncutHybrasyl", "uncutRuby,hybrasylFragment,uncutHybrasyl")]
    public void PietsShops_ShouldTradeTheirGoods(string map, string npc, string sells, string buys)
    {
        var merchant = GetMap(map).GetEntities<Merchant>().Single(m => m.Template.TemplateKey == npc);
        var player = World.CreatePlayer(World.CreateMap(), 29);

        merchant.ItemsForSale.Select(item => item.Template.TemplateKey).Should().BeEquivalentTo(sells.Split(','));
        merchant.ItemsToBuy.Select(item => item.Template.TemplateKey).Should().BeEquivalentTo(buys.Split(',', StringSplitOptions.RemoveEmptyEntries));

        //selling back must never make a profit
        merchant.ItemsForSale.Should().OnlyContain(item => item.Template.SellValue < item.Template.BuyCost);

        player.Click(merchant);
        player.LastDialog.Should().Contain("<Buy>");
        player.LastDialog.Contains("<Sell>").Should().Be(buys.Length > 0);
        player.Pick("Buy");
        player.LastDialog.Should().StartWith(merchant.Name);
    }

    [Test]
    [Arguments("baguette", 10, 0)]
    [Arguments("cherry", 50, 0)]
    [Arguments("wine", 0, 125)]
    public void PietsFoodAndDrink_ShouldRestoreALittle(string itemKey, int health, int mana)
    {
        var player = World.CreatePlayer(World.CreateMap(), 29);
        var stats = player.Aisling.UserStatSheet;
        stats.AddBonus(new Chaos.Models.Data.Attributes { MaximumHp = 1000, MaximumMp = 1000 });
        stats.SetHp(100);
        stats.SetMp(100);

        player.Give(itemKey, 2);
        player.Aisling.Inventory.First(item => item.Template.TemplateKey == itemKey).Script.OnUse(player.Aisling);

        (stats.CurrentHp, stats.CurrentMp).Should().Be((100 + health, 100 + mana));
        player.Count(itemKey).Should().Be(1);
    }
}
