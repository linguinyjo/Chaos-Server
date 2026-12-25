#region
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming a Champion: Neal sends a warrior to Thibault, who wants a fallen Champion's shield carried to the deepest
///     cellar of House Macabre. The Champion's ghost rises there, and Aoife makes the change for Thibault's letter
/// </summary>
[NotInParallel]
public sealed class PathOfTheChampionTests
{
    private const string QUEST = "pathOfTheChampion";
    private const string SHIELD = "fallenChampionsShield";
    private const string LETTER = "warriorLetterOfRecommendation";
    private const string GHOST = "hmQualgeist";
    private const string CELLAR = "macabreCellar4-5";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player, string quest = QUEST)
        => World.Get<QuestService>()
                .GetStage(player.Aisling, quest);

    private static List<Monster> Ghosts(MapInstance map)
        => map.GetEntities<Monster>()
              .Where(monster => monster.Template.TemplateKey == GHOST)
              .ToList();

    private static void Defeat(TestPlayer player, Monster ghost)
    {
        ghost.Script.OnAttacked(player.Aisling, 100);
        ghost.Script.OnDeath();
        ghost.MapInstance.RemoveEntity(ghost);
    }

    private static void ChooseAtNeal(TestPlayer player, string path, string answer)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "neal"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick($"I want to become a {path}");
        player.Pick(answer);
    }

    //a warrior who has to find the shield
    private static (TestPlayer Player, Merchant Thibault) StartSearch(MapInstance? map = null)
    {
        map ??= World.CreateMap();
        var player = World.CreatePlayer(map, 50);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        var thibault = World.CreateNpc(map, "thibault");
        ChooseAtNeal(player, "Champion", "I will not step aside");
        AskThibault(player, thibault);
        player.Next(3);
        StageOf(player).Should().Be("returnTheShield");

        return (player, thibault);
    }

    private static void AskThibault(TestPlayer player, Merchant thibault)
    {
        player.Click(thibault);
        player.Pick("Path of the Champion");
    }

    [Test]
    public void TheWholeQuest_ShouldMakeAWarriorAChampion()
    {
        (var player, var thibault) = StartSearch();
        var map = player.Aisling.MapInstance;
        var aoife = World.CreateNpc(map, "aoife");

        //nothing happens without the shield
        player.WalkOn(CELLAR, 9, 7);
        Ghosts(map).Should().BeEmpty();
        StageOf(player).Should().Be("returnTheShield");

        for (var i = 0; (i < 1000) && (player.Count(SHIELD) == 0); i++)
            player.Kill("hmLich");

        player.Count(SHIELD).Should().Be(1);

        //carrying it there takes it, and wakes the ghost in the same step
        player.WalkOn(CELLAR, 9, 7);
        player.Count(SHIELD).Should().Be(0);
        StageOf(player).Should().Be("layToRest");
        player.WalkOn(CELLAR, 9, 8);
        Defeat(player, Ghosts(map).Should().ContainSingle().Subject);
        StageOf(player).Should().Be("returnToThibault");
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Warrior);

        //it stays at rest
        player.WalkOn(CELLAR, 9, 7);
        Ghosts(map).Should().BeEmpty();

        AskThibault(player, thibault);
        player.Next(2);
        player.Count(LETTER).Should().Be(1);

        player.Click(aoife);
        player.Pick("Path of the Champion");
        player.Next();
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Champion");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Champion);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
    }

    [Test]
    public void ALostShield_ShouldDropAgain_AndAGoneGhostShouldComeBack()
    {
        (var player, _) = StartSearch();
        var map = player.Aisling.MapInstance;
        player.Give(SHIELD);
        player.Drop(SHIELD, 1);

        for (var i = 0; (i < 1000) && (player.Count(SHIELD) == 0); i++)
            player.Kill("hmNikuru");

        player.WalkOn(CELLAR, 8, 5);
        map.RemoveEntity(Ghosts(map).Single());
        player.WalkOn(CELLAR, 12, 9);
        Ghosts(map).Should().ContainSingle();
    }

    [Test]
    public void Friends_ShouldFightTheSameGhost()
    {
        (var player, _) = StartSearch();
        (var friend, _) = StartSearch(player.Aisling.MapInstance);
        World.CreateGroup(player, friend);
        player.Give(SHIELD);
        friend.Give(SHIELD);
        player.WalkOn(CELLAR, 9, 7);
        friend.WalkOn(CELLAR, 9, 7);

        Defeat(friend, Ghosts(player.Aisling.MapInstance).Should().ContainSingle().Subject);
        StageOf(player).Should().Be("returnToThibault");
        StageOf(friend).Should().Be("returnToThibault");
    }

    [Test]
    public void ChangingYourMind_ShouldStartThePathOfTheGladiatorInstead()
    {
        (var player, var thibault) = StartSearch();
        player.Give(SHIELD);
        ChooseAtNeal(player, "Gladiator", "I will prove myself");

        StageOf(player).Should().Be(Quest.NOT_STARTED);
        StageOf(player, "pathOfTheGladiator").Should().Be("findColan");
        player.Count(SHIELD).Should().Be(0);
        player.Click(thibault);
        player.LastDialog.Should().NotContain("Path of the Champion");
    }

    /// <summary>
    ///     Both paths end with the same letter, so one earned for the other path must not be enough
    /// </summary>
    [Test]
    public void ALetterForTheOtherPath_ShouldBeTakenWhenChangingYourMind()
    {
        (var player, _) = StartSearch();
        player.Give(LETTER);
        ChooseAtNeal(player, "Gladiator", "I will prove myself");
        player.Count(LETTER).Should().Be(0);
    }

    [Test]
    public void TheRealCellar_ShouldReactInTheMiddle()
    {
        var cellar = World.Get<ISimpleCache>()
                          .Get<MapInstance>(CELLAR);

        for (var x = 8; x <= 12; x++)
            for (var y = 5; y <= 9; y++)
                cellar.GetDistinctReactorsAtPoint(new Chaos.Geometry.Point(x, y))
                      .Any()
                      .Should()
                      .Be((x, y) != (10, 7));
    }
}
