#region
using System.Text;
using System.Text.Json;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Geometry;
using Chaos.Geometry.Abstractions.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Templates;
using Chaos.Models.World;
using Chaos.Scripting.FunctionalScripts.ApplyDamage;
using Chaos.Scripting.MapScripts;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using Chaos.Services.Servers.Options;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The dream every new character starts in, rebuilt from a recording of the original tutorial with new conversations
/// </summary>
[NotInParallel]
public sealed class TutorialTests
{
    private const string MEADOW = "tutorialMeadow";
    private const string GARDEN = "tutorialGarden";
    private static readonly string[] Maps = [MEADOW, GARDEN, "tutorialWizardsHouse", "tutorialSmithy", "tutorialGardenersHouse"];
    private static readonly Point Start = new(26, 48);
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static MapInstance GetMap(string key) => World.Get<ISimpleCache>().Get<MapInstance>(key);

    private static Merchant GetNpc(string key)
        => Maps.SelectMany(map => GetMap(map).GetEntities<Merchant>()).Single(npc => npc.Template.TemplateKey == key);

    private static string StageOf(TestPlayer player, string quest) => World.Get<QuestService>().GetStage(player.Aisling, quest);

    /// <summary>
    ///     A player with the stats of a new character
    /// </summary>
    private static TestPlayer CreateBeginner()
    {
        var player = World.CreatePlayer(World.CreateMap(), 1, BaseClass.Peasant);
        var stats = player.Aisling.UserStatSheet;
        stats.AddTnl(50 - stats.ToNextLevel);
        stats.SetMaxWeight(UserStatSheet.NewCharacter.MaxWeight);
        stats.AddBonus(new Attributes { MaximumHp = 100, MaximumMp = 50, Str = 3, Int = 3, Wis = 3, Con = 3, Dex = 3 });
        stats.SetHp((int)stats.EffectiveMaximumHp);
        stats.SetMp((int)stats.EffectiveMaximumMp);

        return player;
    }

    private static void Look(TestPlayer player)
        => World.Get<ISkillFactory>().Create("look").Script.OnUse(new ActivationContext(player.Aisling, player.Aisling));

    private static void CastNis(TestPlayer player)
        => World.Get<ISpellFactory>().Create("nis").Script.OnUse(new SpellContext(player.Aisling, player.Aisling));

    private static void TakeEveryLesson(TestPlayer player)
    {
        player.Click(GetNpc("raghnall"));
        player.Next(3);
        player.Count("stick").Should().Be(1);
        StageOf(player, "tutorialCombat").Should().Be("beatGophers");
        player.Kill("gopher", 4);
        StageOf(player, "tutorialCombat").Should().Be("beatGophers");
        player.Kill("gopher");
        player.Click(GetNpc("raghnall"));
        player.Next(3);
        player.LastDialog.Should().Contain("Gerard");
        StageOf(player, "tutorialCombat").Should().Be("completed");

        player.Click(GetNpc("bartley"));
        player.Pick("Teach me the basics");
        player.Next(4);
        player.Count("apple").Should().Be(1);
        player.Count("baguette").Should().Be(2);
        player.Aisling.SkillBook.ContainsByTemplateKey("look").Should().BeTrue();
        StageOf(player, "tutorialBasics").Should().Be("useLook");

        Look(player);
        player.Events.Should().Contain(message => message.Contains("In front of you: nothing"));
        StageOf(player, "tutorialBasics").Should().Be("sayHello");
        World.Get<QuestService>().OnSpoken(player.Aisling, GetNpc("bartley"), "this is nothing");
        StageOf(player, "tutorialBasics").Should().Be("sayHello");
        World.Get<QuestService>().OnSpoken(player.Aisling, GetNpc("bartley"), "Hello Bartley!");
        player.Next(3);
        StageOf(player, "tutorialBasics").Should().Be("completed");

        player.Click(GetNpc("eachan"));
        player.Next(3);
        player.Aisling.SpellBook.ContainsByTemplateKey("nis").Should().BeTrue();
        CastNis(player);
        player.Events.Should().Contain(message => message.StartsWith("Year "));
        player.Click(GetNpc("eachan"));
        player.Next();
        StageOf(player, "tutorialMagic").Should().Be("completed");

        player.Click(GetNpc("gerard"));
        player.Next(2);
        player.Pick("I'll help you");
        player.Kill("whiteFloppy", 2);
        StageOf(player, "tutorialGarden").Should().Be("beatFloppies");
        player.Kill("brownFloppy");
        player.Click(GetNpc("gerard"));
        player.Next(2);
        StageOf(player, "tutorialGarden").Should().Be("completed");
        player.Aisling.Gold.Should().Be(600);
    }

