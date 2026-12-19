#region
using System.Globalization;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Schemas.Templates;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Tests everything a quest file can do, using made up quests
/// </summary>
[NotInParallel]
public sealed class QuestEngineTests
{
    //shaped like the dugon quests: monks only, a timed kill, a question on a tile, and something to say out loud
    private const string TRIAL = """
                                 {
                                   "templateKey": "trial",
                                   "title": "The Trial",
                                   "requires": { "minLevel": 11, "classes": ["Monk"] },
                                   "script": "Test",
                                   "start": { "npc": "thibault", "pages": ["Kill two goblins."] },
                                   "steps": [
                                     {
                                       "key": "goblins", "type": "Kill", "timeLimitMinutes": 30,
                                       "monsters": [{ "name": "Goblins", "count": 2, "anyOf": ["ew6GoblinSoldier", "ew7GoblinSoldier"] }],
                                       "message": "You feel watched",
                                       "reminders": [{ "npc": "thibault", "text": "You still have time." }]
                                     },
                                     {
                                       "key": "meditate", "type": "Visit", "map": "pravatHearth", "tiles": ["(14, 10)"],
                                       "reminders": [{ "npc": "thibault", "text": "Go and meditate." }],
                                       "pages": ["Peace washes over you.", "What is strength?"],
                                       "choices": [
                                         { "text": "Force", "outcome": "Fail", "pages": ["Nothing happens."] },
                                         { "text": "Yielding", "outcome": "Continue", "pages": ["The water shimmers."] },
                                         { "text": "Giving up", "outcome": "Restart" }
                                       ]
                                     },
                                     {
                                       "key": "answer", "type": "Say", "npc": "thibault", "phrases": ["flow.*water"],
                                       "reminders": [{ "npc": "thibault", "text": "What have you learned?" }],
                                       "pages": ["Well done."]
                                     }
                                   ],
                                   "failure": { "cooldownMinutes": 1440, "text": "You failed.", "waitText": "Reflect on your failure." },
                                   "rewards": { "experience": 500, "gold": 100 }
                                 }
                                 """;

    private const string WAITING = """
                                   {
                                     "templateKey": "waiting",
                                     "title": "Waiting",
                                     "requires": { "completedQuests": ["trial"] },
                                     "repeatAfterMinutes": 60,
                                     "start": { "npc": "edric", "pages": ["Come back later."] },
                                     "steps": [
                                       {
                                         "key": "wait", "type": "Wait", "npc": "edric", "waitMinutes": 10,
                                         "reminders": [{ "npc": "edric", "text": "Not yet." }],
                                         "pages": ["Here you go."],
                                         "rewards": { "items": { "goblinArmor": 1 }, "skills": ["assail"] }
                                       }
                                     ]
                                   }
                                   """;

    private const string SECOND_AT_EDRIC = """
                                           {
                                             "templateKey": "errand",
                                             "title": "Errand",
                                             "requires": { "minLevel": 90 },
                                             "start": { "npc": "edric", "pages": ["Talk to me again."] },
                                             "steps": [{ "key": "talk", "type": "Talk", "npc": "edric", "pages": ["Thanks."] }]
                                           }
                                           """;

    private static string QuestDirectory = null!;
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        QuestDirectory = Directory.CreateTempSubdirectory("quests")
                                  .FullName;

