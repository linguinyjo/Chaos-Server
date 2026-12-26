#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming a Bishop: Erin sends a priest to Cormac in Mileth Church, who wants them to have Aurel's approval. That
///     costs 100,000 gold, and once Cormac hears of it, he wants the same. Aoife makes the change for Cormac's letter
/// </summary>
[NotInParallel]
public sealed class PathOfTheBishopTests
{
    private const string QUEST = "pathOfTheBishop";
    private const string LETTER = "priestLetterOfRecommendation";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player)
        => World.Get<QuestService>()
                .GetStage(player.Aisling, QUEST);

    private static void AskErin(TestPlayer player)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "erin"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.LastDialog.Should().Contain("<I want to become a Bard>").And.Contain("<I want to become a Bishop>");
        player.Pick("I want to become a Bishop");
        player.Pick("I will serve the Church");
    }

    private static void Ask(TestPlayer player, Merchant npc, int pages)
    {
        player.Click(npc);
        player.Pick("Path of the Bishop");
        player.Next(pages);
    }

    [Test]
    public void TheWholeQuest_ShouldCostTwoDonations_AndMakeAPriestABishop()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Priest);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        player.Aisling.TryGiveGold(250_000);
        var cormac = World.CreateNpc(map, "cormac");
        var aurel = World.CreateNpc(map, "aurel");

        AskErin(player);
        Ask(player, cormac, 2);
        player.LastDialog.Should().Contain("approval");

        //nobody mentions money before Aurel does
        player.Dialogs.Should().NotContain(dialog => dialog.Contains("gold") || dialog.Contains("donat"));
        StageOf(player).Should().Be("donateInTagor");

        foreach ((var npc, var pages, var stage) in new[] { (aurel, 2, "donateInTagor"), (cormac, 2, "donateInMileth") })
        {
            if (npc == cormac)
            {
                //his greed shows in the same conversation, as soon as he hears about the donation
                StageOf(player).Should().Be("reportToCormac");
                Ask(player, cormac, 0);
                player.Pick("Yes, after I donated 100,000 gold");
                player.LastDialog.Should().Contain("How much?");
                player.Next();
                player.LastDialog.Should().Contain("To Tagor");
            }

            var gold = player.Aisling.Gold;

            //anything less is refused, and nothing is taken
            foreach (var amount in new[] { "25,000", "50,000" })
            {
                Ask(player, npc, pages);
                player.Pick($"Donate {amount} gold");
                player.LastDialog.Should().Contain("not nearly enough");
                player.Aisling.Gold.Should().Be(gold);
                StageOf(player).Should().Be(stage);
            }

            Ask(player, npc, pages);
            player.Pick("Donate 100,000 gold");

            //Cormac has two things to say, and the gold is taken with the letter
            if (npc == cormac)
                player.Next();

            player.Aisling.Gold.Should().Be(gold - 100_000);
            StageOf(player).Should().NotBe(stage);
        }

        player.Aisling.Gold.Should().Be(50_000);
        player.Count(LETTER).Should().Be(1);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Priest);

        Ask(player, World.CreateNpc(map, "aoife"), 1);
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Bishop");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Bishop);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
    }

    [Test]
    public void APlayerWithoutEnoughGold_ShouldNotGetThrough()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Priest);
        player.Aisling.TryGiveGold(99_999);
        AskErin(player);
        Ask(player, World.CreateNpc(map, "cormac"), 2);
        Ask(player, World.CreateNpc(map, "aurel"), 2);
        player.Pick("Donate 100,000 gold");

        player.Aisling.Gold.Should().Be(99_999);
        player.Events.Should().Contain("You need 100000 gold");
        StageOf(player).Should().Be("donateInTagor");
    }

    [Test]
    public void MilethChurch_ShouldHaveADoorBothWays_AndCormacInside()
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Priest);

        player.WalkOn("milethVillage", 40, 75);
        player.WaitForMap("milethChurch");
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be("milethChurch");

        player.Aisling
              .MapInstance
              .GetEntities<Merchant>()
              .Should()
              .ContainSingle(merchant => merchant.Template.TemplateKey == "cormac");

        player.WalkOn("milethChurch", 8, 24);
        player.WaitForMap("milethVillage");
        (player.Aisling.X, player.Aisling.Y).Should().Be((40, 76));
    }
}
