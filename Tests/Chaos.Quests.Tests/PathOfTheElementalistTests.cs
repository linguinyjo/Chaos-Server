#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Becoming an Elementalist: Chandra, hidden in Mehadi Swamp, wants a scroll that the liches of House Macabre
///     rarely drop. Aoife makes the change for Chandra's letter. Logan starts it, but doesn't say who to look for. Dar, Hadrian and Kiril teach the spells
/// </summary>
[NotInParallel]
public sealed class PathOfTheElementalistTests
{
    private const string QUEST = "pathOfTheElementalist";
    private const string SCROLL = "scrollOfTheFourElements";
    private const string LETTER = "wizardLetterOfRecommendation";
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static string StageOf(TestPlayer player)
        => World.Get<QuestService>()
                .GetStage(player.Aisling, QUEST);

    private static void Ask(TestPlayer player, Merchant npc, int pages)
    {
        player.Click(npc);
        player.Pick("Path of the Elementalist");
        player.Next(pages);
    }

    [Test]
    public void TheWholeQuest_ShouldNeedTheScroll_AndMakeAWizardAnElementalist()
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, BaseClass.Wizard);
        player.Aisling.UserStatSheet.SetMaxWeight(200);
        var chandra = World.CreateNpc(map, "chandra");

        player.Click(World.CreateNpc(map, "logan"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.LastDialog.Should().Contain("<I want to become an Enchanter>").And.Contain("<I want to become an Elementalist>");
        player.Pick("I want to become an Elementalist");
        player.Pick("I will master all four");

        //finding the right person is part of the quest
        player.Dialogs.Should().NotContain(dialog => dialog.Contains("Chandra") || dialog.Contains("Mehadi") || dialog.Contains("swamp"));

        //the liches keep the scroll until Chandra has asked for it
        StageOf(player).Should().Be("findChandra");
        player.Kill("hmLich", 500);
        player.Count(SCROLL).Should().Be(0);

        Ask(player, chandra, 3);
        StageOf(player).Should().Be("bringTheScroll");

        player.Kill("hmNagetier", 500);
        player.Count(SCROLL).Should().Be(0);

        //1 in 100 on average
        var scrolls = 0;

        for (var i = 0; i < 3000; i++)
        {
            player.Kill("hmLich");

            if (player.Count(SCROLL) == 0)
                continue;

            scrolls++;
            player.Drop(SCROLL, 1);
        }

        scrolls.Should().BeInRange(8, 60);

        player.Give(SCROLL);
        Ask(player, chandra, 2);
        player.Count(SCROLL).Should().Be(0);
        player.Count(LETTER).Should().Be(1);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Wizard);

        Ask(player, World.CreateNpc(map, "aoife"), 1);
        player.Pick("I am ready");
        player.LastDialog.Should().Contain("rise, Elementalist");
        player.Count(LETTER).Should().Be(0);
        player.Aisling.UserStatSheet.BaseClass.Should().Be(BaseClass.Elementalist);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
        player.Aisling.Legend.ContainsKey("pathAdvancement").Should().BeTrue();
    }

    /// <summary>
    ///     Finding the person who runs the quest is part of every advanced class quest, so the class trainer gives no hint
    /// </summary>
    [Test]
    [Arguments(BaseClass.Warrior, "neal", "Gladiator", "colan")]
    [Arguments(BaseClass.Warrior, "neal", "Champion", "thibault")]
    [Arguments(BaseClass.Priest, "erin", "Bishop", "cormac")]
    [Arguments(BaseClass.Priest, "erin", "Bard", "mioas")]
    [Arguments(BaseClass.Wizard, "logan", "Elementalist", "chandra")]
    [Arguments(BaseClass.Wizard, "logan", "Enchanter", "faePrincess")]
    [Arguments(BaseClass.Rogue, "keefe", "Assassin", "dislaidir")]
    [Arguments(BaseClass.Monk, "donnan", "Druid", "coibhi")]
    [Arguments(BaseClass.Monk, "donnan", "Disciple", "kyros")]
    public void TheTrainer_ShouldNotSayWhoToLookFor(BaseClass baseClass, string trainer, string path, string teacher)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 50, baseClass);
        var npc = World.CreateNpc(map, trainer);

        player.Click(npc);
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick($"I want to become a{(path is "Elementalist" or "Enchanter" or "Assassin" ? "n" : string.Empty)} {path}");
        player.Aisling.ActiveDialog.Get()!.Next(player.Aisling, 1);
        player.LastDialog.Should().Contain("is for you to discover");

        //asking again doesn't help
        player.Click(npc);
        player.Pick($"Path of the {path}");
        player.LastDialog.Should().Contain("I can't help you with that");

        string[] hints = [teacher, "Tagor", "Loures", "Mileth", "Suomi", "Mehadi", "church", "tavern", "castle", "swamp", "circle", "garden", "Woodland", "Shinewood", "Sapphire", "stream", "Karlopos", "Macabre", "forest", "princess"];

        foreach (var hint in hints)
            player.Dialogs.Should().NotContain(dialog => dialog.Contains(hint, StringComparison.OrdinalIgnoreCase), hint);

        //the teacher still knows what to do with them
        if (teacher == "faePrincess")
            World.CreateNpc(map, teacher).Script.OnPublicMessage(player.Aisling, "Greetings");
        else
            player.Click(World.CreateNpc(map, teacher));

        //Coibhi has no menu, and starts talking about the quest straight away
        player.LastDialog.Should().Contain(teacher == "coibhi" ? "You walked a long way to find this circle" : $"<Path of the {path}>");
    }

    [Test]
    public void Chandra_ShouldBeInTheSwamp_WherePlayersCanWalk()
    {
        var map = World.Get<Chaos.Storage.Abstractions.ISimpleCache>().Get<Chaos.Collections.MapInstance>("rishiMukulGathering");
        var chandra = map.GetEntities<Merchant>().Single(merchant => merchant.Template.TemplateKey == "chandra");
        (chandra.X, chandra.Y).Should().Be((19, 0));

        //every tile that can be reached from the way in
        var reached = new HashSet<(int X, int Y)> { (15, 30) };
        var queue = new Queue<(int X, int Y)>(reached);

        while (queue.TryDequeue(out var tile))
            foreach (var next in new[] { (tile.X + 1, tile.Y), (tile.X - 1, tile.Y), (tile.X, tile.Y + 1), (tile.X, tile.Y - 1) })
                if (!map.IsWall(new Chaos.Geometry.Point(next.Item1, next.Item2))
                    && reached.Add(next))
                    queue.Enqueue(next);

        //rocks stand right in front of Chandra, so players talk to them from the side
        reached.Should().Contain((20, 1));
    }

    [Test]
    public void EveryWizardSpell_ShouldHaveOneTrainer_AtTheRightLevel()
    {
        var map = World.CreateMap();

        var taught = ((string[])["dar", "hadrian", "kiril"]).SelectMany(
                                                                npc => World.CreateNpc(map, npc)
                                                                            .SpellsToTeach
                                                                            .Select(spell => (Npc: npc, spell.Template)))
                                                            .ToList();

        taught.Select(entry => entry.Template.TemplateKey).Should().OnlyHaveUniqueItems();

        foreach ((var npc, var template) in taught)
            npc.Should()
               .Be(template.Level switch { < 41 => "dar", 41 => "hadrian", _ => "kiril" }, template.TemplateKey);

        var spells = Directory.GetFiles(
                                  Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates", "Spells"),
                                  "*.json",
                                  SearchOption.AllDirectories)
                              .Select(path => World.Get<ISpellFactory>().Create(Path.GetFileNameWithoutExtension(path)).Template)
                              .Where(template => template.Class is BaseClass.Wizard or BaseClass.Elementalist or BaseClass.Enchanter)
                              .Select(template => template.TemplateKey)
                              .Where(key => key != "fire_breath")
                              .ToList();

        spells.Should().HaveCountGreaterThan(40);
        taught.Select(entry => entry.Template.TemplateKey).Should().Contain(spells);
    }

    [Test]
    [Arguments("suomiVillage", 61, 41, "suomiBlackMagicMaster", "hadrian")]
    [Arguments("undineVillage", 15, 12, "undineBlackMagicMaster", "kiril")]
    public void TheBlackMagicMasters_ShouldHaveADoorBothWays(string village, int doorX, int doorY, string house, string npc)
    {
        var player = World.CreatePlayer(World.CreateMap(), 50, BaseClass.Wizard);

        player.WalkOn(village, doorX, doorY);
        player.WaitForMap(house);

        player.Aisling
              .MapInstance
              .GetEntities<Merchant>()
              .Should()
              .ContainSingle(merchant => merchant.Template.TemplateKey == npc);

        player.WalkOn(house, 14, 7);
        player.WaitForMap(village);
        (player.Aisling.X, player.Aisling.Y).Should().Be((doorX + 1, doorY));
    }
}
