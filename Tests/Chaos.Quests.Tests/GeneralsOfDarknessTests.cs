#region
using Chaos.Scripting.QuestScripts.GeneralsOfDarkness;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Tests the quests of the game itself
/// </summary>
[NotInParallel]
public sealed class GeneralsOfDarknessTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string[] ReadRecording(string name) => File.ReadAllLines(Path.Combine(System.AppContext.BaseDirectory, name));

    [Test]
    public void AllQuestFiles_ShouldHaveNoProblems()
    {
        var registry = World.Get<QuestRegistry>();

        registry.Problems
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

        player.Dialogs
              .Select(dialog => dialog.Replace("\n", "\\n"))
              .Should()
              .Equal(ReadRecording("generalsOfDarkness.dialogs.txt"));

        player.Events
              .Should()
              .Equal(ReadRecording("generalsOfDarkness.events.txt"));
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
