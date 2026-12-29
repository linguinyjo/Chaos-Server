#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming a Disciple: Kyros, at the Sapphire Stream, wants ten pearls from the turtles, krakens and glupes of
///     Karlopos Island. Aoife makes the change for Kyros's letter. Donnan starts it, but doesn't say who to look for
/// </summary>
[NotInParallel]
public sealed class PathOfTheDiscipleTests
{
    private const string QUEST = "pathOfTheDisciple";
    private const string LETTER = "monkLetterOfRecommendation";
    private const string PEARL = "pearl";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player, string quest = QUEST) => World.Get<QuestService>().GetStage(player.Aisling, quest);

    private static void Start(TestPlayer player, string path, string answer)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "donnan"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick($"I want to become a {path}");
        player.Pick(answer);
    }

    private static void AskKyros(TestPlayer player, int pages)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "kyros"));
        player.Pick("Path of the Disciple");
        player.Next(pages);
    }

    private static TestPlayer CreateHunter()
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Monk);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        Start(player, "Disciple", "I will give everything");
        AskKyros(player, 2);
        StageOf(player).Should().Be("bringThePearls");

        return player;
    }

    [Test]
    public void TheWholeQuest_ShouldNeedTenPearls_AndMakeAMonkADisciple()
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Monk);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        Start(player, "Disciple", "I will give everything");

        //nothing drops before Kyros has asked
        player.Kill("karl1Turtle", 100);
        player.Count(PEARL).Should().Be(0);

        AskKyros(player, 2);

        //the turtles of other places have none
        player.Kill("pd4Turtle", 100);
        player.Kill("karl2Crab", 100);
        player.Count(PEARL).Should().Be(0);

        player.Give(PEARL, 9);
        AskKyros(player, 0);
        player.LastDialog.Should().Contain("Not ten yet");

        //never more than ten, all in one stack
        player.Kill("karl1Glupe", 300);
        player.Count(PEARL).Should().Be(10);
        player.Aisling.Inventory.Count(item => item.Template.TemplateKey == PEARL).Should().Be(1);

        AskKyros(player, 2);
        player.Count(PEARL).Should().Be(0);
        player.Count(LETTER).Should().Be(1);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Monk);

        //Kyros writes another if it gets lost
        player.Drop(LETTER, 1);
        AskKyros(player, 0);
        player.Count(LETTER).Should().Be(1);

        player.Click(World.CreateNpc(player.Aisling.MapInstance, "aoife"));
        player.Pick("Path of the Disciple");
        player.Next();
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Disciple");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Disciple);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
    }

    [Test]
    [Arguments("karl1Turtle")]
    [Arguments("karl2Turtle")]
    [Arguments("karl1Kraken")]
    [Arguments("karl1Glupe")]
    public void Pearls_ShouldDropFifteenPercentOfTheTime(string monster)
    {
        var player = CreateHunter();
        var pearls = 0;

        for (var i = 0; i < 2000; i++)
        {
            player.Kill(monster);

            if (player.Count(PEARL) == 0)
                continue;

            pearls++;
            player.Drop(PEARL, 1);
        }

        pearls.Should().BeInRange(220, 380);
    }

    [Test]
    public void ThePartysKill_ShouldCount_WhoeverLandsTheLastHit()
    {
        var monk = CreateHunter();
        var friend = World.CreatePlayer(monk.Aisling.MapInstance, 50);
        World.CreateGroup(friend, monk);

        for (var i = 0; i < 300; i++)
        {
            var turtle = World.Get<IMonsterFactory>().Create("karl1Turtle", monk.Aisling.MapInstance, new Point(12, 10));
            turtle.Items.Clear();
            monk.Aisling.MapInstance.SimpleAdd(turtle);
            turtle.Script.OnAttacked(friend.Aisling, 100);
            turtle.Trackers.LastDamagedBy = friend.Aisling;
            turtle.Script.OnDeath();
        }

        //straight into the monk's bag, and nothing for the friend, who isn't on the quest
        monk.Count(PEARL).Should().Be(10);
        friend.Count(PEARL).Should().Be(0);
    }

    [Test]
    public void ChoosingTheOtherPath_ShouldGiveUpThisOne()
    {
        var player = CreateHunter();
        Start(player, "Druid", "I will serve the balance");

        StageOf(player, "pathOfTheDruid").Should().Be("findTheDruids");
        player.Kill("karl1Turtle", 100);
        player.Count(PEARL).Should().Be(0);
    }
}
