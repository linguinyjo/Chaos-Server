#region
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Extensions;
using Chaos.Geometry;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Tagor;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The training room in Tagor: both stairs lead to it, Darragh sells time with the dummies, and the dummies can only
///     be targeted from inside of the fence
/// </summary>
[NotInParallel]
public sealed class WarriorTrainingRoomTests
{
    private static QuestWorld World = null!;
    private static MapInstance Room = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        World = new QuestWorld();

        Room = World.Get<ISimpleCache>()
                    .Get<MapInstance>("warriorTrainingRoom");
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static (TestPlayer Player, Merchant Darragh) Visit(int gold)
    {
        var player = World.CreatePlayer(Room);
        player.Aisling.SetLocation(WarriorTrainingRoom.OutsidePoint);
        player.Aisling.TryGiveGold(gold);

        return (player, Room.GetEntities<Merchant>().Single());
    }

    private static Monster CreateDummy()
        => World.Get<IMonsterFactory>()
                .Create("trainingDummy", Room, new Point(13, 13));

    [Test]
    [Arguments(4, 1)]
    [Arguments(9, 1)]
    public void BothStairs_ShouldLeadToTheRoom(int x, int y)
    {
        var player = World.CreatePlayer(World.CreateMap());
        player.WalkOn("warriorHallway2", x, y);
        player.WaitForMap("warriorTrainingRoom");

        player.Aisling.MapInstance.InstanceId.Should().Be("warriorTrainingRoom");
        (player.Aisling.X, player.Aisling.Y).Should().Be((2, 9));

        player.WalkOn("warriorTrainingRoom", 1, 10);
        player.WaitForMap("warriorHallway2");
        (player.Aisling.X, player.Aisling.Y).Should().Be((9, 2));
    }

    [Test]
    public void EveryLandingSpot_ShouldBeWalkable()
    {
        Room.IsWall(new Point(2, 9)).Should().BeFalse();
        Room.IsWall(WarriorTrainingRoom.InsidePoint).Should().BeFalse();
        Room.IsWall(WarriorTrainingRoom.OutsidePoint).Should().BeFalse();
        WarriorTrainingRoom.IsInsideFence(WarriorTrainingRoom.InsidePoint).Should().BeTrue();
        WarriorTrainingRoom.IsInsideFence(WarriorTrainingRoom.OutsidePoint).Should().BeFalse();

        //the fence is closed all the way around
        for (var i = 8; i <= 27; i++)
            foreach (var point in new[] { new Point(i, 8), new Point(i, 27), new Point(8, i), new Point(27, i) })
                Room.IsWall(point).Should().BeTrue(point.ToString());
    }

    [Test]
    [Arguments("30 minutes for 25,000 gold", 25000, 30)]
    [Arguments("1 hour for 50,000 gold", 50000, 60)]
    [Arguments("2 hours for 120,000 gold", 120000, 120)]
    public void Paying_ShouldLetThePlayerInAndOutUntilTimeRunsOut(string option, int price, int minutes)
    {
        (var player, var darragh) = Visit(price + 10000);

        player.Click(darragh);
        player.Pick(option);
        player.Aisling.Gold.Should().Be(10000);
        WarriorTrainingRoom.IsInsideFence(player.Aisling).Should().BeTrue();

        player.Click(darragh);
        player.Pick("Let me out");
        WarriorTrainingRoom.IsInsideFence(player.Aisling).Should().BeFalse();

        //going back in is free
        player.Click(darragh);
        player.Pick($"Let me in ({minutes} minutes left)");
        player.Aisling.Gold.Should().Be(10000);
        WarriorTrainingRoom.IsInsideFence(player.Aisling).Should().BeTrue();
    }

    [Test]
    [Arguments("30 minutes for 25,000 gold", 24999)]
    [Arguments("1 hour for 50,000 gold", 49999)]
    [Arguments("2 hours for 120,000 gold", 119999)]
    public void WithoutEnoughGold_ShouldStayOutside(string option, int gold)
    {
        (var player, var darragh) = Visit(gold);

        player.Click(darragh);
        player.Pick(option);

        player.LastDialog.Should().Contain("enough gold");
        player.Aisling.Gold.Should().Be(gold);
        WarriorTrainingRoom.IsInsideFence(player.Aisling).Should().BeFalse();
    }

    [Test]
    public async Task BeingInsideWithoutAPass_ShouldPutThePlayerBackOutside()
    {
        (var player, _) = Visit(0);
        player.Aisling.SetLocation(WarriorTrainingRoom.InsidePoint);

        //the map can be updating itself at the same time, so wait for its turn
        await using (await Room.Sync.WaitAsync())
            Room.Script.Update(TimeSpan.FromSeconds(2));

        (player.Aisling.X, player.Aisling.Y).Should().Be((WarriorTrainingRoom.OutsidePoint.X, WarriorTrainingRoom.OutsidePoint.Y));
    }

    [Test]
    [Arguments(6, 12, false)]
    [Arguments(28, 23, false)]
    [Arguments(11, 12, true)]
    [Arguments(9, 18, true)]
    public void Dummies_ShouldOnlyBeTargetableFromInside(int x, int y, bool expected)
    {
        (var player, _) = Visit(0);
        player.Aisling.SetLocation(new Point(x, y));
        var dummy = CreateDummy();

        foreach (var filter in new[] { TargetFilter.None, TargetFilter.AliveOnly, TargetFilter.HostileOnly })
            filter.IsValidTarget(player.Aisling, dummy).Should().Be(expected, filter.ToString());

        var spell = World.Get<ISpellFactory>().Create("ard_cradh");
        player.Aisling.UserStatSheet.AddBonus(new Attributes { MaximumMp = 5000 });
        player.Aisling.UserStatSheet.SetMp(5000);
        player.Aisling.UserStatSheet.SetHp(1);
        player.Aisling.CanUse(spell, dummy, null, out _).Should().Be(expected);
    }

    [Test]
    public void Dummies_ShouldNotDie()
    {
        var dummy = CreateDummy();
        dummy.StatSheet.EffectiveAc.Should().Be(-99);
        dummy.StatSheet.EffectiveMaximumHp.Should().Be(1000000);
        Chaos.Formulae.RegenFormulae.Default.CalculateIntervalSecs(dummy).Should().Be(5);
        dummy.StatSheet.SubtractHp(5000000);
        dummy.IsAlive.Should().BeFalse();
        dummy.Script.OnDeath();
        dummy.StatSheet.HealthPercent.Should().Be(100);
    }

    [Test]
    public void EightDummies_ShouldStandOnTheirCarpets()
    {
        Room.GetEntities<Monster>()
            .Where(monster => monster.Template.TemplateKey == "trainingDummy")
            .Select(monster => (monster.X, monster.Y))
            .Should()
            .BeEquivalentTo([(13, 13), (22, 13), (16, 16), (19, 16), (16, 19), (19, 19), (13, 22), (22, 22)]);
    }
}
