#region
using System.Text;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
using Point = Chaos.Geometry.Point;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     East Woodland 14-1 to 20-1, behind the last trail of the Crossroads
/// </summary>
[NotInParallel]
public sealed class EastWoodlandTests
{
    private const string CROSSROADS = "eastWoodlandCrossroads";

    private static readonly string[] Areas = ["14-1", "15-1", "16-1", "17-1", "17-2", "18-1", "19-1", "19-2", "20-1"];

    //as drawn on the map of East Woodland
    private static readonly (string A, string B)[] Neighbours =
    [
        ("14-1", "15-1"), ("15-1", "16-1"), ("15-1", "18-1"), ("16-1", "17-1"), ("16-1", "17-2"), ("18-1", "19-1"), ("18-1", "19-2"),
        ("19-2", "20-1")
    ];

    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string Key(string area) => $"eastWoodland{area}";

    private static MapInstance GetMap(string key) => World.Get<ISimpleCache>().Get<MapInstance>(key);

    private static List<(Point From, Chaos.Geometry.Location To)> Doors(string key)
        => GetMap(key).GetEntities<ReactorTile>()
                      .Where(tile => tile.ScriptVars.ContainsKey("warp"))
                      .Select(tile => (Point.From(tile), tile.ScriptVars["warp"].GetRequired<Chaos.Geometry.Location>("destination")))
                      .ToList();

    [Test]
    public void TheAreas_ShouldBeJoinedAsOnTheMap()
    {
        var expected = Neighbours.SelectMany(pair => new[] { (Key(pair.A), Key(pair.B)), (Key(pair.B), Key(pair.A)) })
                                 .Append((Key("14-1"), CROSSROADS));

        Areas.SelectMany(area => Doors(Key(area)).Select(door => (Key(area), door.To.Map)).Distinct())
             .Should()
             .BeEquivalentTo(expected);

        Doors(CROSSROADS).Count(door => door.To.Map == Key("14-1")).Should().Be(2);
    }

    [Test]
    public void EveryDoor_ShouldLeadToFreeGround_NextToTheWayBack()
    {
        foreach (var map in Areas.Select(Key).Append(CROSSROADS))
            foreach (var (from, to) in Doors(map).Where(door => (map != CROSSROADS) || (door.To.Map == Key("14-1"))))
            {
                var door = $"{map} {from} -> {to}";
                var target = GetMap(to.Map);
                var point = new Point(to.X, to.Y);

                GetMap(map).IsWall(from).Should().BeFalse(door);
                target.IsWall(point).Should().BeFalse(door);
                target.GetEntitiesAtPoints<ReactorTile>(point).Should().BeEmpty(door);

                Doors(to.Map)
                    .Should()
                    .Contain(
                        back => (back.To.Map == map)
                                && (Math.Abs(back.From.X - to.X) + Math.Abs(back.From.Y - to.Y) == 1)
                                && (Math.Abs(back.To.X - from.X) + Math.Abs(back.To.Y - from.Y) == 1),
                        door);
            }
    }

    [Test]
    [Arguments(40, false)]
    [Arguments(41, true)]
    [Arguments(99, true)]
    public void TheWayIn_ShouldBeForLevel41AndUp(int level, bool letsIn)
    {
        var player = World.CreatePlayer(GetMap(CROSSROADS), level);
        player.WalkOn(CROSSROADS, 21, 0);

        if (letsIn)
            player.WaitForMap(Key("14-1"));
        else
            Thread.Sleep(300);

        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(letsIn ? Key("14-1") : CROSSROADS);

        player.Events
              .Contains("You must be at least level 41 to enter this area.")
              .Should()
              .Be(!letsIn);
    }

    [Test]
    [Arguments("5-1", 14, 15, false)]
    [Arguments("5-1", 14, 16, true)]
    [Arguments("5-1", 13, 16, true)]
    [Arguments("5-1", 14, 40, true)]
    [Arguments("5-1", 14, 41, false)]
    [Arguments("6-1", 17, 20, false)]
    [Arguments("6-1", 17, 21, true)]
    public void TheEarlierTrails_ShouldOpenAtTheirLevel(string area, int x, int level, bool letsIn)
    {
        var player = World.CreatePlayer(GetMap(CROSSROADS), level);
        player.WalkOn(CROSSROADS, x, 0);

        if (letsIn)
            player.WaitForMap(Key(area));
        else
            Thread.Sleep(300);

        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(letsIn ? Key(area) : CROSSROADS);
    }

