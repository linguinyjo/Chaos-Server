#region
using Chaos.DarkAges.Definitions;
using Chaos.Scripting.QuestScripts.Terror;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Teague's three terrors are one quest: pay him, walk into the terror's lair, slay it, tell him, and only then does he
///     speak of the next. All of it can be done from level 11. It can only be done once
/// </summary>
[NotInParallel]
public sealed class TerrorTests
{
    private const string KEY = "theBeggarsTerror";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static QuestService Quests => World.Get<QuestService>();

    private static Quest TheQuest
    {
        get
        {
            World.Get<QuestRegistry>()
                 .TryGetQuest(KEY, out var quest)
                 .Should()
                 .BeTrue();

            return quest!;
        }
    }

    private sealed record Trial(TestPlayer Player, Models.World.Merchant Teague)
    {
        public string Stage => Quests.GetStage(Player.Aisling, KEY);
        public bool IsOffered(string option) => Player.LastDialog.Contains($"<{option}>");

        //the first terror is offered in Teague's menu, the others when he is asked about his terror
        public void Pay(string terror)
        {
            Player.Click(Teague);

            if (terror == "Garden")
            {
                Player.Pick("Give 2000 coins");
                Player.Next(TheQuest.Data.Start.Pages.Count - 1);

                return;
            }

            Player.Pick(TheQuest.Data.Title);
            Player.Next(TheQuest.GetStep($"pay{terror}")!.Pages.Count - 1);
            Player.Pick(terror == "Alley" ? "Give 5000 coins" : "Give 10000 coins");
        }

        public void Slay(string terror) => Player.Kill(TheQuest.GetStep($"kill{terror}")!.Monsters[0].AnyOf[0]);

        public void Tell(string terror)
        {
            Player.Click(Teague);
            Player.Pick(TheQuest.Data.Title);
            Player.Next(TheQuest.GetStep($"tell{terror}")!.Pages.Count - 1);
        }

        public void Finish(string terror)
        {
            Pay(terror);
            Slay(terror);
            Player.WaitForMap(TheQuest.GetStep($"kill{terror}")!.Rewards!.Teleport!.Map);
            Tell(terror);
        }
    }

