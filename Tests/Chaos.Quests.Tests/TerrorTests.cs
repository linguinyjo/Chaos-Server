#region
using System.Globalization;
using Chaos.DarkAges.Definitions;
using Chaos.Schemas.Templates;
using Chaos.Scripting.QuestScripts.Terror;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Teague's terrors, one for each level range: pay him, walk into the terror's lair, slay it, and tell him. They can be
///     repeated every 12 hours
/// </summary>
[NotInParallel]
public sealed class TerrorTests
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
             .BeTrue();

        return quest!;
    }

    private sealed record Trial(Quest Quest, TestPlayer Player, Models.World.Merchant Teague)
    {
        public QuestStepSchema Kill => Quest.Data.Steps[0];

        public void Pay()
        {
            Player.Click(Teague);
            Player.Pick(Quest.Data.Start.OptionText!);
            Player.Next(Quest.Data.Start.Pages.Count - 1);
        }

        public void Slay() => Player.Kill(Kill.Monsters[0].AnyOf[0]);

        public void TellTeague()
        {
            Player.Click(Teague);
            Player.Pick(Quest.Data.Title);
            Player.Next(Quest.Data.Steps[1].Pages.Count - 1);
        }
    }

    private static Trial CreateTrial(string questKey, int gold = 20_000)
    {
        var quest = GetQuest(questKey);
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, quest.Data.Requires.MinLevel!.Value, BaseClass.Warrior);
        player.Aisling.Gold = gold;

        return new Trial(quest, player, World.CreateNpc(map, "teague"));
    }

    [Test]
    [Arguments("terrorGarden", 2000, 25_000)]
    [Arguments("terrorAlley", 5000, 50_000)]
    [Arguments("terrorCrypt", 10_000, 100_000)]
    public void Terror_ShouldBeSlainForTeague(string questKey, int cost, int exp)
    {
        var trial = CreateTrial(questKey);
        var player = trial.Player;

        trial.Pay();
        player.Aisling.Gold.Should().Be(20_000 - cost);
        Quests.GetStage(player.Aisling, trial.Quest).Should().Be("killTerror");
        player.Events.Should().Contain(trial.Quest.Data.Start.Message!);

        trial.Slay();

        //the player is brought back out of the lair
        var back = trial.Kill.Rewards!.Teleport!;
        player.WaitForMap(back.Map);
        player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(back.Map);
        player.Aisling.X.Should().Be(back.X);
        player.Aisling.Y.Should().Be(back.Y);

        var before = player.Aisling.UserStatSheet.TotalExp;
        trial.TellTeague();

        Quests.HasCompleted(player.Aisling, questKey).Should().BeTrue();
        (player.Aisling.UserStatSheet.TotalExp - before).Should().Be((uint)exp);
        player.Aisling.Legend.ContainsKey("terrorOfTheBeggar").Should().BeTrue();
    }

    [Test]
    public void Terror_ShouldBeRepeatableAfter12Hours_AndCountUpTheLegendMark()
    {
        var trial = CreateTrial("terrorGarden");
        var player = trial.Player;

        trial.Pay();
        trial.Slay();
        trial.TellTeague();
        player.WaitForMap(trial.Kill.Rewards!.Teleport!.Map);

        player.Click(trial.Teague);
        player.LastDialog.Should().NotContain($"<{trial.Quest.Data.Start.OptionText}>");

        player.Aisling.Trackers.Tags[$"quest.{trial.Quest.Key}.repeatAt"] = DateTime.UtcNow.AddSeconds(-1).ToString("O", CultureInfo.InvariantCulture);

        trial.Pay();
        trial.Slay();
        trial.TellTeague();

        player.Aisling.Legend.TryGetValue("terrorOfTheBeggar", out var mark).Should().BeTrue();
        mark!.Count.Should().Be(2);
    }

    [Test]
    public void Terror_ShouldNotStart_WithoutTheGold()
    {
        var trial = CreateTrial("terrorGarden", 1999);

        trial.Pay();

        Quests.GetStage(trial.Player.Aisling, trial.Quest).Should().Be(Quest.NOT_STARTED);
        trial.Player.Aisling.Gold.Should().Be(1999);
        trial.Player.Events.Should().Contain("You need 2000 gold");
    }

    [Test]
    [Arguments(10, null)]
    [Arguments(11, "Give 2000 coins")]
    [Arguments(20, "Give 2000 coins")]
    [Arguments(21, "Give 5000 coins")]
    [Arguments(31, "Give 10000 coins")]
    [Arguments(40, "Give 10000 coins")]
    [Arguments(41, null)]
    public void Teague_ShouldAskForWhatTheLevelCanTake(int level, string? option)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level, BaseClass.Warrior);
        player.Click(World.CreateNpc(map, "teague"));

        var offers = new[] { "Give 2000 coins", "Give 5000 coins", "Give 10000 coins" }.Where(text => player.LastDialog.Contains($"<{text}>"));

        offers.Should().Equal(option is null ? [] : [option]);
    }

    [Test]
    [Arguments("terrorGarden", "enchantedGarden", 63, 91, "seelieGround")]
    [Arguments("terrorAlley", "abelPort", 3, 45, "abelAlley")]
    [Arguments("terrorCrypt", "crypt5", 0, 45, "shroudedCrypt")]
    public void Lair_ShouldOnlyOpenWhileHuntingTheTerror(string questKey, string map, int x, int y, string lair)
    {
        var trial = CreateTrial(questKey);

        trial.Player.WalkOn(map, x, y);
        trial.Player.Aisling.MapInstance.LoadedFromInstanceId.Should().NotBe(lair);

        trial.Pay();
        trial.Player.WalkOn(map, x, y);
        trial.Player.WaitForMap(lair);
        trial.Player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(lair);
    }

    [Test]
    [Arguments(TerrorQuestStatus.AlleyStarted, "terrorAlley", "killTerror")]
    [Arguments(TerrorQuestStatus.CryptSlain, "terrorCrypt", "tellTeague")]
    public void Progress_ShouldBeCarriedOverFromTheScriptedVersion(TerrorQuestStatus status, string questKey, string stage)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 25, BaseClass.Warrior);
        player.Aisling.Trackers.Enums.Set(status);

        Quests.GetStage(player.Aisling, questKey).Should().Be(stage);
    }
}
