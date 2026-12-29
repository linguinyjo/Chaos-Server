#region
using Chaos.Scripting.QuestScripts.GeneralsOfDarkness;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Tests the quests of the game itself
/// </summary>
/// <remarks>
///     Apart from the check of all quest files, this uses a copy of the quest as it was when it was converted, so that the
///     quest can be changed without breaking these tests
/// </remarks>
[NotInParallel]
public sealed class GeneralsOfDarknessTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld(Path.Combine(System.AppContext.BaseDirectory, "Original"));

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string[] ReadRecording(string name) => File.ReadAllLines(Path.Combine(System.AppContext.BaseDirectory, name));

    [Test]
    public void AllQuestFiles_ShouldHaveNoMistakes()
    {
        using var world = new QuestWorld();
        var registry = world.Get<QuestRegistry>();

        //warnings are fine, such as for a monster that hasn't been placed on a map yet
        registry.Problems
                .Where(problem => problem.IsError)
                .Should()
                .BeEmpty();

        registry.Quests
                .Should()
                .NotBeEmpty();
    }

    [Test]
    public void Playthrough_ShouldMatchTheScriptedVersion()
    {
        var player = GeneralsPlaythrough.Run(World);
        player.Animations.Should().ContainSingle(animation => animation == 50, "the quest gives a legend mark");

        player.Dialogs
              .Select(dialog => dialog.Replace("\n", "\\n"))
              .Should()
              .Equal(ReadRecording("generalsOfDarkness.dialogs.txt"));

        //the scripted version didn't tell players that they got a quest item
        string[] newMessages = ["Goblin Armor: ", "Goblin Chief Heart: ", "Grimlock Queen Heart: "];

        player.Events
              .Where(message => !newMessages.Any(message.StartsWith))
              .Should()
              .Equal(ReadRecording("generalsOfDarkness.events.txt"));

        player.Events
              .Should()
              .ContainInOrder("Goblin Armor: 1/50", "Goblin Armor: 49/50", "Goblin Armor: 50/50");
    }

    [Test]
    [Arguments(20, false)]
    [Arguments(21, true)]
    [Arguments(49, true)]
    [Arguments(50, false)]
    public void Quest_ShouldOnlyBeOfferedWithinItsLevelRange(int level, bool isOffered)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level);

        player.Click(World.CreateNpc(map, "thibault"));

        player.LastDialog
              .Contains("<Generals of Darkness>")
              .Should()
              .Be(isOffered);
    }

    [Test]
    [Arguments(GeneralsOfDarknessQuestStatus.Started, "So, Thibault sent you")]
    [Arguments(GeneralsOfDarknessQuestStatus.SpokenToEdric, "Bring me")]
    [Arguments(GeneralsOfDarknessQuestStatus.GatheredTheArmor, "Come back to me")]
    [Arguments(GeneralsOfDarknessQuestStatus.ScoutMissionAccepted, "Come back to me")]
    [Arguments(GeneralsOfDarknessQuestStatus.ScoutedTheHearth, "Ah, you've returned")]
    [Arguments(GeneralsOfDarknessQuestStatus.ReturnedToEdric, "You must return to Thibault")]
    [Arguments(GeneralsOfDarknessQuestStatus.SlayTheGenerals, "The goblins are swarming")]
    [Arguments(GeneralsOfDarknessQuestStatus.Completed, "The goblins are swarming")]
    public void ExistingProgress_ShouldBeCarriedOver(GeneralsOfDarknessQuestStatus status, string edricSays)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map);
        player.Aisling.Trackers.Enums.Set(status);

        player.Click(World.CreateNpc(map, "edric"));

        player.LastDialog
              .Should()
              .StartWith($"Edric: {edricSays}");

        player.Click(World.CreateNpc(map, "thibault"));

        player.LastDialog
              .Contains("<Generals of Darkness>")
              .Should()
              .Be(status is GeneralsOfDarknessQuestStatus.ReturnedToEdric or GeneralsOfDarknessQuestStatus.SlayTheGenerals);
    }

    [Test]
    public void Kills_ShouldCountForGroupMembersOnTheSameMapOnly()
    {
        var map = World.CreateMap();
        var killer = World.CreatePlayer(map);
        var nearby = World.CreatePlayer(map);
        var faraway = World.CreatePlayer(World.CreateMap());
        var stranger = World.CreatePlayer(map);

        foreach (var player in (TestPlayer[])[killer, nearby, faraway, stranger])
            player.Aisling.Trackers.Enums.Set(GeneralsOfDarknessQuestStatus.SpokenToEdric);

        World.CreateGroup(killer, nearby)
             .Add(faraway.Aisling);
        faraway.Aisling.Group = killer.Aisling.Group;

        killer.Kill("ew6GoblinSoldier");

        killer.Count("goblinArmor")
              .Should()
              .Be(1);

        nearby.Count("goblinArmor")
              .Should()
              .Be(1);

        faraway.Count("goblinArmor")
               .Should()
               .Be(0);

        stranger.Count("goblinArmor")
                .Should()
                .Be(0);
    }

    [Test]
    public void Items_ShouldNotBeSkippable_ByDroppingThemDuringTheConversation()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map);
        var edric = World.CreateNpc(map, "edric");
        player.Aisling.Trackers.Enums.Set(GeneralsOfDarknessQuestStatus.SpokenToEdric);
        player.Give("goblinArmor", 50);

        player.Click(edric);
        player.Next();
        player.Drop("goblinArmor", 1);
        player.Next();

        player.LastDialog
              .Should()
              .StartWith("Edric: Bring me");

        player.Count("goblinArmor")
              .Should()
              .Be(49);
    }
}