    [Test]
    [Arguments("14-1", 55, "GoblinWarrior,GoblinGuard,Hobgoblin")]
    [Arguments("15-1", 62, "GoblinGuard,Hobgoblin,Shrieker")]
    [Arguments("16-1", 68, "GoblinGuard,Hobgoblin,Shrieker")]
    [Arguments("17-1", 75, "Hobgoblin,Shrieker,Wisp")]
    [Arguments("17-2", 75, "Hobgoblin,Shrieker,Wisp")]
    [Arguments("18-1", 82, "Hobgoblin,Shrieker,Wisp")]
    [Arguments("19-1", 88, "Shrieker,Wisp,Faerie")]
    [Arguments("19-2", 88, "Shrieker,Wisp,Faerie")]
    [Arguments("20-1", 95, "Shrieker,Wisp,Faerie")]
    public void Monsters_ShouldBeOnTheirOwnFloors(string area, int level, string kinds)
    {
        var map = GetMap(Key(area));
        var floor = area[..2];

        map.MonsterSpawns.Select(spawn => spawn.MonsterTemplate.TemplateKey)
           .Should()
           .BeEquivalentTo(kinds.Split(',').Select(kind => $"ew{floor}{kind}"));

        map.Update(TimeSpan.FromMinutes(12));

        var monsters = map.GetEntities<Monster>().ToList();
        monsters.Count.Should().Be(26);
        monsters.Should().OnlyContain(monster => !map.IsWall(monster) && (monster.StatSheet.Level == level));

        foreach (var spawn in map.MonsterSpawns)
            spawn.MonsterTemplate.SpellTemplateKeys.Should().Contain(["mor_sal", "mor_athar", "mor_creag", "mor_srad", "pramh", "puinsein", "suain"]);
    }

    //what a mor spell takes from a player with 25 AC and a dark belt. The monsters have the int and magic attack of their level
    [Test]
    [Arguments("karl3Slug", 1037)]
    [Arguments("karl3Spore", 1094)]
    [Arguments("karl3Octopus", 1026)]
    [Arguments("karl4Octopus", 1095)]
    [Arguments("karl4Gog", 1147)]
    [Arguments("hmWalkingZombie", 988)]
    [Arguments("hmUnseelieWisp", 1011)]
    [Arguments("hmGreenWidow", 1038)]
    [Arguments("hmNikuru", 1009)]
    [Arguments("hmSgriosHorse", 1053)]
    [Arguments("ew14Hobgoblin", 920)]
    [Arguments("ew17Wisp", 1420)]
    [Arguments("ew20Wisp", 1870)]
    public void MorSpells_ShouldHitADarkBeltFor(string monsterKey, int expected)
    {
        var (monster, player) = Fight(monsterKey);
        var sheet = player.Aisling.UserStatSheet;
        sheet.AddBonus(new Chaos.Models.Data.Attributes { Ac = 25 - sheet.EffectiveAc });
        sheet.SetDefenseElement(Element.Darkness);

        var hit = Cast(monster, player, "mor_sal");
        Console.WriteLine($"HIT {monsterKey}: {hit}");
        hit.Should().BeCloseTo(expected, 20);
    }

    [Test]
    [Arguments("pramh")]
    [Arguments("puinsein")]
    [Arguments("suain")]
    [Arguments("mor cradh")]
    public void Monsters_ShouldBeAbleToCastTheirDebuffs(string name)
    {
        var (monster, player) = Fight("ew14GoblinGuard");
        var spell = monster.Spells.Single(spell => spell.Template.Name == name);

        //some of them can be resisted
        for (var i = 0; (i < 50) && !player.Aisling.Effects.Contains(name.Replace(" ", "")) && !player.Aisling.Effects.Contains(name); i++)
            monster.TryUseSpell(spell, player.Aisling.Id);

        (player.Aisling.Effects.Contains(name) || player.Aisling.Effects.Contains(name.Replace(" ", ""))).Should().BeTrue();
    }

    private static (Monster, TestPlayer) Fight(string monsterKey)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 60);
        player.Aisling.UserStatSheet.AddBonus(new Chaos.Models.Data.Attributes { MaximumHp = 100_000 });
        player.Aisling.UserStatSheet.SetHp(100_000);

        var monster = World.Get<IMonsterFactory>().Create(monsterKey, map, new Point(player.Aisling.X + 1, player.Aisling.Y));
        map.SimpleAdd(monster);

        return (monster, player);
    }

    private static int Cast(Monster monster, TestPlayer player, string spellKey)
    {
        var spell = monster.Spells.Single(spell => spell.Template.TemplateKey == spellKey);

        for (var i = 0; i < 50; i++)
        {
            player.Aisling.UserStatSheet.SetHp(100_000);
            monster.TryUseSpell(spell, player.Aisling.Id);

            if (player.Aisling.StatSheet.CurrentHp < 100_000)
                break;
        }

        return 100_000 - player.Aisling.StatSheet.CurrentHp;
    }
}
