#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming an Enchanter: the Fae Princess, in Shinewood 11, only talks to players who greet her. She wants 20 Vipers, Mantises
///     and Centipedes killed. Aoife makes the change for her letter
/// </summary>
[NotInParallel]
public sealed class PathOfTheEnchanterTests
{
    private const string QUEST = "pathOfTheEnchanter";
    private const string LETTER = "wizardLetterOfRecommendation";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player) => World.Get<QuestService>().GetStage(player.Aisling, QUEST);

    private static void Greet(TestPlayer player, Merchant princess, int pages)
    {
        princess.Script.OnPublicMessage(player.Aisling, "Greetings, my princess!");
        player.Pick("Path of the Enchanter");
        player.Next(pages);
    }

    private static void StartAtLogan(TestPlayer player, string path, string choice)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "logan"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick($"I want to become an {path}");
        player.Pick(choice);
    }

    [Test]
    public void TheWholeQuest_ShouldNeedSixtyKills_AndMakeAWizardAnEnchanter()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Wizard);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        var princess = World.CreateNpc(map, "faePrincess");

        StartAtLogan(player, "Enchanter", "I will master the mind");
        player.Dialogs.Should().NotContain(dialog => dialog.Contains("Princess") || dialog.Contains("Shinewood"));
        player.LastDialog.Should().Contain("masters of enchantment are the faeries").And.Contain("hidden in amongst the trees");
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Wizard);

        //nothing counts before she has asked for it
        player.Kill("sw7Viper", 20);
        Greet(player, princess, 3);
        StageOf(player).Should().Be("clearTheForest");

        player.Kill("sw7Viper", 25);
        player.Kill("sw7Mantis", 20);
        player.Kill("sw7Centipede", 19);
        StageOf(player).Should().Be("clearTheForest");
        Greet(player, princess, 0);
        player.LastDialog.Should().Contain("I still hear them");

        player.Kill("sw7Centipede");
        StageOf(player).Should().Be("returnToPrincess");
        Greet(player, princess, 2);
        player.Count(LETTER).Should().Be(1);

        player.Click(World.CreateNpc(map, "aoife"));
        player.Pick("Path of the Enchanter");
        player.Next();
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Enchanter");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Enchanter);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
    }

    [Test]
    public void StartingTheOtherWizardPath_ShouldGiveThisOneUp()
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Wizard);

        StartAtLogan(player, "Enchanter", "I will master the mind");
        StageOf(player).Should().Be("findPrincess");
        StartAtLogan(player, "Elementalist", "I will master all four");
        StageOf(player).Should().Be(Quest.NOT_STARTED);
    }

    [Test]
    public void ThePrincess_ShouldOnlyTalk_ToPlayersWhoGreetHer()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Wizard);
        var other = World.CreatePlayer(map, 50, BaseClass.Wizard);
        var princess = World.CreateNpc(map, "faePrincess");

        player.Click(princess);
        princess.Script.OnPublicMessage(player.Aisling, "hello");
        player.Dialogs.Should().BeEmpty();
        player.Events.Should().Contain(message => message.Contains("greetings"));

        princess.Script.OnPublicMessage(player.Aisling, "GREETINGS");
        player.LastDialog.Should().Contain("I am the princess fae of Shinewood Forest");
        other.Dialogs.Should().BeEmpty();

        //everyone else still talks when they are clicked
        player.Click(World.CreateNpc(map, "logan"));
        player.LastDialog.Should().StartWith("Logan");
    }

    [Test]
    public void ThePrincess_ShouldBeInShinewood11_CloseToWherePlayersCanWalk()
    {
        var map = World.Get<Chaos.Storage.Abstractions.ISimpleCache>().Get<Chaos.Collections.MapInstance>("shinewoodForest11");
        var princess = map.GetEntities<Merchant>().Single(merchant => merchant.Template.TemplateKey == "faePrincess");
        (princess.X, princess.Y, princess.Sprite).Should().Be((71, 37, 492));

        //every tile that can be reached from the way in
        var reached = new HashSet<(int X, int Y)> { (37, 98) };
        var queue = new Queue<(int X, int Y)>(reached);

        while (queue.TryDequeue(out var tile))
            foreach (var next in new[] { (tile.X + 1, tile.Y), (tile.X - 1, tile.Y), (tile.X, tile.Y + 1), (tile.X, tile.Y - 1) })
                if (map.IsWithinMap(new Chaos.Geometry.Point(next.Item1, next.Item2))
                    && !map.IsWall(new Chaos.Geometry.Point(next.Item1, next.Item2))
                    && reached.Add(next))
                    queue.Enqueue(next);

        //she is drawn into the map itself, in two halves. The npc on top of her is invisible, and only listens
        map.Template.Tiles[70, 37].LeftForeground.Should().Be(8555);
        map.Template.Tiles[71, 37].LeftForeground.Should().Be(8556);
        map.Template.Tiles[71, 37].RightForeground.Should().Be(8557);
        reached.Should().NotContain((71, 37)).And.Contain((70, 37)).And.Contain((71, 38)).And.Contain((72, 37));
    }
}
