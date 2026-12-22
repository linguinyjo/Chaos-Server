#region
using System.Text.Json;
using System.Text.RegularExpressions;
using Chaos.Models.Panel;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Lynith Beach and the pirate ship: every door leads somewhere that leads back, the raft only takes you aboard in a
///     pirate bandanna, and the cook in the galley serves you a tentacle
/// </summary>
[NotInParallel]
public sealed class LynithPirateShipTests
{
    private static QuestWorld World = null!;

    private static readonly string Instances = Path.Combine(
        QuestWorld.RepositoryRoot,
        "Data",
        "Configuration",
        "MapInstances",
        "lynithBeach");

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    //the maps every warp of an instance leads to
    private static List<string> WarpsTo(string instance)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Instances, instance, "reactors.json")));

        return json.RootElement
                   .EnumerateArray()
                   .Where(reactor => reactor.GetProperty("scriptVars").TryGetProperty("warp", out _))
                   .Select(reactor => Regex.Match(
                                               reactor.GetProperty("scriptVars")
                                                      .GetProperty("warp")
                                                      .GetProperty("destination")
                                                      .GetString()!,
                                               @"^(\w+):")
                                           .Groups[1]
                                           .Value)
                   .ToList();
    }

    private static void Wear(TestPlayer player, string itemKey)
    {
        var item = World.Get<IItemFactory>()
                        .Create(itemKey);

        player.Aisling
              .Equipment
              .TryEquip(item.Template.EquipmentType!.Value, item, out _)
              .Should()
              .BeTrue();
    }

    [Test]
    public void EveryDoor_ShouldLeadSomewhereThatLeadsBack()
    {
        var instances = Directory.GetDirectories(Instances)
                                 .Select(Path.GetFileName)
                                 .ToList();

        foreach (var instance in instances)
            foreach (var destination in WarpsTo(instance!).Distinct())
            {
                instances.Should().Contain(destination, $"{instance} warps to {destination}");

                //the beach takes you back to the ship by the raft, which asks first
                var back = destination == "southLynithBeach" ? WarpsTo(destination).Append("pirateShip") : WarpsTo(destination);

                back.Should()
                    .Contain(instance, $"{destination} should lead back to {instance}");
            }
    }

    [Test]
    public void TheRaft_ShouldOnlyTakeYouAboard_InAPirateBandanna()
    {
        var player = World.CreatePlayer(World.CreateMap());

        player.WalkOn("southLynithBeach", 44, 17);
        player.LastDialog.Should().Contain("This craft leads to the Pirate Ship");
        player.Pick("Yes");
        player.LastDialog.Should().Contain("won't let a stranger on board");

        Wear(player, "redPirateBandanna");
        player.WalkOn("southLynithBeach", 44, 17);
        player.Pick("Yes");
        player.WaitForMap("pirateShip");

        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("pirateShip");
        player.Aisling.X.Should().Be(13);
        player.Aisling.Y.Should().Be(10);
    }

    [Test]
    public void Swabbie_ShouldServeAnOctopusTentacle()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map);
        player.Aisling.UserStatSheet.SetMaxWeight(100);
        var swabbie = World.CreateNpc(map, "swabbie");

        player.Click(swabbie);
        player.Pick("So where's the Captain?");
        player.Pick("What key?");
        player.Pick("What's the Great Power?");
        player.Pick("I'll have the octopus tentacle.");

        player.Count("tentacle").Should().Be(1);
        player.LastDialog.Should().Be("[closed]");
    }
}
