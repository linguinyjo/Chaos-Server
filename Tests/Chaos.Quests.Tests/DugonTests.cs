#region
using System.Globalization;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Schemas.Templates;
using Chaos.Scripting.QuestScripts.Dugons;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Plays the dugon quests of the game. The text is read from the quests, so that they can be reworded without breaking
///     these tests. New dugons only have to be added to the list of arguments
/// </summary>
[NotInParallel]
public sealed class DugonTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private sealed record Trial(Quest Quest, TestPlayer Player, Merchant Kyros)
    {
        public string Stage => World.Get<QuestService>().GetStage(Player.Aisling, Quest);
        public QuestStepSchema Kill => Quest.Data.Steps.Single(step => step.Type == QuestStepType.Kill);
        public QuestStepSchema Meditate => Quest.Data.Steps.Single(step => step.Type == QuestStepType.Visit);
        public QuestStepSchema Say => Quest.Data.Steps.Single(step => step.Type == QuestStepType.Say);
        public string Phrase => Say.Phrases[0];

        public bool IsOffered
        {
            get
            {
                Player.Click(Kyros);

                return Player.LastDialog.Contains($"<{Quest.Data.Title}>");
            }
        }

        public void TalkToKyros()
        {
            Player.Click(Kyros);
            Player.Pick(Quest.Data.Title);
        }

        public void Start()
        {
            TalkToKyros();
            Player.Pick(Quest.Data.Start.Choices.Single(choice => choice.Outcome == QuestChoiceOutcome.Continue).Text);
            Player.Next(2);
            Stage.Should().Be(Kill.Key);
        }

        public void StepOnTile() => Player.WalkOn(Meditate.Map!, Meditate.Tiles[0].X, Meditate.Tiles[0].Y);

        public void Answer(QuestChoiceOutcome outcome)
        {
            StepOnTile();
            Player.Next();
            Player.Pick(Meditate.Choices.First(choice => choice.Outcome == outcome).Text);
        }

        public void PassTime(string name)
        {
            var key = $"quest.{Quest.Key}.{name}";
            Player.Aisling.Trackers.Tags.Should().ContainKey(key);

            Player.Aisling.Trackers.Tags[key] = DateTime.UtcNow
                                                        .AddSeconds(-1)
                                                        .ToString("O", CultureInfo.InvariantCulture);
        }
    }

    private static Trial CreateTrial(
        string questKey,
        int levelOffset = 0,
        BaseClass baseClass = BaseClass.Monk,
        bool hasPrevious = true)
    {
        World.Get<QuestRegistry>()
             .TryGetQuest(questKey, out var quest)
             .Should()
             .BeTrue();

        var map = World.CreateMap();
        var player = World.CreatePlayer(map, quest!.Data.Requires.MinLevel!.Value + levelOffset, baseClass);

        if (hasPrevious)
            foreach (var previous in quest.Data.Requires.CompletedQuests)
                player.Aisling.Trackers.Tags[$"quest.{previous}"] = Quest.COMPLETED;

        return new Trial(quest, player, World.CreateNpc(map, "kyros"));
    }

    [Test]
    [Arguments("whiteDugon")]
    [Arguments("greenDugon")]
    [Arguments("blueDugon")]
    [Arguments("yellowDugon")]
    public void Dugon_ShouldBeEarned(string questKey)
    {
        var trial = CreateTrial(questKey);
        var player = trial.Player;

        trial.Start();
        trial.TalkToKyros();
        player.LastDialog.Should().Be($"Kyros: {trial.Kill.Reminders[0].Text}");

        player.Kill(trial.Kill.Monsters[0].AnyOf[^1]);
        player.Events.Should().ContainInOrder(trial.Kill.Message!, "[sound 47]");

        trial.TalkToKyros();
        player.Next(3);
        trial.Stage.Should().Be(trial.Meditate.Key);

        trial.Answer(QuestChoiceOutcome.Continue);
        trial.Stage.Should().Be(trial.Say.Key);

        //the waters tell the player exactly what they have to say
        player.LastDialog.Should().Contain($"\"{trial.Phrase}\"");

        trial.Kyros.Script.OnPublicMessage(player.Aisling, "I don't know");
        trial.Stage.Should().Be(trial.Say.Key);

        trial.Kyros.Script.OnPublicMessage(player.Aisling, trial.Phrase.ToUpperInvariant());
        player.Next();
        trial.Stage.Should().Be(Quest.COMPLETED);

        var item = trial.Quest.Data.Title;

        (player.Aisling.Inventory.CountOf(item) + player.Aisling.Bank.CountOf(item)).Should()
                                                                                  .Be(1);

        player.Aisling.Legend.Should().ContainSingle(mark => (mark.Key == "dugon") && (mark.Text == $"Earned the {item}"));
        trial.IsOffered.Should().BeFalse();

        //the grove of this dugon is now open
        player.WalkOn("cedarGrove", 0, 9);
        player.LastDialog.Should().EndWith($"<{item}>");
        player.Pick(item);
        player.LastDialog.Should().Be("[closed]");
    }

    [Test]
    [Arguments("whiteDugon")]
    [Arguments("greenDugon")]
    [Arguments("blueDugon")]
    [Arguments("yellowDugon")]
    public void WrongAnswer_ShouldNotMoveThePlayerOn(string questKey)
    {
        var trial = CreateTrial(questKey);
        var player = trial.Player;
        player.Aisling.Trackers.Tags[$"quest.{questKey}"] = trial.Meditate.Key;

        foreach (var wrong in trial.Meditate.Choices.Where(choice => choice.Outcome != QuestChoiceOutcome.Continue))
        {
            trial.StepOnTile();
            player.Next();
            player.Pick(wrong.Text);
            trial.Stage.Should().Be(trial.Meditate.Key);

            player.Dialogs.Clear();
            trial.StepOnTile();
            player.Dialogs.Should().BeEmpty();

            trial.Kyros.Script.OnPublicMessage(player.Aisling, trial.Phrase);
            player.Dialogs.Should().BeEmpty();

            trial.TalkToKyros();
            player.LastDialog.Should().Be($"Kyros: {trial.Quest.Data.Failure!.StepWaitText}");
            trial.PassTime("retryAt");
        }

        trial.Answer(QuestChoiceOutcome.Continue);
        trial.Stage.Should().Be(trial.Say.Key);
    }

    [Test]
    [Arguments("whiteDugon")]
    [Arguments("greenDugon")]
    [Arguments("blueDugon")]
    [Arguments("yellowDugon")]
    public void RunningOutOfTime_ShouldFail(string questKey)
    {
        var trial = CreateTrial(questKey);
        var player = trial.Player;
        var failure = trial.Quest.Data.Failure!;

        trial.Start();
        trial.PassTime("deadline");
        player.Kill(trial.Kill.Monsters[0].AnyOf[0]);

        trial.TalkToKyros();
        player.LastDialog.Should().Be($"Kyros: {failure.Text}");
        trial.TalkToKyros();
        player.LastDialog.Should().Be($"Kyros: {failure.WaitText}");

        trial.PassTime("retryAt");
        trial.Start();
    }

    [Test]
    [Arguments("whiteDugon")]
    [Arguments("greenDugon")]
    [Arguments("blueDugon")]
    [Arguments("yellowDugon")]
    public void Dugon_ShouldOnlyBeOfferedToMonksWhoAreReady(string questKey)
    {
        CreateTrial(questKey).IsOffered.Should().BeTrue();
        CreateTrial(questKey, 30).IsOffered.Should().BeTrue();
        CreateTrial(questKey, -1).IsOffered.Should().BeFalse();
        CreateTrial(questKey, baseClass: BaseClass.Warrior).IsOffered.Should().BeFalse();

        if (questKey != "whiteDugon")
            CreateTrial(questKey, hasPrevious: false).IsOffered.Should().BeFalse();
    }

    [Test]
    public void Kill_ShouldNotCountForTheRestOfTheGroup()
    {
        var trial = CreateTrial("whiteDugon");
        var friend = World.CreatePlayer(trial.Player.Aisling.MapInstance, 50);
        World.CreateGroup(trial.Player, friend);

        trial.Start();
        friend.Kill("crypt3Bat");
        trial.Stage.Should().Be("killBat");

        trial.Player.Kill("crypt3Bat");
        trial.Stage.Should().Be("returnToKyros");
    }

    [Test]
    [Arguments(WhiteDugonQuestStatus.None, Quest.NOT_STARTED)]
    [Arguments(WhiteDugonQuestStatus.Started, "killBat")]
    [Arguments(WhiteDugonQuestStatus.KilledBat, "returnToKyros")]
    [Arguments(WhiteDugonQuestStatus.ReturnedToSabonim, "meditate")]
    [Arguments(WhiteDugonQuestStatus.MeditationCompleted, "sayWhatYouLearned")]
    [Arguments(WhiteDugonQuestStatus.Completed, Quest.COMPLETED)]
    public void ExistingProgress_ShouldBeCarriedOver(WhiteDugonQuestStatus status, string stage)
    {
        var trial = CreateTrial("whiteDugon");
        trial.Player.Aisling.Trackers.Enums.Set(status);
        trial.Stage.Should().Be(stage);
    }

    [Test]
    public void ExistingRank_ShouldBeCarriedOver()
    {
        //as saved by the scripted version for a monk who earned the first dugon and started the second
        var trial = CreateTrial("greenDugon", hasPrevious: false);
        var enums = trial.Player.Aisling.Trackers.Enums;
        enums.Set(Dugon.White);
        enums.Set(WhiteDugonQuestStatus.Completed);
        enums.Set(GreenDugonQuestStatus.Started);

        trial.Stage.Should().Be("killCrab");
        trial.IsOffered.Should().BeTrue();

        trial.Player.WalkOn("cedarGrove", 0, 9);
        trial.Player.LastDialog.Should().EndWith("<None> <White Dugon>");
    }
}
