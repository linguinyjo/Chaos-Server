#region
using System.Globalization;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Schemas.Templates;
using Chaos.Scripting.QuestScripts.DarkThings;
using Chaos.Scripting.QuestScripts.TrainingQuest;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Plays the beginner quests around Mileth that used to be scripts: Spare a stick, A Journey to Suomi, Devlin's
///     ingredients, the Training quest and Dark things. The text is read from the quests, so that they can be reworded
///     without breaking these tests
/// </summary>
[NotInParallel]
public sealed class MilethQuestTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static QuestService Quests => World.Get<QuestService>();

    private static Quest GetQuest(string key)
    {
        World.Get<QuestRegistry>()
             .TryGetQuest(key, out var quest)
             .Should()
             .BeTrue($"the quest {key} should load");

        return quest!;
    }

    private static QuestStepSchema Step(Quest quest, string key) => quest.Data.Steps.Single(step => step.Key == key);

    private static string Continue(QuestStartSchema start) => start.Choices.Single(choice => choice.Outcome == QuestChoiceOutcome.Continue).Text;

    private static string Continue(QuestStepSchema step) => step.Choices.Single(choice => choice.Outcome == QuestChoiceOutcome.Continue).Text;

    /// <summary>
    ///     A new character, who can carry what the quests give them
    /// </summary>
    private static TestPlayer NewPlayer(Chaos.Collections.MapInstance map, int level, BaseClass baseClass)
    {
        var player = World.CreatePlayer(map, level, baseClass);
        player.Aisling.UserStatSheet.SetMaxWeight(100);

        return player;
    }

    /// <summary>
    ///     Clicks the npc and picks the quest from their menu
    /// </summary>
    private static void Talk(TestPlayer player, Merchant npc, Quest quest)
    {
        player.Click(npc);
        player.LastDialog.Should().Contain($"<{quest.Data.Title}>", $"{npc.Name} should have something to say about {quest.Data.Title}");
        player.Pick(quest.Data.Title);
    }

    /// <summary>
    ///     Clicks through the rest of a conversation that has no choices
    /// </summary>
    private static void Finish(TestPlayer player, int pages) => player.Next(pages - 1);

    [Test]
    public void SpareAStick_ShouldGiveAStickAndShield_ForBranchesFoundUnderTheTrees()
    {
        var quest = GetQuest("spareAStick");
        var branches = Step(quest, "collectBranches").Items.Single();
        var map = World.CreateMap();
        var player = NewPlayer(map, 1, BaseClass.Peasant);
        var callough = World.CreateNpc(map, "callough");

        Talk(player, callough, quest);
        player.Next();
        player.Pick(Continue(quest.Data.Start));
        Quests.GetStage(player.Aisling, quest).Should().Be("collectBranches");

        //branches turn up one walk at a time, and stop once there are enough
        var tile = branches.FoundOn!.Tiles[0];

        for (var i = 0; (i < 1000) && (player.Count("treeBranch") < branches.Count); i++)
            player.WalkOn(branches.FoundOn.Map, tile.X, tile.Y);

        player.Count("treeBranch").Should().Be(branches.Count);

        for (var i = 0; i < 50; i++)
            player.WalkOn(branches.FoundOn.Map, tile.X, tile.Y);

        player.Count("treeBranch").Should().Be(branches.Count);

        var exp = player.Aisling.UserStatSheet.TotalExp;
        Talk(player, callough, quest);

        Quests.HasCompleted(player.Aisling, "spareAStick").Should().BeTrue();
        player.Animations.Should().NotContain(50, "the quest gives no legend mark");
        player.Count("treeBranch").Should().Be(0);
        player.Count("stick").Should().Be(1);
        player.Count("woodenShield").Should().Be(1);
        (player.Aisling.UserStatSheet.TotalExp - exp).Should().Be(150);

        player.Click(callough);
        player.LastDialog.Should().NotContain($"<{quest.Data.Title}>");
    }

    [Test]
    public void SpareAStick_ShouldOnlyBeOfferedToPeasants()
    {
        var quest = GetQuest("spareAStick");
        var map = World.CreateMap();
        var player = NewPlayer(map, 5, BaseClass.Warrior);

        player.Click(World.CreateNpc(map, "callough"));
        player.LastDialog.Should().NotContain($"<{quest.Data.Title}>");
    }

    [Test]
    public void AJourneyToSuomi_ShouldDeliverGoransFruitToOona()
    {
        var quest = GetQuest("aJourneyToSuomi");
        var map = World.CreateMap();
        var player = NewPlayer(map, 4, BaseClass.Peasant);
        var oona = World.CreateNpc(map, "oona");
        var goran = World.CreateNpc(map, "goran");

        Talk(player, oona, quest);
        player.Pick(Continue(quest.Data.Start));
        player.Next();

        //Oona says how to get there while the player is on their way
        player.Click(oona);
        player.LastDialog.Should().Contain("<How do I get to Suomi?>");

        Talk(player, goran, quest);
        player.Count("shipmentOfFruit").Should().Be(1);

        player.Click(goran);
        player.Pick(quest.Data.Title);
        player.LastDialog.Should().Be($"Goran: {Step(quest, "deliverShipment").Reminders.Single(r => r.Npc == "goran").Text}");

        var gold = player.Aisling.Gold;
        Talk(player, oona, quest);

        Quests.HasCompleted(player.Aisling, "aJourneyToSuomi").Should().BeTrue();
        player.Count("shipmentOfFruit").Should().Be(0);
        (player.Aisling.Gold - gold).Should().Be(3000);
        player.Animations.Should().NotContain(50);
        player.Events.Should().Contain("[sound 42]");
        player.Aisling.Legend.ContainsKey("aJourneyToSuomi").Should().BeTrue("the quest log marks the quest as done by this legend mark");

        player.Click(oona);
        player.LastDialog.Should().NotContain("<How do I get to Suomi?>");
    }

    [Test]
    public void AJourneyToSuomi_ShouldNotBeOfferedBelowLevel4()
    {
        var quest = GetQuest("aJourneyToSuomi");
        var map = World.CreateMap();
        var player = NewPlayer(map, 3, BaseClass.Peasant);

        player.Click(World.CreateNpc(map, "oona"));
        player.LastDialog.Should().NotContain($"<{quest.Data.Title}>");
    }

    [Test]
    public void DevlinsIngredients_ShouldPayForEachIngredient()
    {
        var quest = GetQuest("devlinsIngredients");
        var map = World.CreateMap();
        var player = NewPlayer(map, 4, BaseClass.Peasant);
        var devlin = World.CreateNpc(map, "devlin");

        Talk(player, devlin, quest);
        Finish(player, quest.Data.Start.Pages.Count);
        Quests.GetStage(player.Aisling, quest).Should().Be("bringWax");

        //without the wax she reminds the player, and nothing changes
        Talk(player, devlin, quest);
        player.LastDialog.Should().Be($"Devlin: {Step(quest, "bringWax").Reminders[0].Text}");
        Quests.GetStage(player.Aisling, quest).Should().Be("bringWax");

        var gold = player.Aisling.Gold;
        player.Give("rawWax");
        Talk(player, devlin, quest);
        (player.Aisling.Gold - gold).Should().Be(300);

        player.Give("centipedeGland");
        Talk(player, devlin, quest);
        (player.Aisling.Gold - gold).Should().Be(800);

        Talk(player, devlin, quest);
        Finish(player, Step(quest, "finalTask").Pages.Count);
        Quests.GetStage(player.Aisling, quest).Should().Be("bringWing");

        player.Give("beeWing");
        Talk(player, devlin, quest);

        Quests.HasCompleted(player.Aisling, "devlinsIngredients").Should().BeTrue();
        (player.Aisling.Gold - gold).Should().Be(3800);
        player.Aisling.Legend.ContainsKey("devlinsIngredients").Should().BeTrue();
    }

    [Test]
    public void TrainingQuest_ShouldLeadFromRionaToVorlofAndDar_AndLetAoifeOfferAPath()
    {
        var quest = GetQuest("trainingQuest");
        var map = World.CreateMap();
        var player = NewPlayer(map, 1, BaseClass.Peasant);
        var riona = World.CreateNpc(map, "riona");
        var vorlof = World.CreateNpc(map, "vorlof");
        var dar = World.CreateNpc(map, "dar");
        var aoife = World.CreateNpc(map, "aoife");

        player.Click(aoife);
        player.LastDialog.Should().Contain("<I want to choose my path>");

        Talk(player, riona, quest);
        Finish(player, quest.Data.Start.Pages.Count);
        player.Events.Should().Contain(quest.Data.Start.Message!);

        //Riona only points the way from now on
        Talk(player, riona, quest);
        player.LastDialog.Should().Be($"Riona: {Step(quest, "meetVorlof").Reminders[0].Text}");

        //turning Vorlof down keeps the player where they are
        var meetVorlof = Step(quest, "meetVorlof");
        Talk(player, vorlof, quest);
        player.Next();
        player.Pick(meetVorlof.Choices.Single(choice => choice.Outcome == QuestChoiceOutcome.Stop).Text);
        Quests.GetStage(player.Aisling, quest).Should().Be("meetVorlof");

        Talk(player, vorlof, quest);
        player.Next();
        player.Pick(Continue(meetVorlof));
        player.Next();
        player.Events.Should().Contain(meetVorlof.Message!);

        Talk(player, dar, quest);
        player.Next();
        Quests.GetStage(player.Aisling, quest).Should().Be("bringMold");

        player.Give("mold");
        Talk(player, dar, quest);

        //Dar sends the player on to Vorlof if they come back to him first
        Talk(player, dar, quest);
        player.LastDialog.Should().Be($"Dar: {Step(quest, "finishTraining").Reminders.Single().Text}");
        Quests.GetStage(player.Aisling, quest).Should().Be("finishTraining");

        var gold = player.Aisling.Gold;
        Talk(player, vorlof, quest);
        Finish(player, Step(quest, "finishTraining").Pages.Count);

        Quests.HasCompleted(player.Aisling, "trainingQuest").Should().BeTrue();
        (player.Aisling.Gold - gold).Should().Be(7500);
        player.Aisling.Legend.ContainsKey("TrainingQuest").Should().BeTrue("the quest log and the path temple use this legend mark");

        player.Click(aoife);
        player.LastDialog.Should().Contain("<I am ready to choose my path>");

        player.Click(vorlof);
        player.LastDialog.Should().Contain("<What should I do now?>");

        //he repeats what he said about the elements whenever he is asked
        player.Pick("Tell me about the elements again");
        player.LastDialog.Should().Contain("Listen well");

        foreach (var page in Step(quest, "finishTraining").Pages.Skip(3).Take(3))
        {
            player.Next();
            player.LastDialog.Should().Be($"Vorlof: {page}");
        }

        //a Peasant is sent to Aoife first, everyone else hears the rest right away
        player.Click(vorlof);
        player.Pick("What should I do now?");
        player.LastDialog.Should().Contain("Aoife");

        foreach (var name in new[] { "Cian", "Oona", "Devlin", "Shinewood" })
        {
            player.Next();
            player.LastDialog.Should().Contain(name);
        }

        player.Aisling.UserStatSheet.SetBaseClass(BaseClass.Monk);
        player.Click(vorlof);
        player.Pick("What should I do now?");
        player.LastDialog.Should().Contain("Cian");
    }

    [Test]
    public void WindBelt_ShouldBeSoldInUndine()
        => World.CreateNpc(World.CreateMap(), "alexios").ItemsForSale.Should().Contain(item => item.Template.TemplateKey == "windBelt");

    [Test]
    [Arguments(TrainingQuestStatus.SpokenToDar, "bringMold")]
    [Arguments(TrainingQuestStatus.SpokenToTorrance, "finishTraining")]
    [Arguments(TrainingQuestStatus.CompletedTorrencesRequest, "finishTraining")]
    [Arguments(TrainingQuestStatus.Completed, Quest.COMPLETED)]
    public void TrainingQuest_ShouldCarryOverProgressFromTheScriptedVersion(TrainingQuestStatus status, string stage)
    {
        var map = World.CreateMap();
        var player = NewPlayer(map, 1, BaseClass.Peasant);
        player.Aisling.Trackers.Enums.Set(status);

        Quests.GetStage(player.Aisling, "trainingQuest").Should().Be(stage);
    }

    [Test]
    public void DarkThings_ShouldAskForOneIngredient_AndBeRepeatableLater()
    {
        var quest = GetQuest("darkThings");
        var step = Step(quest, "bringIngredient");
        var map = World.CreateMap();
        var player = NewPlayer(map, 5, BaseClass.Peasant);
        var dar = World.CreateNpc(map, "dar");

        Talk(player, dar, quest);
        player.Pick(Continue(quest.Data.Start));

        //Dar names the ingredient he picked, and wants that one only
        var asked = step.Items.Select(item => (item.Item, Name: World.Get<Chaos.Services.Factories.Abstractions.IItemFactory>().Create(item.Item).DisplayName))
                        .Single(item => player.LastDialog.Contains(item.Name));

        player.LastDialog.Should().NotContain("{Item}");

        foreach (var other in step.Items.Where(item => item.Item != asked.Item))
            player.Give(other.Item);

        Talk(player, dar, quest);
        player.LastDialog.Should().Be($"Dar: {step.Reminders[0].Text.Replace("{Item}", asked.Name)}");

        var exp = player.Aisling.UserStatSheet.TotalExp;
        player.Give(asked.Item);
        Talk(player, dar, quest);

        player.LastDialog.Should().Contain(asked.Name);
        player.Count(asked.Item).Should().Be(0);
        (player.Aisling.UserStatSheet.TotalExp - exp).Should().Be(500);

        //he needs time to study it before he asks again
        Talk(player, dar, quest);
        player.LastDialog.Should().Be($"Dar: {quest.Data.RepeatWaitText}");

        player.Aisling.Trackers.Tags[$"quest.{quest.Key}.repeatAt"] = DateTime.UtcNow.AddSeconds(-1).ToString("O", CultureInfo.InvariantCulture);

        Talk(player, dar, quest);
        player.LastDialog.Should().Contain($"<{Continue(quest.Data.Start)}>");
    }

    [Test]
    [Arguments("spidersEye", 1, 500, "crypt1Spider")]
    [Arguments("spidersEye", 11, 5000, "crypt1Spider")]
    [Arguments("spidersEye", 21, 21000, "crypt1Spider")]
    [Arguments("centipedeGland", 1, 500, "crypt2Centipede")]
    [Arguments("centipedeGland", 11, 5000, "crypt2Centipede")]
    [Arguments("centipedeGland", 21, 21000, "crypt2Centipede")]
    [Arguments("batWing", 1, 500, "crypt3Bat")]
    [Arguments("batWing", 11, 5000, "crypt3Bat")]
    [Arguments("batWing", 21, 21000, "crypt3Bat")]
    [Arguments("spidersSilk", 1, 500, "crypt4Spider")]
    [Arguments("spidersSilk", 11, 5000, "crypt4Spider")]
    [Arguments("spidersSilk", 21, 21000, "crypt4Spider")]
    [Arguments("scorpionSting", 1, 500, "crypt5Scorpion")]
    [Arguments("scorpionSting", 11, 5000, "crypt5Scorpion")]
    [Arguments("scorpionSting", 21, 21000, "crypt5Scorpion")]
    [Arguments("spidersEye", 6, 500, "crypt1Spider")]
    [Arguments("spidersEye", 7, 1400, "crypt1Spider")]
    [Arguments("spidersEye", 16, 13000, "crypt1Spider")]
    [Arguments("spidersEye", 60, 21000, "crypt1Spider")]
    public void DarkThings_ShouldPayByLevel_AndTheSameForEveryIngredient(string item, int level, int experience, string droppedBy)
    {
        var quest = GetQuest("darkThings");
        var player = NewPlayer(World.CreateMap(), level, BaseClass.Peasant);
        player.Aisling.Trackers.Enums.Set(DarkThingsQuestStatus.FetchBatWing);
        Quests.IsAtStep(player.Aisling, "darkThings", "bringIngredient").Should().BeTrue();
        player.Aisling.Trackers.Tags["quest.darkThings.pick"] = item;

        var exp = player.Aisling.UserStatSheet.TotalExp;
        player.Give(item);
        Quests.CompleteStep(player.Aisling, quest, "bringIngredient").Should().BeTrue();
        player.Count(item).Should().Be(0);
        (player.Aisling.UserStatSheet.TotalExp - exp).Should().Be((uint)experience);

        var cache = World.Get<Chaos.Storage.Abstractions.ISimpleCache>();

        cache.Get<Chaos.Models.Templates.MonsterTemplate>(droppedBy)
             .LootTables.SelectMany(table => table.LootDrops)
             .Should()
             .Contain(drop => drop.ItemTemplateKey == item);
    }

    [Test]
    public void DarkThings_ShouldCarryOverProgressFromTheScriptedVersion()
    {
        var map = World.CreateMap();
        var player = NewPlayer(map, 5, BaseClass.Peasant);
        player.Aisling.Trackers.Enums.Set(DarkThingsQuestStatus.FetchBatWing);

        Quests.IsAtStep(player.Aisling, "darkThings", "bringIngredient").Should().BeTrue();
    }

    [Test]
    public void Dar_ShouldBuyEverythingCianTakes_For100()
    {
        var dar = World.CreateNpc(World.CreateMap(), "dar");

        foreach (var key in new[] { "rottenApple", "rottenGrapes", "rottenTomato", "rottenCherry", "mouldyBaguette" })
        {
            var item = World.Get<Chaos.Services.Factories.Abstractions.IItemFactory>().Create(key);
            dar.IsBuying(item).Should().BeTrue(key);
            item.Template.SellValue.Should().Be(100, key);
        }
    }

    [Test]
    public void Cian_ShouldTakeTwentyRottenItems_AndNoMore()
    {
        const string ENOUGH = "I have all the items I need for my research now";
        var map = World.CreateMap();
        var player = NewPlayer(map, 5, BaseClass.Peasant);
        var cian = World.CreateNpc(map, "cian");

        HandIn();
        player.LastDialog.Should().Contain("you don't have any rotten items");

        player.Give("rottenApple", 7);
        player.Give("mouldyBaguette", 5);
        HandIn();
        player.Aisling.Gold.Should().Be(6000);
        player.LastDialog.Should().Contain("6000 gold").And.Contain("bring me more").And.NotContain(ENOUGH);

        //8 are left to give, and the other 4 stay in the bag
        player.Give("rottenApple", 6);
        player.Give("mouldyBaguette", 6);
        HandIn();
        player.Aisling.Gold.Should().Be(10_000);
        player.LastDialog.Should().Contain("4000 gold").And.Contain(ENOUGH).And.NotContain("bring me more");
        (player.Count("rottenApple") + player.Count("mouldyBaguette")).Should().Be(4);

        HandIn();
        player.LastDialog.Should().Contain(ENOUGH).And.NotContain("gold");
        player.Aisling.Gold.Should().Be(10_000);
        (player.Count("rottenApple") + player.Count("mouldyBaguette")).Should().Be(4);

        return;

        void HandIn()
        {
            player.Click(cian);
            player.Pick("A little bit of that");
            player.Pick("I've got some for you");
        }
    }

    [Test]
    [Arguments("generalsOfDarkness", true)]
    [Arguments("fromTheHeart", true)]
    [Arguments("theBeggarsTerror", true)]
    [Arguments("spareAStick", false)]
    [Arguments("darkThings", false)]
    [Arguments("pathOfTheDruid", false)]
    [Arguments("tutorialGarden", false)]
    public void OnlyQuestsWithALegendMark_ShouldShowTheSwirl(string quest, bool givesMark)
        => GetQuest(quest).GivesLegendMark.Should().Be(givesMark);
}