    [Test]
    public void EveryLesson_ShouldEndAtLevel2()
    {
        var player = CreateBeginner();
        TakeEveryLesson(player);
        player.Aisling.UserStatSheet.Level.Should().Be(2);
        player.Dialogs.Should().NotContain(dialog => dialog.Contains("error", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public void Creatures_ShouldAlwaysGiveExperience_ButLessThanTheRatsOfMilethCrypt()
    {
        var rat = World.Get<ISimpleCache>().Get<MonsterTemplate>("common_rat").ExpReward;

        foreach ((var key, var expected) in ((string, int)[])[("gopher", 5), ("whiteFloppy", 8), ("brownFloppy", 8)])
        {
            expected.Should().BeLessThan(rat);
            var player = CreateBeginner();

            //enough for level 3, where nothing holds the player back
            for (var i = 1; i <= 100; i++)
            {
                player.Kill(key);
                player.Aisling.UserStatSheet.TotalExp.Should().Be((uint)(expected * i));
            }

            player.Aisling.UserStatSheet.Level.Should().BeGreaterThan(2);
        }
    }

    [Test]
    public void ACreature_ShouldFallToAFewSwings()
    {
        foreach (var key in (string[])["gopher", "whiteFloppy", "brownFloppy"])
        {
            var player = CreateBeginner();
            var aisling = player.Aisling;
            aisling.UserStatSheet.AddBonus(World.Get<IItemFactory>().Create("stick").Modifiers);
            aisling.Direction = Direction.Right;
            var monster = World.Get<IMonsterFactory>().Create(key, aisling.MapInstance, new Point(aisling.X + 1, aisling.Y));
            monster.Direction = Direction.Left;
            aisling.MapInstance.SimpleAdd(monster);
            var swings = 0;

            while (monster.IsAlive && (swings < 100))
            {
                aisling.TryUseSkill(World.Get<ISkillFactory>().Create("assail"));
                swings++;
            }

            Console.WriteLine($"{key}: {swings} swings");
            swings.Should().BeInRange(2, 12, key);
        }
    }

    [Test]
    [Arguments(MEADOW)]
    [Arguments(GARDEN)]
    [Arguments("tutorialWizardsHouse")]
    [Arguments("tutorialSmithy")]
    [Arguments("tutorialGardenersHouse")]
    public void Dying_ShouldLeadBackToTheStart_AndCostNothing(string mapKey)
    {
        TutorialMapScript.START_MAP.Should().Be(MEADOW);
        TutorialMapScript.StartPoint.Should().Be(Start);

        var player = CreateBeginner();
        var aisling = player.Aisling;
        var map = GetMap(mapKey);
        var elsewhere = Enumerable.Range(0, map.Template.Width)
                                  .SelectMany(x => Enumerable.Range(0, map.Template.Height).Select(y => new Point(x, y)))
                                  .First(point => map.IsWalkable(point, aisling) && !map.IsReactor(point) && (point != Start));

        aisling.TraverseMapAsync(map, elsewhere).GetAwaiter().GetResult();
        aisling.MapInstance.InstanceId.Should().Be(mapKey);
        Point.From(aisling).Should().Be(elsewhere);
        aisling.TryGiveGold(600);
        aisling.TryGiveItems(World.Get<IItemFactory>().Create("stick"));

        ApplyAttackDamageScript.Create().ApplyDamage(aisling, aisling, ApplyAttackDamageScript.Create(), 100000);

        //the map lists the player last. With other test worlds around, it can be another world's copy of the meadow
        SpinWait.SpinUntil(
                    () => (aisling.MapInstance.InstanceId == MEADOW)
                          && (Point.From(aisling) == Start)
                          && aisling.MapInstance.TryGetEntity<Aisling>(aisling.Id, out _),
                    5000)
                .Should()
                .BeTrue();
        aisling.StatSheet.HealthPercent.Should().Be(100);
        aisling.IsDead.Should().BeFalse();
        aisling.IsSkulled().Should().BeFalse();
        aisling.Gold.Should().Be(600);
        player.Count("stick").Should().Be(1);
        aisling.MapInstance.RemoveEntity(aisling);
    }

    [Test]
    public void DyingAnywhereElse_ShouldStillBeARealDeath()
    {
        var aisling = CreateBeginner().Aisling;
        ApplyAttackDamageScript.Create().ApplyDamage(aisling, aisling, ApplyAttackDamageScript.Create(), 100000);
        aisling.IsAlive.Should().BeFalse();
        aisling.IsSkulled().Should().BeTrue();
    }

    [Test]
    public void TheLessons_ShouldNotShowTheSwirl()
    {
        var player = CreateBeginner();
        TakeEveryLesson(player);
        player.Animations.Should().NotContain(50);
        player.Events.Count(message => message == "[sound 42]").Should().Be(4);
    }

    [Test]
    public void TheWelcome_ShouldBeShownOnce()
    {
        var player = CreateBeginner();
        player.WalkOn(MEADOW, 26, 47);
        player.LastDialog.Should().Contain("dream");
        player.Next(2);
        player.LastDialog.Should().Contain("knight");
        var count = player.Dialogs.Count;
        player.WalkOn(MEADOW, 25, 48);
        player.Dialogs.Should().HaveCount(count);
    }

    [Test]
    public void WakingUp_WithoutTheLessons_ShouldLeadToMileth_WithNothing()
    {
        var player = CreateBeginner();
        player.WalkOn(MEADOW, 49, 30);

        //there is something to miss out on, but not what
        player.LastDialog.Should().Contain(": You have not finished the tutorial. If you leave early, you will miss out on any rewards. Are you sure you wish to wake up?");
        player.Pick("Stay a little longer");
        player.Count("dirk").Should().Be(0);

        player.WalkOn(MEADOW, 49, 30);
        player.Pick("Wake up");
        player.WaitForMap("milethInnRoom");
        player.Aisling.MapInstance.InstanceId.Should().BeEquivalentTo("milethInnRoom");
        player.Count("dirk").Should().Be(0);
        player.Aisling.Gold.Should().Be(0);

        //what the lessons teach is learned anyway
        KnowsLookAndNisOnce(player);

        //the gold and the rings are only for finishing the lessons
        player.Count("dreamSpinelRing").Should().Be(0);

        player.WalkOn(MEADOW, 49, 30);
        player.Pick("Wake up");
        player.Count("dirk").Should().Be(0);
        player.Aisling.Gold.Should().Be(0);
    }

    [Test]
    public void WakingUp_AfterEveryLesson_ShouldGiveGoldAndTwoRings_Once()
    {
        var player = CreateBeginner();
        TakeEveryLesson(player);
        player.Count("dreamSpinelRing").Should().Be(0);
        var gold = player.Aisling.Gold;

        for (var i = 0; i < 2; i++)
        {
            player.WalkOn(MEADOW, 49, 30);
            player.Aisling.ActiveDialog.Get()!.Text.Equals("The path fades into light. Follow it and you will wake up in the town of {=sMileth{=a.").Should().BeTrue();
            player.Pick("Wake up");
            player.WaitForMap("milethInnRoom");
            player.Aisling.Inventory.Count(item => item.Template.TemplateKey == "dreamSpinelRing").Should().Be(2);
            player.Aisling.Gold.Should().Be(gold + 1000);
            KnowsLookAndNisOnce(player);
        }
    }

    private static void KnowsLookAndNisOnce(TestPlayer player)
    {
        player.Aisling.SkillBook.Count(skill => skill.Template.TemplateKey == "look").Should().Be(1);
        player.Aisling.SpellBook.Count(spell => spell.Template.TemplateKey == "nis").Should().Be(1);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void RingsFromTheTutorial_ShouldPerish_OnlyWhenThePlayerReallyDies(bool saved)
    {
        var player = CreateBeginner();
        var aisling = player.Aisling;
        var map = aisling.MapInstance;
        var items = World.Get<IItemFactory>();

        //two worn, one in the bag, and an ordinary ring next to it
        for (var i = 0; i < 2; i++)
        {
            aisling.Inventory.TryAddToNextSlot(items.Create("dreamSpinelRing"));
            aisling.Inventory.First(item => item.Template.TemplateKey == "dreamSpinelRing").Script.OnUse(aisling);
        }

        aisling.Equipment.Count(item => item.Template.TemplateKey == "dreamSpinelRing").Should().Be(2);
        aisling.Inventory.TryAddToNextSlot(items.Create("dreamSpinelRing"));
        aisling.Inventory.TryAddToNextSlot(items.Create("smallSpinelRing"));

        ApplyAttackDamageScript.Create().ApplyDamage(aisling, aisling, ApplyAttackDamageScript.Create(), 100000);
        aisling.IsSkulled().Should().BeTrue();
        aisling.Equipment.Should().HaveCount(2, "being skulled isn't death yet");

        if (saved)
        {
            aisling.Effects.Dispel("skulled");
            aisling.Equipment.Count(item => item.Template.TemplateKey == "dreamSpinelRing").Should().Be(2);
            player.Count("dreamSpinelRing").Should().Be(1);

            return;
        }

        aisling.Effects.Terminate("skulled");
        aisling.Equipment.Should().BeEmpty();
        player.Count("dreamSpinelRing").Should().Be(0);

        var dropped = map.GetEntities<GroundItem>().Select(ground => ground.Item.Template.TemplateKey).ToList();
        dropped.Should().Contain("smallSpinelRing").And.NotContain("dreamSpinelRing");
    }

    [Test]
    public void RingsFromTheTutorial_ShouldNotBeSellable_ButDroppedOnesShould()
    {
        var merchants = World.Get<ISimpleCache<MerchantTemplate>>();
        merchants.ForceLoad();
        var shops = merchants.Where(merchant => merchant.ItemsToBuy.ContainsI("smallSpinelRing")).Select(merchant => merchant.TemplateKey).ToList();
        shops.Should().HaveCount(17);

        var items = World.Get<IItemFactory>();
        var map = World.CreateMap();

        foreach (var shop in shops.Select(key => World.CreateNpc(map, key)))
        {
            shop.IsBuying(items.Create("smallSpinelRing")).Should().BeTrue(shop.Name);
            shop.IsBuying(items.Create("dreamSpinelRing")).Should().BeFalse(shop.Name);
        }

        merchants.Where(merchant => merchant.ItemsToBuy.ContainsI("dreamSpinelRing")).Should().BeEmpty();

        //the bank must not turn one into the other
        var bank = World.CreatePlayer(map).Aisling.Bank;
        bank.Deposit(items.Create("smallSpinelRing"));
        bank.Deposit(items.Create("dreamSpinelRing"));
        bank.CountOf("Small Spinel Ring").Should().Be(1);
        bank.CountOf("Dream Spinel Ring").Should().Be(1);
    }

    /// <summary>
    ///     Walks everywhere a new player can go, with the doors open
    /// </summary>
    [Test]
    public void EveryPlace_ShouldBeWithinReach_AndHaveAWayBack()
    {
        var seen = Explore(MEADOW, Start);

        seen.Keys.Should().BeEquivalentTo([..Maps, "milethInnRoom"]);

        foreach (var key in Maps)
        {
            var map = GetMap(key);

            foreach (var npc in map.GetEntities<Merchant>())
            {
                map.IsWall(Point.From(npc)).Should().BeFalse($"{npc.Name} stands in a wall");

                seen[key].Should().Contain(point => Math.Abs(point.X - npc.X) + Math.Abs(point.Y - npc.Y) <= 8, $"{npc.Name} is too far away to click");
            }

            //wherever you land, you can walk back to where you started
            foreach (var landing in Warps(map).Select(warp => warp.To).Where(to => Maps.ContainsI(to.Map)))
            {
                GetMap(landing.Map).IsWall(new Point(landing.X, landing.Y)).Should().BeFalse($"{landing} is a wall");
                Tiles(GetMap(landing.Map)).Should().NotContain(new Point(landing.X, landing.Y), "arriving on a warp is confusing");
                Explore(landing.Map, new Point(landing.X, landing.Y)).Should().ContainKey(MEADOW);
            }
        }

        return;

        static IEnumerable<Point> Tiles(MapInstance map) => map.GetEntities<ReactorTile>().Select(Point.From);

        static IEnumerable<(Point From, Location To)> Warps(MapInstance map)
            => map.GetEntities<ReactorTile>()
                  .Where(tile => tile.ScriptVars.ContainsKey("warp"))
                  .Select(tile => (Point.From(tile), tile.ScriptVars["warp"].GetRequired<Location>("destination")));

        static Dictionary<string, HashSet<Point>> Explore(string startMap, Point start)
        {
            var seen = new Dictionary<string, HashSet<Point>>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<(string Map, Point Point)>([(startMap, start)]);

            while (queue.TryDequeue(out var at))
            {
                if (!seen.TryGetValue(at.Map, out var points))
                    seen[at.Map] = points = [];

                if (!points.Add(at.Point) || !Maps.ContainsI(at.Map))
                    continue;

                var map = GetMap(at.Map);

                if (Warps(map).Where(warp => warp.From == at.Point).Select(warp => warp.To).FirstOrDefault() is { } to)
                {
                    queue.Enqueue((to.Map, new Point(to.X, to.Y)));

                    continue;
                }

                if ((at.Map == MEADOW) && (at.Point.X == 49) && at.Point.Y is >= 27 and <= 33)
                    queue.Enqueue(("milethInnRoom", new Point(2, 3)));

                foreach ((var x, var y) in ((int, int)[])[(0, 1), (0, -1), (1, 0), (-1, 0)])
                {
                    var next = new Point(at.Point.X + x, at.Point.Y + y);

                    if (map.IsWithinMap(next) && (map.Template.Doors.ContainsKey(next) || !map.Template.IsWall(next)))
                        queue.Enqueue((at.Map, next));
                }
            }

            return seen;
        }
    }

    [Test]
    public void EveryAnswer_ShouldLeadSomewhere()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates", "Dialogs");
        var known = Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string[] files = [..Directory.GetFiles(Path.Combine(folder, "tutorial"), "*.json", SearchOption.AllDirectories), ..Directory.GetFiles(Path.Combine(folder, "mileth", "riona"))];
        files.Should().HaveCountGreaterThan(25);

        foreach (var file in files)
        {
            var dialog = World.Get<ISimpleCache>().Get<DialogTemplate>(Path.GetFileNameWithoutExtension(file));

            foreach (var key in dialog.Options.Select(option => option.DialogKey).Append(dialog.NextDialogKey).Where(key => !string.IsNullOrEmpty(key) && !key.EqualsI("close")))
                known.Should().Contain(key!, file);
        }

        //all five paths, each back at the question they came from
        var player = CreateBeginner();
        player.Click(GetNpc("bartley"));
        player.Pick("Which path should I choose?");

        foreach (var path in (string[])["Warrior", "Priest", "Wizard", "Monk", "Rogue"])
        {
            player.Pick(path);
            player.LastDialog.Should().Contain($"The {{=s{path}{{=a");
            player.Next(3);
            player.LastDialog.Should().Contain("There are five");
        }
    }

    [Test]
    [Arguments("appsettings.json")]
    [Arguments("appsettings.prod.json")]
    [Arguments("appsettingsLinux.json")]
    [Arguments("appsettingsWindows.json")]
    public void NewCharacters_ShouldStartInTheTutorial(string file)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(QuestWorld.RepositoryRoot, "Chaos", file)), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var options = json.RootElement.GetProperty("Options").GetProperty("LoginOptions");
        options.GetProperty("StartingMapInstanceId").GetString().Should().Be(MEADOW);
        options.GetProperty("StartingPointStr").GetString().Should().Be($"({Start.X}, {Start.Y})");
        GetMap(MEADOW).IsWall(Start).Should().BeFalse();
    }
}