    private static Trial CreateTrial(int level, int gold = 100_000)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level, BaseClass.Warrior);
        player.Aisling.Gold = gold;

        return new Trial(player, World.CreateNpc(map, "teague"));
    }

    [Test]
    [Arguments(11)]
    [Arguments(40)]
    public void Terrors_ShouldBeSlainOneAfterTheOther(int level)
    {
        var trial = CreateTrial(level, 17_000);
        var player = trial.Player;
        var gold = 17_000;

        foreach ((var terror, var cost, var exp) in new[] { ("Garden", 2000, 15_000), ("Alley", 5000, 45_000), ("Crypt", 10_000, 80_000) })
        {
            trial.Pay(terror);
            player.Aisling.Gold.Should().Be(gold -= cost);
            trial.Stage.Should().Be($"kill{terror}");

            //the other terrors don't count
            foreach (var other in new[] { "gardenTerror", "nightTerror", "cryptTerror" }.Except(TheQuest.GetStep(trial.Stage)!.Monsters[0].AnyOf))
                player.Kill(other);

            trial.Stage.Should().Be($"kill{terror}");
            trial.Slay(terror);

            //the player is brought back out of the lair
            var back = TheQuest.GetStep($"kill{terror}")!.Rewards!.Teleport!;
            player.WaitForMap(back.Map);
            player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(back.Map);
            player.Aisling.X.Should().Be(back.X);
            player.Aisling.Y.Should().Be(back.Y);

            Quests.HasCompleted(player.Aisling, KEY).Should().BeFalse();
            player.Aisling.Legend.ContainsKey("terrorOfTheBeggar").Should().BeFalse();

            var before = player.Aisling.UserStatSheet.TotalExp;
            trial.Tell(terror);
            (player.Aisling.UserStatSheet.TotalExp - before).Should().Be((uint)exp);
        }

        Quests.HasCompleted(player.Aisling, KEY).Should().BeTrue();
        player.Aisling.Legend.ContainsKey("terrorOfTheBeggar").Should().BeTrue();
    }

    [Test]
    public void Teague_ShouldGoStraightOnToTheNextTerror()
    {
        var trial = CreateTrial(11);
        trial.Finish("Garden");
        trial.Stage.Should().Be("payAlley");

        trial.Player.Next(TheQuest.GetStep("payAlley")!.Pages.Count);
        trial.IsOffered("Give 5000 coins").Should().BeTrue();
        trial.Player.Pick("Not now");
        trial.Stage.Should().Be("payAlley");
        trial.Player.Aisling.Gold.Should().Be(98_000);
    }

    [Test]
    public void Quest_ShouldOnlyBeDoneOnce()
    {
        var trial = CreateTrial(40);

        foreach (var terror in new[] { "Garden", "Alley", "Crypt" })
            trial.Finish(terror);

        TheQuest.Data.RepeatAfterMinutes.Should().BeNull();
        trial.Player.Click(trial.Teague);
        trial.IsOffered("Give 2000 coins").Should().BeFalse();
        trial.IsOffered(TheQuest.Data.Title).Should().BeFalse();
        Quests.Start(trial.Player.Aisling, TheQuest).Should().BeFalse();
    }

    [Test]
    public void Terror_ShouldNotStart_WithoutTheGold()
    {
        var trial = CreateTrial(11, 1999);
        trial.Pay("Garden");
        trial.Stage.Should().Be(Quest.NOT_STARTED);
        trial.Player.Aisling.Gold.Should().Be(1999);
        trial.Player.Events.Should().Contain("You need 2000 gold");

        trial.Player.Aisling.Trackers.Tags[$"quest.{KEY}"] = "payAlley";
        trial.Pay("Alley");
        trial.Stage.Should().Be("payAlley");
        trial.Player.Aisling.Gold.Should().Be(1999);
        trial.Player.Events.Should().Contain("You need 5000 gold");
    }

    [Test]
    [Arguments(10, false)]
    [Arguments(11, true)]
    [Arguments(21, true)]
    [Arguments(31, true)]
    [Arguments(40, true)]
    [Arguments(41, false)]
    public void Everyone_ShouldStartWithTheFirstTerror(int level, bool offered)
    {
        var trial = CreateTrial(level);
        trial.Player.Click(trial.Teague);

        trial.IsOffered("Give 2000 coins").Should().Be(offered);
        trial.IsOffered("Give 5000 coins").Should().BeFalse();
        trial.IsOffered("Give 10000 coins").Should().BeFalse();
    }

    [Test]
    [Arguments("Garden", "enchantedGarden", 63, 91, "seelieGround")]
    [Arguments("Alley", "abelPort", 3, 45, "abelAlley")]
    [Arguments("Crypt", "crypt5", 0, 45, "shroudedCrypt")]
    public void Lair_ShouldOnlyOpenWhileHuntingItsTerror(string terror, string map, int x, int y, string lair)
    {
        var trial = CreateTrial(40);

        trial.Player.Aisling.Trackers.Tags[$"quest.{KEY}"] = terror == "Garden" ? "killAlley" : "killGarden";
        trial.Player.WalkOn(map, x, y);
        trial.Player.Aisling.MapInstance.LoadedFromInstanceId.Should().NotBe(lair);

        trial.Player.Aisling.Trackers.Tags[$"quest.{KEY}"] = $"kill{terror}";
        trial.Player.WalkOn(map, x, y);
        trial.Player.WaitForMap(lair);
        trial.Player.Aisling.MapInstance.LoadedFromInstanceId.Should().Be(lair);
    }

    [Test]
    [Arguments(TerrorQuestStatus.AlleyStarted, "killAlley")]
    [Arguments(TerrorQuestStatus.CryptSlain, "tellCrypt")]
    public void Progress_ShouldBeCarriedOverFromTheScriptedVersion(TerrorQuestStatus status, string stage)
    {
        var trial = CreateTrial(25);
        trial.Player.Aisling.Trackers.Enums.Set(status);
        trial.Stage.Should().Be(stage);
    }
}
