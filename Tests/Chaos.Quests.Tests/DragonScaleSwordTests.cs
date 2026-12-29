#region
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The start of the Dragon Scale Sword: Theradus in the Mileth tavern tells you about the sword in exchange for an
///     octopus tentacle from the pirate ship
/// </summary>
[NotInParallel]
public sealed class DragonScaleSwordTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    public void Theradus_ShouldOnlyTellAboutTheSword_FromLevel11()
    {
        var map = World.CreateMap();
        var theradus = World.CreateNpc(map, "theradus");

        var tooLow = World.CreatePlayer(map, 10);
        tooLow.Click(theradus);
        tooLow.LastDialog.Should().NotContain("Dragon Scale sword");

        var highEnough = World.CreatePlayer(map, 11);
        highEnough.Click(theradus);
        highEnough.LastDialog.Should().Contain("Dragon Scale sword");
    }

    [Test]
    public void Theradus_ShouldTakeTheTentacle_OnlyWhenYouHandItOver()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 20);
        var theradus = World.CreateNpc(map, "theradus");
        player.Give("tentacle");

        player.Click(theradus);
        player.LastDialog.Should().Contain("So you want to know about the Dragon Scale sword");
        player.Next();
        player.LastDialog.Should().Contain("craving for some");
        player.Next();
        player.LastDialog.Should().Contain("You have any?");

        //not yet
        player.Pick("I'll be back.");
        player.Count("tentacle").Should().Be(1);

        player.Click(theradus);
        player.LastDialog.Should().Contain("You have any?");
        player.Pick("Yes, here you go.");
        player.LastDialog.Should().Contain("Here is what I know");
        player.Next();
        player.LastDialog.Should().Contain("step on it's eye");

        player.Count("tentacle").Should().Be(0);
    }

    [Test]
    public void SteppingOnTheEye_ShouldWakeTheDragon_AndTheradusRewardsItsDeath()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 20);
        player.Aisling.UserStatSheet.SetMaxWeight(100);
        var theradus = World.CreateNpc(map, "theradus");
        player.Give("tentacle");

        player.Click(theradus);
        player.Next(2);
        player.Pick("Yes, here you go.");
        player.Next();

        //the eye wakes one dragon, however often it is stepped on
        player.WalkOn("shinewoodForest8", 10, 22);
        player.WalkOn("shinewoodForest8", 10, 22);
        map.GetEntities<Chaos.Models.World.Monster>()
           .Count(monster => monster.Template.TemplateKey == "sw8Dragon")
           .Should()
           .Be(1);

        var dragon = map.GetEntities<Chaos.Models.World.Monster>().Single(monster => monster.Template.TemplateKey == "sw8Dragon");
        dragon.StatSheet.OffenseElement.Should().Be(Chaos.DarkAges.Definitions.Element.Fire);
        dragon.StatSheet.DefenseElement.Should().Be(Chaos.DarkAges.Definitions.Element.Fire);

        player.Kill("sw8Dragon");

        //the sword is the dragon's loot. theradus gives experience for telling him about it
        var exp = player.Aisling.UserStatSheet.TotalExp;
        player.Click(theradus);
        player.LastDialog.Should().Contain("You found it!");
        player.Next();
        (player.Aisling.UserStatSheet.TotalExp - exp).Should().Be(20000);

        //once only: afterwards Theradus just says hello
        player.Give("tentacle");
        player.Click(theradus);
        player.LastDialog.Should().NotContain("Dragon Scale sword");
    }

    [Test]
    public void Theradus_WithoutATentacle_ShouldAskForSeafood()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 20);
        var theradus = World.CreateNpc(map, "theradus");

        player.Click(theradus);
        player.Next(2);
        player.Click(theradus);

        player.LastDialog.Should().Contain("octopus tentacle");
    }
}