        File.WriteAllText(Path.Combine(QuestDirectory, "trial.json"), TRIAL);
        File.WriteAllText(Path.Combine(QuestDirectory, "waiting.json"), WAITING);
        File.WriteAllText(Path.Combine(QuestDirectory, "errand.json"), SECOND_AT_EDRIC);
        World = new QuestWorld(QuestDirectory);
    }

    [After(Class)]
    public static void DisposeWorld()
    {
        World.Dispose();
        Directory.Delete(QuestDirectory, true);
    }

    private static (TestPlayer Player, Merchant Thibault, Merchant Edric) CreateMonk(int level = 20)
    {
        var map = World.CreateMap();

        return (World.CreatePlayer(map, level, BaseClass.Monk), World.CreateNpc(map, "thibault"), World.CreateNpc(map, "edric"));
    }

    private static string GetStage(TestPlayer player, string questKey)
    {
        World.Get<QuestRegistry>()
             .TryGetQuest(questKey, out var quest)
             .Should()
             .BeTrue();

        return World.Get<QuestService>()
                    .GetStage(player.Aisling, quest!);
    }

    private static void SetStage(TestPlayer player, string questKey, string stage) => player.Aisling.Trackers.Tags[$"quest.{questKey}"] = stage;

    /// <summary>
    ///     Makes it look like a time that was stored for a quest is in the past
    /// </summary>
    private static void PassTime(TestPlayer player, string questKey, string name)
    {
        var key = $"quest.{questKey}.{name}";

        player.Aisling
              .Trackers
              .Tags
              .Should()
              .ContainKey(key);

        player.Aisling.Trackers.Tags[key] = DateTime.UtcNow
                                                    .AddSeconds(-1)
                                                    .ToString("O", CultureInfo.InvariantCulture);
    }

    private static void StartTrial(TestPlayer player, Merchant thibault)
    {
        player.Click(thibault);
        player.Pick("The Trial");
        player.Next();

        GetStage(player, "trial")
            .Should()
            .Be("goblins");
    }

    [Test]
    public void Quests_ShouldHaveNoProblems()
        => World.Get<QuestRegistry>()
                .Problems
                .Should()
                .BeEmpty();

    [Test]
    public void Trial_ShouldBeCompletable()
    {
        (var player, var thibault, _) = CreateMonk();
        StartTrial(player, thibault);

        player.Kill("ew6GoblinSoldier");
        player.Kill("ew8GoblinSoldier");

        GetStage(player, "trial")
            .Should()
            .Be("goblins");

        player.Kill("ew7GoblinSoldier");

        player.Events
              .Should()
              .ContainInOrder(
                  "Goblins: 1/2",
                  "Goblins: 2/2",
                  "You feel watched",
                  "[sound 29]");

        player.WalkOn("pravatHearth", 14, 10);
        player.Next();

        player.LastDialog
              .Should()
              .EndWith("What is strength? <Force> <Yielding> <Giving up>");
        player.Pick("Yielding");

        GetStage(player, "trial")
            .Should()
            .Be("answer");

        thibault.Script.OnPublicMessage(player.Aisling, "I don't know");

        GetStage(player, "trial")
            .Should()
            .Be("answer");

        thibault.Script.OnPublicMessage(player.Aisling, "I understand how to FLOW like water");

        player.LastDialog
              .Should()
              .Be("Thibault: Well done.");

        GetStage(player, "trial")
            .Should()
            .Be(Quest.COMPLETED);

        player.Aisling
              .Gold
              .Should()
              .Be(100);

        TestQuestHook.Calls
                     .Where(call => call.Player == player.Aisling)
                     .Select(call => call.What)
                     .Should()
                     .Equal("goblins", "meditate", "answer", "completed");
    }

    [Test]
    public void Trial_ShouldOnlyBeOfferedToMonks()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 20);

        player.Click(World.CreateNpc(map, "thibault"));

        player.LastDialog
              .Should()
              .NotContain("The Trial");
    }

    [Test]
    public void RunningOutOfTime_ShouldRestartTheQuestAfterTheCooldown()
    {
        (var player, var thibault, _) = CreateMonk();
        StartTrial(player, thibault);
        player.Kill("ew6GoblinSoldier");
        PassTime(player, "trial", "deadline");

        //kills no longer count
        player.Kill("ew6GoblinSoldier", 5);

        player.Click(thibault);
        player.Pick("The Trial");

        player.LastDialog
              .Should()
              .Be("Thibault: You failed.");

        player.Click(thibault);
        player.Pick("The Trial");

        player.LastDialog
              .Should()
              .Be("Thibault: Reflect on your failure.");

        PassTime(player, "trial", "retryAt");
        StartTrial(player, thibault);

        //it starts counting from zero again
        player.Kill("ew6GoblinSoldier");

        GetStage(player, "trial")
            .Should()
            .Be("goblins");
    }

    [Test]
    public void FailingAQuestion_ShouldStayOnTheStep_UntilTheCooldownIsOver()
    {
        (var player, var thibault, _) = CreateMonk();
        SetStage(player, "trial", "meditate");

        player.WalkOn("pravatHearth", 14, 10);
        player.Next();
        player.Pick("Force");

        player.Dialogs
              .Clear();
        player.WalkOn("pravatHearth", 14, 10);

        player.Dialogs
              .Should()
              .BeEmpty();

        player.Click(thibault);
        player.Pick("The Trial");

        player.LastDialog
              .Should()
              .Be("Thibault: Reflect on your failure.");

        PassTime(player, "trial", "retryAt");
        player.WalkOn("pravatHearth", 14, 10);
        player.Next();
        player.Pick("Yielding");

        GetStage(player, "trial")
            .Should()
            .Be("answer");
    }

    [Test]
    public void ChoiceWithoutReply_ShouldApplyAndClose()
    {
        (var player, _, _) = CreateMonk();
        SetStage(player, "trial", "meditate");

        player.WalkOn("pravatHearth", 14, 10);
        player.Next();
        player.Pick("Giving up");

        player.LastDialog
              .Should()
              .Be("[closed]");

        GetStage(player, "trial")
            .Should()
            .Be(Quest.NOT_STARTED);
    }

    [Test]
    public void Waiting_ShouldRequireTheOtherQuest_AndTakeTime_AndBeRepeatable()
    {
        (var player, _, var edric) = CreateMonk();
        player.Click(edric);

        player.LastDialog
              .Should()
              .StartWith("Edric: The goblins are swarming");

        SetStage(player, "trial", Quest.COMPLETED);
        player.Click(edric);
        player.Click(edric);

        player.LastDialog
              .Should()
              .Be("Edric: Not yet.");

        PassTime(player, "waiting", "waitUntil");
        player.Click(edric);

        player.LastDialog
              .Should()
              .Be("Edric: Here you go.");

        //this player has no strength, so they can't carry anything
        player.Aisling
              .Bank
              .CountOf("Goblin Armor")
              .Should()
              .Be(1);

        player.Aisling
              .SkillBook
              .ContainsByTemplateKey("assail")
              .Should()
              .BeTrue();

        player.Click(edric);

        player.LastDialog
              .Should()
              .StartWith("Edric: The goblins are swarming");

        PassTime(player, "waiting", "repeatAt");
        player.Click(edric);

        player.LastDialog
              .Should()
              .Be("Edric: Come back later.");
    }

    [Test]
    public void SeveralQuestsAtOneNpc_ShouldBecomeAMenu()
    {
        (var player, _, var edric) = CreateMonk(95);
        SetStage(player, "trial", Quest.COMPLETED);

        player.Click(edric);

        player.LastDialog
              .Should()
              .EndWith("<Errand> <Waiting>");
        player.Pick("Errand");

        player.LastDialog
              .Should()
              .Be("Edric: Talk to me again.");
    }

    [Test]
    public void ReopeningAnOldConversation_ShouldNotCompleteAStepTwice()
    {
        (var player, _, var edric) = CreateMonk(95);
        player.Click(edric);

        World.Get<QuestRegistry>()
             .TryGetQuest("errand", out var quest);

        var service = World.Get<QuestService>();
        var talk = service.GetTalks(player.Aisling, "edric")[0];
        service.ShowPage(player.Aisling, edric, talk);
        service.ShowPage(player.Aisling, edric, talk);

        service.GetStage(player.Aisling, quest!)
               .Should()
               .Be(Quest.COMPLETED);

        player.LastDialog
              .Should()
              .Be("[closed]");
    }

    [Test]
    public void GoldThatCantBeHeld_ShouldGoToTheBank()
    {
        (var player, var thibault, _) = CreateMonk();
        player.Aisling.Gold = Chaos.Services.Servers.Options.WorldOptions.Instance.MaxGoldHeld;
        SetStage(player, "trial", "answer");

        thibault.Script.OnPublicMessage(player.Aisling, "flow like water");

        player.Aisling
              .Bank
              .Gold
              .Should()
              .Be(100);
    }

    [Test]
    public void Progress_ShouldSurviveARemovedStep()
    {
        (var player, var thibault, _) = CreateMonk();
        SetStage(player, "trial", "aStepThatNoLongerExists");

        StartTrial(player, thibault);
    }
}

public sealed class TestQuestHook : QuestHook
{
    public static List<(Aisling Player, string What)> Calls { get; } = [];

    /// <inheritdoc />
    public override void OnCompleted(Aisling player) => Calls.Add((player, "completed"));

    /// <inheritdoc />
    public override void OnStepCompleted(Aisling player, QuestStepSchema step) => Calls.Add((player, step.Key));
}
