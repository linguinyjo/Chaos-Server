#region
using System.Text;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Extensions.Geometry;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.SpellScripts.WaystoneScripts;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
using Point = Chaos.Geometry.Point;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The spells of wizards, Elementalists and Enchanters, as planned in the class sheet
/// </summary>
[NotInParallel]
public sealed class WizardSpellTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static Aisling CreateCaster()
    {
        var caster = World.CreatePlayer(World.CreateMap(), 99, BaseClass.Enchanter).Aisling;
        caster.UserStatSheet.AddBonus(new Attributes { MaximumMp = 100_000, MaximumHp = 1000, Int = 100 });
        caster.UserStatSheet.SetMp(100_000);
        caster.UserStatSheet.SetHp(1000);

        return caster;
    }

    private static Monster CreateMonster(Aisling caster, int distance = 1, string key = "hmLich")
    {
        var monster = World.Get<IMonsterFactory>()
                           .Create(key, caster.MapInstance, new Point(caster.X + distance, caster.Y));
        caster.MapInstance.SimpleAdd(monster);

        return monster;
    }

    //straight away, without the short wait between spells
    private static void Cast(Aisling caster, string spell, Monster target)
        => World.Get<ISpellFactory>()
                .Create(spell)
                .Use(new SpellContext(caster, target));

    [Test]
    public void Dall_ShouldBlindInstantly_Every30Seconds()
    {
        var caster = CreateCaster();
        var monster = CreateMonster(caster);
        var dall = World.Get<ISpellFactory>().Create("dall");
        dall.Template.Level.Should().Be(41);
        dall.CastLines.Should().Be(0);

        dall.Use(new SpellContext(caster, monster));
        monster.IsBlind.Should().BeTrue();
        monster.Effects.Update(TimeSpan.FromSeconds(13.5));
        monster.IsBlind.Should().BeTrue();
        monster.Effects.Update(TimeSpan.FromSeconds(1));
        monster.IsBlind.Should().BeFalse();

        dall.Update(TimeSpan.FromSeconds(29));
        dall.CanUse().Should().BeFalse();
        dall.Update(TimeSpan.FromSeconds(1.1));
        dall.CanUse().Should().BeTrue();

        //mummies have their own, without the wait
        World.Get<ISpellFactory>().Create("monster_dall").Template.Cooldown.Should().BeNull();
        CreateMonster(caster, key: "mummy6").Spells.Should().Contain(spell => spell.Template.TemplateKey == "monster_dall");
    }

    /// <summary>
    ///     2 points a level, and advanced classes can carry 10 over. Gear can add a few more
    /// </summary>
    [Test]
    [Arguments("beag_srad_lamh", 12, 18, 0)]
    [Arguments("beag_sal_lamh", 12, 18, 0)]
    [Arguments("beag_creag_lamh", 12, 18, 0)]
    [Arguments("beag_athar_lamh", 12, 18, 0)]
    [Arguments("srad_lamh", 42, 49, 0)]
    [Arguments("sal_lamh", 42, 49, 0)]
    [Arguments("creag_lamh", 42, 49, 0)]
    [Arguments("athar_lamh", 42, 49, 0)]
    [Arguments("mor_srad_lamh", 46, 55, 10)]
    [Arguments("mor_sal_lamh", 46, 55, 10)]
    [Arguments("mor_creag_lamh", 46, 55, 10)]
    [Arguments("mor_athar_lamh", 46, 55, 10)]
    [Arguments("ard_srad_lamh", 72, 82, 10)]
    [Arguments("ard_sal_lamh", 72, 82, 10)]
    [Arguments("ard_creag_lamh", 72, 82, 10)]
    [Arguments("ard_athar_lamh", 72, 82, 10)]
    [Arguments("mor_cradh", 50, 59, 10)]
    public void StrongSpells_ShouldNeedMoreStatsThanTheirLevelGives(string spellKey, int earliest, int latest, int carriedOver)
    {
        var template = World.Get<ISpellFactory>().Create(spellKey).Template;
        var stats = template.LearningRequirements!.RequiredStats!;
        var points = new[] { stats.Str, stats.Int, stats.Wis, stats.Con, stats.Dex }.Sum(stat => stat - 3);
        var level = 1 + (int)Math.Ceiling((points - carriedOver) / 2.0);

        level.Should().BeInRange(earliest, latest).And.BeGreaterThan(template.Level);
    }

    /// <summary>
    ///     Without the limit, a monster without magic resistance would always be enchanted
    /// </summary>
    [Test]
    [Arguments("beag_seun", 0, 75)]
    [Arguments("seun", 0, 75)]
    [Arguments("mor_seun", 0, 75)]
    [Arguments("mor_seun", 35, 50)]
    [Arguments("slaodach1", 0, 100)]
    public void Seun_ShouldLandThreeTimesInFour_AtBest(string spellKey, int magicResistance, int expected)
    {
        const int CASTS = 3000;
        var caster = CreateCaster();
        caster.UserStatSheet.AddBonus(new Attributes { MaximumMp = 10_000_000 });
        caster.UserStatSheet.SetMp(10_000_000);
        var monster = CreateMonster(caster, key: "mummy6");
        monster.StatSheet.SetLevel(20);
        monster.StatSheet.AddBonus(new Attributes { MagicResistance = magicResistance - monster.StatSheet.EffectiveMagicResistance });
        monster.StatSheet.EffectiveMagicResistance.Should().Be((byte)magicResistance);
        caster.StatSheet.EffectiveHit.Should().Be(0);
        var landed = 0;

        for (var i = 0; i < CASTS; i++)
        {
            Cast(caster, spellKey, monster);

            foreach (var effect in monster.Effects.ToList())
            {
                landed++;
                monster.Effects.Terminate(effect.Name);
            }
        }

        (100.0 * landed / CASTS).Should().BeApproximately(expected, expected == 100 ? 0 : 5);
    }

    [Test]
    [Arguments("beag_seun")]
    [Arguments("seun")]
    [Arguments("mor_seun")]
    public void Seun_ShouldOnlyControlOneMonster_WithoutACooldown(string spellKey)
    {
        var map = World.CreateMap();

        Aisling CreateEnchanter()
        {
            var aisling = World.CreatePlayer(map, 99, BaseClass.Enchanter).Aisling;
            aisling.UserStatSheet.AddBonus(new Attributes { MaximumMp = 100_000 });
            aisling.UserStatSheet.SetMp(100_000);

            return aisling;
        }

        var caster = CreateEnchanter();
        var other = CreateEnchanter();
        var monsters = Enumerable.Range(1, 3).Select(distance => CreateMonster(caster, distance)).ToList();

        foreach (var monster in monsters)
            monster.StatSheet.SetLevel(20);

        bool CanCast(Aisling aisling, Monster target, string key) => World.Get<ISpellFactory>().Create(key).Script.CanUse(new SpellContext(aisling, target));

        void Enchant(Aisling aisling, Monster target)
        {
            //it can miss
            for (var i = 0; (i < 100) && !target.IsEnchanted(); i++)
                Cast(aisling, spellKey, target);

            target.IsEnchanted().Should().BeTrue();
        }

        World.Get<ISpellFactory>().Create(spellKey).Template.Cooldown.Should().BeNull();
        CanCast(caster, monsters[0], spellKey).Should().BeTrue();
        Enchant(caster, monsters[0]);

        //not on another monster, not to refresh it, and not with another seun
        foreach (var key in new[] { "beag_seun", "seun", "mor_seun" })
            foreach (var monster in monsters)
                CanCast(caster, monster, key).Should().BeFalse();

        var spell = World.Get<ISpellFactory>().Create(spellKey);
        caster.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();
        var mana = caster.UserStatSheet.CurrentMp;
        caster.TryUseSpell(spell, monsters[1].Id).Should().BeFalse();
        caster.UserStatSheet.CurrentMp.Should().Be(mana);

        //everyone has their own
        CanCast(other, monsters[1], spellKey).Should().BeTrue();
        Enchant(other, monsters[1]);

        //free again when it ends
        monsters[0].Effects.Update(TimeSpan.FromMinutes(1));
        monsters[0].IsEnchanted().Should().BeFalse();
        CanCast(caster, monsters[2], spellKey).Should().BeTrue();

        //or when the monster is gone
        Enchant(caster, monsters[2]);
        CanCast(caster, monsters[0], spellKey).Should().BeFalse();
        map.RemoveEntity(monsters[2]);
        CanCast(caster, monsters[0], spellKey).Should().BeTrue();
    }

    [Test]
    [Arguments("dar", "enchanter_beag_ioc", "beag_ioc", 11)]
    [Arguments("hadrian", "enchanter_ioc", "ioc", 41)]
    public void Enchanters_ShouldLearnHeals_ThatMatchThePriests(string trainer, string spellKey, string priestKey, int level)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, BaseClass.Enchanter);
        var spell = World.CreateNpc(player.Aisling.MapInstance, trainer).SpellsToTeach.Single(s => s.Template.TemplateKey == spellKey).Template;
        spell.Level.Should().Be(level);
        spell.Class.Should().Be(BaseClass.Enchanter);

        //2 points a level, and 10 carried over from before the class change
        var stats = spell.LearningRequirements!.RequiredStats!;
        new[] { stats.Str, stats.Int, stats.Wis, stats.Con, stats.Dex }.Sum(stat => stat - 3)
            .Should().BeInRange(level - 1, (level - 1) * 2 + 10);

        int Healed(string key)
        {
            var caster = CreateCaster();
            caster.UserStatSheet.AddBonus(new Attributes { MaximumHp = 100_000 });
            caster.UserStatSheet.SetHp(1);
            Cast(caster, key, caster);

            return caster.UserStatSheet.CurrentHp - 1;
        }

        void Cast(Aisling caster, string key, Aisling target) => World.Get<ISpellFactory>().Create(key).Use(new SpellContext(caster, target));

        Healed(spellKey).Should().BePositive().And.Be(Healed(priestKey));
    }

    [Test]
    [Arguments("beag_fas_nadur", 20)]
    [Arguments("fas_nadur", 30)]
    [Arguments("mor_fas_nadur", 40)]
    public void FasNadur_ShouldNotAddUp_OrPreventSleep(string spellKey, int multiplier)
    {
        var caster = CreateCaster();
        var monster = CreateMonster(caster);
        Cast(caster, spellKey, monster);
        monster.StatSheet.EffectiveElementalMultiplier.Should().Be((byte)multiplier);

        foreach (var other in new[] { "beag_fas_nadur", "fas_nadur", "mor_fas_nadur" })
            Cast(caster, other, monster);

        monster.StatSheet.EffectiveElementalMultiplier.Should().Be((byte)multiplier);

        Cast(caster, "pramh", monster);
        monster.IsAsleep(out _).Should().BeTrue();
    }

    [Test]
    [Arguments("slaodach1", 20)]
    [Arguments("slaodach2", 30)]
    [Arguments("slaodach3", 40)]
    public void Slaodach_ShouldSlowAttacks_WithoutAddingUp(string spellKey, int slow)
    {
        var caster = CreateCaster();
        var monster = CreateMonster(caster);
        var before = monster.StatSheet.EffectiveAttackSpeedPct;

        foreach (var spell in new[] { spellKey, "slaodach1", "slaodach2", "slaodach3" })
            Cast(caster, spell, monster);

        monster.StatSheet.EffectiveAttackSpeedPct.Should().Be(before - slow);
    }

    [Test]
    [Arguments("beag_pramh", "beag pramh", 10)]
    [Arguments("pramh", "pramh", 13)]
    [Arguments("mor_pramh", "mor pramh", 16)]
    [Arguments("mesmerize", "mesmerize", 20)]
    public void SleepSpells_ShouldLastLonger_TheStrongerTheyAre(string spellKey, string effectName, int seconds)
    {
        var caster = CreateCaster();
        var monster = CreateMonster(caster);

        //it can miss
        for (var i = 0; (i < 100) && !monster.IsAsleep(out _); i++)
            Cast(caster, spellKey, monster);

        monster.IsAsleep(out var effect).Should().BeTrue();
        effect.Should().Be(effectName);
        monster.Effects.Single().Remaining.Should().Be(TimeSpan.FromSeconds(seconds));
    }

    [Test]
    public void CeoPramh_ShouldBeABeagPramhAroundTheCaster_EveryTenMinutes()
    {
        var caster = CreateCaster();
        var monsters = Enumerable.Range(1, 3).Select(distance => CreateMonster(caster, distance)).ToList();
        var spell = World.Get<ISpellFactory>().Create("ceo_pramh");
        caster.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();

        caster.TryUseSpell(spell).Should().BeTrue();

        monsters.Select(monster => monster.IsAsleep(out _)).Should().Equal(true, false, false);
        monsters[0].Effects.Single().Remaining.Should().Be(TimeSpan.FromSeconds(10));
        caster.IsAsleep(out _).Should().BeFalse();
        caster.TryUseSpell(spell).Should().BeFalse();
        spell.Cooldown.Should().Be(TimeSpan.FromMinutes(10));
    }

    [Test]
    public void MorPian_ShouldIgnoreElements_AndHitLikeAMorSpell()
    {
        int Damage(string spell, Element defense, Element necklace = Element.None, bool fas = false)
        {
            var caster = CreateCaster();
            caster.StatSheet.SetOffenseElement(necklace);
            var monster = CreateMonster(caster);
            monster.StatSheet.SetDefenseElement(defense);
            monster.StatSheet.AddBonus(new Attributes { MaximumHp = 100_000 });
            monster.StatSheet.SetHp(100_000);

            if (fas)
                Cast(caster, "mor_fas_nadur", monster);

            Cast(caster, spell, monster);

            return 100_000 - monster.StatSheet.CurrentHp;
        }

        var normal = Damage("mor_pian", Element.Fire);
        normal.Should().BePositive();

        foreach (var element in new[] { Element.Water, Element.Wind, Element.Earth })
            Damage("mor_pian", element).Should().Be(normal);

        Damage("mor_pian", Element.Fire, Element.Water).Should().Be(normal);
        Damage("mor_pian", Element.Fire, fas: true).Should().Be(normal);

        //weaker than the right element, stronger than the wrong one
        normal.Should().BeInRange(Damage("mor_srad", Element.Fire) + 1, Damage("mor_sal", Element.Fire) - 1);
        ((double)normal / Damage("mor_creag", Element.Fire)).Should().BeApproximately(1, 0.03);
    }

    [Test]
    [Arguments("ard_srad_lamh", "mor_srad_lamh")]
    [Arguments("ard_sal_lamh", "mor_sal_lamh")]
    [Arguments("ard_creag_lamh", "mor_creag_lamh")]
    [Arguments("ard_athar_lamh", "mor_athar_lamh")]
    public void ArdLamhs_ShouldHitHarderThanMorLamhs_AllAround(string ard, string mor)
    {
        int Damage(string key)
        {
            var caster = CreateCaster();
            var near = CreateMonster(caster);
            var far = CreateMonster(caster, 6);
            (var nearHp, var farHp) = (near.StatSheet.CurrentHp, far.StatSheet.CurrentHp);
            caster.TryUseSpell(World.Get<ISpellFactory>().Create(key)).Should().BeTrue();
            far.StatSheet.CurrentHp.Should().BeLessThan(farHp);

            return nearHp - near.StatSheet.CurrentHp;
        }

        Damage(ard).Should().BeGreaterThan(Damage(mor));
    }

    [Test]
    public void EveryDescription_ShouldNameThePriceAndTheTrainersTown()
    {
        var map = World.CreateMap();

        foreach ((var npc, var town) in new[] { ("dar", "Mileth"), ("hadrian", "Suomi"), ("kiril", "Undine") })
            foreach (var spell in World.CreateNpc(map, npc).SpellsToTeach)
                spell.Template
                     .Description
                     .Should()
                     .Contain($"Gold required: {spell.Template.LearningRequirements!.RequiredGold}", spell.Template.TemplateKey)
                     .And
                     .Contain($"Location: {town} Black Magic Master", spell.Template.TemplateKey);
    }

    [Test]
    [Arguments("dachaidh", BaseClass.Wizard)]
    [Arguments("priest_dachaidh", BaseClass.Priest)]
    public void Dachaidh_ShouldGoToMileth_WithoutAChosenHome(string key, BaseClass path)
    {
        var player = World.CreatePlayer(World.CreateMap(), 41, path);
        player.Aisling.UserStatSheet.AddBonus(new Attributes { MaximumMp = 1000 });
        player.Aisling.UserStatSheet.SetMp(500);

        World.Get<ISpellFactory>().Create(key).Use(new SpellContext(player.Aisling, player.Aisling));
        player.WaitForMap("milethInn");
        player.Aisling.MapInstance.InstanceId.Should().BeEquivalentTo("milethInn");
        player.Aisling.MapInstance.IsWall(player.Aisling).Should().BeFalse();
        player.Aisling.UserStatSheet.CurrentMp.Should().Be(300);
    }

    [Test]
    [Arguments("riona", "milethInn")]
    [Arguments("saskia", "pietInn")]
    [Arguments("maria", "rucesionInn")]
    [Arguments("eeva", "suomiInn")]
    [Arguments("dorina", "tagorInn")]
    public void EveryInnkeeper_ShouldOfferAHome_AndDachaidhShouldGoThere(string keeper, string inn)
    {
        var map = World.Get<ISimpleCache>().Get<MapInstance>(inn);
        var npc = map.GetEntities<Merchant>().SingleOrDefault(merchant => merchant.Template.TemplateKey.EqualsI(keeper))
                  ?? World.CreateNpc(map, keeper);
        var spot = Point.From(npc).SpiralSearch(3).First(point => !point.Equals(Point.From(npc)) && map.IsWalkable(point));
        var player = World.CreatePlayer(map, 41, BaseClass.Wizard);
        player.Aisling.SetLocation(spot);

        player.Click(npc);
        player.LastDialog.Should().Contain($"welcome to {map.Name}");
        player.Pick("Make this inn my home");
        player.LastDialog.Should().Contain("this inn is your home");

        //cast from somewhere else
        var elsewhere = World.CreateMap();
        var caster = World.CreatePlayer(elsewhere, 41, BaseClass.Wizard);
        caster.Aisling.UserStatSheet.AddBonus(new Attributes { MaximumMp = 1000 });
        caster.Aisling.UserStatSheet.SetMp(500);
        var spell = World.Get<ISpellFactory>().Create("dachaidh");

        caster.Aisling.Trackers.Tags["home"] = player.Aisling.Trackers.Tags["home"];
        spell.Use(new SpellContext(caster.Aisling, caster.Aisling));
        caster.WaitForMap(inn);
        Point.From(caster.Aisling).Should().Be(Point.From(spot));
        caster.Aisling.UserStatSheet.CurrentMp.Should().Be(300);

        //already home
        spell.Use(new SpellContext(caster.Aisling, caster.Aisling));
        caster.Aisling.UserStatSheet.CurrentMp.Should().Be(300);
    }

    [Test]
    public void Teleport_ShouldUseUpABlueGemstone_OnlyWhenTravelling()
    {
        World.CreateNpc(World.CreateMap(), "cian").ItemsForSale.Should().Contain(item => item.Template.TemplateKey.EqualsI("blueGemstone"));
        World.Get<IItemFactory>().Create("blueGemstone").Template.BuyCost.Should().Be(150_000);

        var map = World.CreateMap();
        var caster = World.CreatePlayer(map, 71, BaseClass.Elementalist);
        var friend = World.CreatePlayer(map, 60);
        var beginner = World.CreatePlayer(map, 59);
        World.CreateGroup(caster, friend).Add(beginner.Aisling);
        caster.Aisling.UserStatSheet.AddBonus(new Attributes { MaximumMp = 1000 });
        var mana = (int)caster.Aisling.UserStatSheet.EffectiveMaximumMp;
        caster.Aisling.UserStatSheet.SetMp(mana);

        void CastTeleport()
            => World.Get<ISpellFactory>().Create("teleport").Use(new SpellContext(caster.Aisling, caster.Aisling));

        //the stones that are gone don't count
        caster.Aisling.Trackers.Flags.AddFlag(Waystone.MilethWaystone | Waystone.PietWaystone);

        //no waystones, so no menu and no mana spent, even with a gemstone
        caster.Give("blueGemstone");
        CastTeleport();
        caster.Dialogs.Should().BeEmpty();
        caster.Count("blueGemstone").Should().Be(1);
        caster.Aisling.UserStatSheet.CurrentMp.Should().Be(mana);
        caster.Drop("blueGemstone", 1);

        //study the stone itself
        var cr15 = World.Get<ISimpleCache>().Get<MapInstance>("cthonicRemains15");
        caster.Click(World.CreateNpc(cr15, "cthonicRemains_waystone"));
        caster.Pick("Commit the markings to memory");
        WaystoneData.GetStudied(caster.Aisling).Should().Equal(Waystone.CthonicRemains);
        caster.Dialogs.Clear();

        //no gemstone, so no menu and no mana spent
        CastTeleport();
        caster.Dialogs.Should().BeEmpty();
        caster.Aisling.UserStatSheet.CurrentMp.Should().Be(mana);

        caster.Give("blueGemstone", 2);
        CastTeleport();
        caster.Count("blueGemstone").Should().Be(2);

        caster.Pick("Cthonic Remains 15");
        caster.Count("blueGemstone").Should().Be(1);
        caster.WaitForMap("cthonicRemains15");
        friend.WaitForMap("cthonicRemains15");
        caster.Aisling.MapInstance.Should().Be(cr15);
        friend.Aisling.MapInstance.Should().Be(cr15);

        //too low a level for the area
        beginner.Aisling.MapInstance.Should().Be(map);
        beginner.Events.Should().Contain("You must be at least level 60 to enter this area.");
    }

    [Test]
    public void CthonicRemainsWaystone_ShouldStandInTheOpen_AndBeReachable()
    {
        var map = World.Get<ISimpleCache>().Get<MapInstance>("cthonicRemains15");
        var stone = new Point(62, 7);
        File.ReadAllText(Path.Combine(QuestWorld.RepositoryRoot, "Data/Configuration/MapInstances/cthonicRemains/cthonicRemains15/merchants.json"))
            .Should().Contain("\"(62, 7)\"");

        for (var x = -2; x <= 2; x++)
            for (var y = -2; y <= 2; y++)
                map.IsWall(new Point(stone.X + x, stone.Y + y)).Should().BeFalse($"({stone.X + x}, {stone.Y + y}) should be floor");

        //from where the teleport arrives to every way out
        var seen = new HashSet<Point> { new(62, 8) };
        var queue = new Queue<Point>(seen);

        while (queue.TryDequeue(out var point))
            foreach (var next in new[] { new Point(point.X + 1, point.Y), new Point(point.X - 1, point.Y), new Point(point.X, point.Y + 1), new Point(point.X, point.Y - 1) })
                if ((next != stone) && map.IsWithinMap(next) && !map.IsWall(next) && seen.Add(next))
                    queue.Enqueue(next);

        seen.Should().Contain([new Point(9, 21), new Point(78, 8), new Point(53, 75)]);
    }
}
