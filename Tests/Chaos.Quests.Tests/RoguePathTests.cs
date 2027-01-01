#region
using System.Text;
using System.Text.Json;
using Chaos.Collections;
using Chaos.Collections.Common;
using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Extensions.Common;
using Chaos.Extensions.Geometry;
using Chaos.Geometry;
using Chaos.Geometry.Abstractions.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Observers;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The abilities of Assassins and Archers, the Rogue abilities whose level changed, and the skills for bows and staves, as planned in the class sheet
/// </summary>
[NotInParallel]
public sealed class RoguePathTests
{
    private const int HP = 1_000_000;
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    private static TestPlayer CreatePlayer(BaseClass path = BaseClass.Assassin, int level = 99)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, path);
        var aisling = player.Aisling;
        aisling.UserStatSheet.AddBonus(new Attributes { Str = 100, Int = 100, Wis = 100, Con = 100, Dex = 100, MaximumHp = HP, MaximumMp = 10_000 });
        aisling.UserStatSheet.SetHp(HP);
        aisling.UserStatSheet.SetMp(10_000);
        aisling.UserStatSheet.SetMaxWeight(200);
        aisling.Direction = Direction.Right;
        player.Aisling.TryGiveGold(10_000_000);

        return player;
    }

    private static Monster CreateMonster(Creature near, Direction direction, int distance = 1, string key = "common_rat")
    {
        var monster = World.Get<IMonsterFactory>().Create(key, near.MapInstance, new Point(near.X + distance, near.Y));
        monster.StatSheet.AddBonus(new Attributes { MaximumHp = HP });
        monster.StatSheet.SetHp(HP);
        monster.Direction = direction;
        near.MapInstance.SimpleAdd(monster);

        return monster;
    }

    private static Skill Know(Aisling aisling, string key)
    {
        var skill = World.Get<ISkillFactory>().Create(key);
        aisling.SkillBook.TryAddToNextSlot(skill).Should().BeTrue();

        return skill;
    }

    private static int Hit(Aisling aisling, Skill skill, Creature target)
    {
        target.StatSheet.SetHp(HP);
        skill.Use(new ActivationContext(aisling, aisling));

        return HP - target.StatSheet.CurrentHp;
    }

    [Test]
    [Arguments("rogueAmbush", BaseClass.Rogue, 11, true, "daithi")]
    [Arguments("hide", BaseClass.Rogue, 41, false, "fisk")]
    [Arguments("lay_sleep_trap", BaseClass.Rogue, 41, false, "fisk")]
    [Arguments("lay_coiled_bolt_trap", BaseClass.Rogue, 41, false, "fisk")]
    [Arguments("backstab", BaseClass.Assassin, 11, true, "daithi")]
    [Arguments("stabAndTwist", BaseClass.Assassin, 11, true, "daithi")]
    [Arguments("smoke_bomb", BaseClass.Assassin, 41, false, "fisk")]
    [Arguments("slice", BaseClass.Assassin, 41, true, "fisk")]
    [Arguments("rearStrike1", BaseClass.Assassin, 41, true, "fisk")]
    [Arguments("shadowFigure", BaseClass.Assassin, 41, true, "fisk")]
    [Arguments("midnightSlash", BaseClass.Assassin, 71, true, "baltasar")]
    [Arguments("stabTwice", BaseClass.Assassin, 71, true, "baltasar")]
    [Arguments("assassinStrike", BaseClass.Assassin, 71, true, "baltasar")]
    [Arguments("bomb", BaseClass.Assassin, 71, false, "baltasar")]
    [Arguments("kidneyShot", BaseClass.Assassin, 97, true, "baltasar")]
    [Arguments("archery", BaseClass.Archer, 41, true, "fisk")]
    [Arguments("arrowShot1", BaseClass.Archer, 41, true, "fisk")]
    [Arguments("trap_mastery", BaseClass.Archer, 11, true, "daithi")]
    [Arguments("star_arrow_1", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("frost_arrow_1", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("blinding_bolt", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("life_arrow", BaseClass.Archer, 71, false, "baltasar")]
    [Arguments("volley", BaseClass.Archer, 71, false, "baltasar")]
    [Arguments("lay_bolt_trap", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("lay_spring_trap", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("lay_maiden_trap", BaseClass.Archer, 71, false, "baltasar")]
    [Arguments("lay_greater_blind_snare", BaseClass.Archer, 11, false, "daithi")]
    [Arguments("lay_greater_sleep_snare", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("lay_greater_poison_snare", BaseClass.Archer, 41, false, "fisk")]
    [Arguments("lay_great_blind_snare", BaseClass.Archer, 71, false, "baltasar")]
    [Arguments("lay_great_sleep_snare", BaseClass.Archer, 71, false, "baltasar")]
    [Arguments("lay_great_poison_snare", BaseClass.Archer, 71, false, "baltasar")]
    public void TheTrainers_ShouldTeachIt_AtTheLevelOfTheSheet(string key, BaseClass path, int level, bool isSkill, string trainer)
    {
        TryLearn(CreatePlayer(path, level - 1), trainer, key, isSkill).Should().BeFalse();
        TryLearn(CreatePlayer(path, level), trainer, key, isSkill).Should().BeTrue();
    }

    private static bool TryLearn(TestPlayer player, string trainer, string key, bool isSkill)
    {
        player.Click(World.CreateNpc(player.Aisling.MapInstance, trainer));
        player.Pick(isSkill ? "Learn Skill" : "Learn Spell");
        var dialog = player.Aisling.ActiveDialog.Get()!;

        var name = isSkill
            ? dialog.Skills.Single(skill => skill.Template.TemplateKey.EqualsI(key)).Template.Name
            : dialog.Spells.Single(spell => spell.Template.TemplateKey.EqualsI(key)).Template.Name;
        dialog.MenuArgs = new ArgumentCollection(dialog.MenuArgs.Append(name));
        player.Next();
        player.Pick("Yes");

        return isSkill ? player.Aisling.SkillBook.ContainsByTemplateKey(key) : player.Aisling.SpellBook.ContainsByTemplateKey(key);
    }

    [Test]
    public void Rogues_ShouldNotBeOfferedAssassinSkills()
    {
        var player = CreatePlayer(BaseClass.Rogue);
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "daithi"));
        player.Pick("Learn Skill");
        player.Aisling.ActiveDialog.Get()!.Skills.Should().NotContain(skill => skill.Template.Class == BaseClass.Assassin);
    }

    [Test]
    public void Backstab_ShouldDoubleDamageFromBehind_AndNotFromTheFront()
    {
        var assassin = CreatePlayer().Aisling;
        var target = CreateMonster(assassin, Direction.Left);
        var skill = Know(assassin, "rearStrike1");
        var front = Hit(assassin, skill, target);
        front.Should().BePositive();
        target.Direction = Direction.Right;
        Hit(assassin, skill, target).Should().BeCloseTo(front * 3 / 2, 3);

        //pressing it does nothing
        Know(assassin, "backstab").Use(new ActivationContext(assassin, assassin));
        Hit(assassin, skill, target).Should().BeCloseTo(front * 2, 3);
        target.Direction = Direction.Left;
        Hit(assassin, skill, target).Should().Be(front);
    }

    [Test]
    public void AssassinStrike_ShouldOnlyWorkFromBehind_WithoutWastingItsCooldown()
    {
        var assassin = CreatePlayer().Aisling;
        var target = CreateMonster(assassin, Direction.Left);
        var skill = Know(assassin, "assassinStrike");

        assassin.TryUseSkill(skill).Should().BeFalse();
        target.StatSheet.CurrentHp.Should().Be(HP);
        skill.CanUse().Should().BeTrue();

        target.Direction = Direction.Right;
        assassin.TryUseSkill(skill).Should().BeTrue();
        target.StatSheet.CurrentHp.Should().BeLessThan(HP);
        skill.CanUse().Should().BeFalse();
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public void ShadowFigure_ShouldMoveBehindTheTarget_AndHitIt(int distance)
    {
        var assassin = CreatePlayer().Aisling;

        //the usual place of test players is inside a wall, and nobody can jump into walls
        var map = assassin.MapInstance;

        assassin.SetLocation(
            Enumerable.Range(0, map.Template.Height)
                      .SelectMany(y => Enumerable.Range(0, map.Template.Width - 5).Select(x => new Point(x, y)))
                      .First(start => Enumerable.Range(0, 5).All(step => map.IsWalkable(new Point(start.X + step, start.Y), assassin, false))));
        var target = CreateMonster(assassin, Direction.Left, distance);

        Hit(assassin, Know(assassin, "shadowFigure"), target).Should().BePositive();
        assassin.X.Should().Be(target.X + 1);
        assassin.Direction.Should().Be(Direction.Left);
    }

    [Test]
    public void RearStrike_ShouldHitEveryoneWithinFiveTiles()
    {
        var assassin = CreatePlayer().Aisling;
        var near = CreateMonster(assassin, Direction.Left, 2);
        var far = CreateMonster(assassin, Direction.Left, 5);
        var tooFar = CreateMonster(assassin, Direction.Left, 6);

        Hit(assassin, Know(assassin, "rearStrike1"), near).Should().BePositive();
        far.StatSheet.CurrentHp.Should().BeLessThan(HP);
        tooFar.StatSheet.CurrentHp.Should().Be(HP);
    }

    [Test]
    public void SmokeBomb_ShouldBlindWithinThreeTiles_ForSevenSeconds()
    {
        var assassin = CreatePlayer().Aisling;
        var near = CreateMonster(assassin, Direction.Left, 3);
        var far = CreateMonster(assassin, Direction.Left, 4);

        var smokeBomb = World.Get<ISpellFactory>().Create("smoke_bomb");
        assassin.SpellBook.TryAddToNextSlot(smokeBomb).Should().BeTrue();
        smokeBomb.CastLines.Should().Be(0);
        smokeBomb.Use(new SpellContext(assassin, assassin));

        //it counts towards the next level of the spell
        assassin.Trackers.Counters.TryGetValue("smoke_bomb", out var uses).Should().BeTrue();
        uses.Should().Be(1);
        near.Effects.Should().ContainSingle();
        far.Effects.Should().BeEmpty();

        near.Effects.Update(TimeSpan.FromSeconds(6));
        near.Effects.Should().ContainSingle();
        near.Effects.Update(TimeSpan.FromSeconds(1.1));
        near.Effects.Should().BeEmpty();
    }

    [Test]
    public void Bomb_ShouldHideTheAssassin_AndMakeNearbyMonstersForgetOnlyThem()
    {
        var player = CreatePlayer();
        var assassin = player.Aisling;
        var friend = World.CreatePlayer(assassin.MapInstance, 99).Aisling;
        var near = CreateMonster(assassin, Direction.Left, 2);
        var far = CreateMonster(assassin, Direction.Left, 9);

        foreach (var monster in new[] { near, far })
        {
            monster.AggroList.AddAggro(assassin, 5000);
            monster.AggroList.AddAggro(friend, 100);
            monster.Target = assassin;
        }

        var bomb = World.Get<ISpellFactory>().Create("bomb");
        bomb.CastLines.Should().Be(0);
        bomb.Template.Cooldown.Should().Be(TimeSpan.FromSeconds(24));
        bomb.Use(new SpellContext(assassin, assassin));

        near.AggroList.GetAggro(assassin).Should().Be(0);
        near.AggroList.GetAggro(friend).Should().Be(100);
        near.Target.Should().BeNull();
        far.AggroList.GetAggro(assassin).Should().Be(5000);
        far.Target.Should().Be(assassin);

        //hidden from the monsters that forgot, until the next attack. Another bomb hides again
        assassin.Visibility.Should().Be(VisibilityType.Hidden);
        near.CanSee(assassin).Should().BeFalse();
        World.Get<ISpellFactory>().Create("bomb").Use(new SpellContext(assassin, assassin));
        assassin.Visibility.Should().Be(VisibilityType.Hidden);
        assassin.Effects.Should().ContainSingle(effect => effect.Name == "Hide");
        Hit(assassin, Know(assassin, "rearStrike1"), near).Should().BePositive();
        assassin.Visibility.Should().Be(VisibilityType.Normal);

        Chaos.Extensions.ScriptExtensions.Is<Chaos.Scripting.SpellScripts.DropEnmityScript>(bomb.Script, out var script).Should().BeTrue();
        script!.CasterAnimation!.TargetAnimation.Should().Be(76);
    }

    [Test]
    [Arguments("stabAndTwist")]
    [Arguments("stabTwice")]
    public void Stabs_ShouldNeedADagger(string key)
    {
        var assassin = CreatePlayer().Aisling;
        var target = CreateMonster(assassin, Direction.Left);
        var skill = Know(assassin, key);

        Hit(assassin, skill, target).Should().Be(0);
        assassin.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create("blossomDagger"), out _).Should().BeTrue();
        Hit(assassin, skill, target).Should().BePositive();
    }

    [Test]
    [Arguments("slice")]
    [Arguments("midnightSlash")]
    public void ExtraAssails_ShouldHit(string key)
    {
        var assassin = CreatePlayer().Aisling;
        var target = CreateMonster(assassin, Direction.Left);
        Hit(assassin, Know(assassin, key), target).Should().BePositive();
    }

    [Test]
    public void ArrowShots_ShouldReplaceEachOther_InTheSamePlace()
    {
        var player = CreatePlayer(BaseClass.Archer);
        var book = player.Aisling.SkillBook;

        //the better ones need the one before
        TryLearn(player, "baltasar", "arrowShot2", true).Should().BeFalse();
        TryLearn(player, "fisk", "arrowShot1", true).Should().BeTrue();
        var slot = book.Single(skill => skill.Template.TemplateKey == "arrowShot1").Slot;
        Know(player.Aisling, "archery");

        TryLearn(player, "baltasar", "arrowShot2", true).Should().BeTrue();
        TryLearn(player, "baltasar", "arrowShot3", true).Should().BeTrue();
        book.Where(skill => skill.Template.TemplateKey.StartsWith("arrowShot")).Should().ContainSingle()
            .Which.Slot.Should().Be(slot);

        //the old ones are not offered again
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "fisk"));
        player.Pick("Learn Skill");
        player.Aisling.ActiveDialog.Get()!.Skills.Should().NotContain(skill => skill.Template.TemplateKey.StartsWith("arrowShot"));
    }

    [Test]
    [Arguments("I want to become an Archer", BaseClass.Archer)]
    public void Keefe_ShouldMakeMasterRogues_Archers(string choice, BaseClass expected)
    {
        var player = CreatePlayer(BaseClass.Rogue);
        player.Click(World.CreateNpc(player.Aisling.MapInstance, "keefe"));
        player.Pick("I want to dedicate myself to the path");
        player.Pick("I have made my decision");
        player.Pick(choice);

        player.Aisling.UserStatSheet.BaseClass.Should().Be(expected);
        player.Aisling.UserStatSheet.Level.Should().Be(1);
    }

    [Test]
    public void TheWoodenBow_ShouldBeSoldInLoures_ForLevel41()
    {
        var archer = CreatePlayer(BaseClass.Archer, 40).Aisling;
        var marlon = World.CreateNpc(archer.MapInstance, "marlon");
        var bow = marlon.ItemsForSale.Should().ContainSingle(item => item.Template.TemplateKey == "woodenBow").Subject;
        bow.Template.Level.Should().Be(41);

        archer.Inventory.TryAddToNextSlot(World.Get<IItemFactory>().Create("woodenBow")).Should().BeTrue();
        Know(archer, "archery");
        archer.Inventory.Single().Script.OnUse(archer);
        archer.Equipment[EquipmentSlot.Weapon].Should().BeNull();
        archer.UserStatSheet.SetLevel(41);
        archer.Inventory.Single().Script.OnUse(archer);
        archer.Equipment[EquipmentSlot.Weapon].Should().NotBeNull();
    }

    [Test]
    [Arguments("arrowShot1")]
    [Arguments("arrowShot2")]
    [Arguments("arrowShot3")]
    public void ArrowShots_ShouldNeedABow_AndHitTheNearestEnemy(string key)
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var far = CreateMonster(archer, Direction.Left, 5);
        var near = CreateMonster(archer, Direction.Left, 4);
        var skill = Know(archer, key);

        Hit(archer, skill, near).Should().Be(0);
        archer.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create("woodenBow"), out _).Should().BeTrue();
        Hit(archer, skill, near).Should().BePositive();
        far.StatSheet.CurrentHp.Should().Be(HP);
    }

    [Test]
    [Arguments("woodenBow", BaseClass.Archer, "archery")]
    [Arguments("holyKronos", BaseClass.Priest, "staff_mastery_priest")]
    [Arguments("magusKronos", BaseClass.Wizard, "staff_mastery_wizard")]
    [Arguments("magicRod", BaseClass.Wizard, "staff_mastery_wizard")]
    [Arguments("holyDiana", BaseClass.Druid, "staff_mastery_druid")]
    public void BowsAndStaves_ShouldNeedTheirSkill(string itemKey, BaseClass path, string skillKey)
    {
        var aisling = CreatePlayer(path).Aisling;
        aisling.Inventory.TryAddToNextSlot(World.Get<IItemFactory>().Create(itemKey)).Should().BeTrue();
        var item = aisling.Inventory.Single();

        item.Script.OnUse(aisling);
        aisling.Equipment[EquipmentSlot.Weapon].Should().BeNull();
        Know(aisling, skillKey);
        item.Script.OnUse(aisling);
        aisling.Equipment[EquipmentSlot.Weapon].Should().NotBeNull();
    }

    [Test]
    [Arguments(BaseClass.Priest, "staff_mastery_priest")]
    [Arguments(BaseClass.Bishop, "staff_mastery_priest")]
    [Arguments(BaseClass.Wizard, "staff_mastery_wizard")]
    [Arguments(BaseClass.Elementalist, "staff_mastery_wizard")]
    [Arguments(BaseClass.Druid, "staff_mastery_druid")]
    public void StaffMastery_ShouldBeTaughtByTheMilethCombatMaster_FromLevel11(BaseClass path, string key)
    {
        TryLearn(CreatePlayer(path, 10), "keallach", key, true).Should().BeFalse();
        TryLearn(CreatePlayer(path, 11), "keallach", key, true).Should().BeTrue();
    }

    [Test]
    public void TrapMastery_ShouldTakeOneLineOffTraps_UntilItIsForgotten()
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        archer.SpellBook.AddObserver(new SpellBookObserver(archer));
        archer.SkillBook.AddObserver(new SkillBookObserver(archer));
        var spells = World.Get<ISpellFactory>();

        foreach (var key in new[] { "lay_bolt_trap", "lay_spring_trap", "star_arrow_1" })
            archer.SpellBook.TryAddToNextSlot(spells.Create(key)).Should().BeTrue();

        Lines().Should().Equal(3, 3, 1);
        var mastery = Know(archer, "trap_mastery");
        Lines().Should().Equal(2, 2, 1);

        archer.SpellBook.TryAddToNextSlot(spells.Create("lay_maiden_trap")).Should().BeTrue();
        archer.SpellBook.TryAddToNextSlot(spells.Create("lay_great_blind_snare")).Should().BeTrue();
        Lines().Should().Equal(2, 2, 1, 2, 0);

        archer.SkillBook.Remove(mastery.Slot).Should().BeTrue();
        Lines().Should().Equal(3, 3, 1, 3, 1);

        return;

        int[] Lines() => archer.SpellBook.OrderBy(spell => spell.Slot).Select(spell => (int)spell.CastLines).ToArray();
    }

    private static void Cast(Creature caster, string key, Creature target)
    {
        caster.StatSheet.SetMp(10_000);
        World.Get<ISpellFactory>().Create(key).Use(new SpellContext(caster, target));
    }

    [Test]
    [Arguments("star_arrow_1")]
    [Arguments("volley")]
    public void Clusters_ShouldOnlyReachTheTilesNextToTheTarget(string key)
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var target = CreateMonster(archer, Direction.Left, 4);
        var beside = CreateMonster(archer, Direction.Left, 5);
        var tooFar = CreateMonster(archer, Direction.Left, 6);

        //a volley can miss, but not twenty times in a row
        for (var i = 0; i < 20; i++)
            Cast(archer, key, target);

        target.StatSheet.CurrentHp.Should().BeLessThan(HP);
        beside.StatSheet.CurrentHp.Should().BeLessThan(HP);
        tooFar.StatSheet.CurrentHp.Should().Be(HP);
    }

    [Test]
    [Arguments("star_arrow_1")]
    [Arguments("frost_arrow_1")]
    [Arguments("blinding_bolt")]
    [Arguments("life_arrow")]
    [Arguments("volley")]
    public void ArrowSpells_ShouldNeedABow_AndCostNothingWithoutOne(string key)
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var other = World.CreatePlayer(archer.MapInstance).Aisling;
        Creature target = key == "life_arrow" ? other : CreateMonster(archer, Direction.Left, 4);
        var spell = World.Get<ISpellFactory>().Create(key);
        archer.SpellBook.TryAddToNextSlot(spell).Should().BeTrue();
        archer.StatSheet.SetMp(1000);

        archer.TryUseSpell(spell, target.Id).Should().BeFalse();
        archer.StatSheet.CurrentMp.Should().Be(1000);
        spell.CanUse().Should().BeTrue();

        archer.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create("dirk"), out _).Should().BeTrue();
        archer.TryUseSpell(spell, target.Id).Should().BeFalse();
        archer.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create("woodenBow"), out _).Should().BeTrue();
        archer.TryUseSpell(spell, target.Id).Should().BeTrue();
        archer.StatSheet.CurrentMp.Should().BeLessThan(1000);
    }

    [Test]
    public void StarArrow_ShouldBeOfTheLightElement()
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var target = CreateMonster(archer, Direction.Left, 4);

        //light is even against fire and strong against dark, whatever the element of the archer is
        foreach (var element in new[] { Element.None, Element.Fire, Element.Water })
        {
            archer.StatSheet.SetOffenseElement(element);
            var fire = Damage(Element.Fire);
            fire.Should().BePositive();
            Damage(Element.Darkness).Should().BeCloseTo((int)(fire * 1.48), 2);
        }

        return;

        int Damage(Element defense)
        {
            target.StatSheet.SetDefenseElement(defense);
            target.StatSheet.SetHp(HP);
            Cast(archer, "star_arrow_1", target);

            return HP - target.StatSheet.CurrentHp;
        }
    }

    [Test]
    public void Volley_ShouldHitBetween0And15Times()
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var target = CreateMonster(archer, Direction.Left, 4);
        var damages = new HashSet<int>();

        for (var i = 0; i < 500; i++)
        {
            target.StatSheet.SetHp(HP);
            Cast(archer, "volley", target);
            damages.Add(HP - target.StatSheet.CurrentHp);
        }

        damages.Should().Contain(0);
        var arrow = damages.Where(damage => damage > 0).Min();
        damages.Max().Should().Be(arrow * 15);
        damages.Should().OnlyContain(damage => damage % arrow == 0);
    }

    [Test]
    public void FrostArrow_ShouldHalveTheSpeed_ForThreeSeconds()
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var target = CreateMonster(archer, Direction.Left, 4, "trainingDummy");
        var interval = target.EffectiveAssailIntervalMs;
        var steps = Steps();

        Cast(archer, "frost_arrow_1", target);
        target.EffectiveAssailIntervalMs.Should().Be(interval * 2);
        Steps().Should().BeInRange(steps * 4 / 10, steps * 6 / 10);

        target.Effects.Update(TimeSpan.FromSeconds(3.1));
        target.Effects.Should().BeEmpty();
        target.EffectiveAssailIntervalMs.Should().Be(interval);
        target.MovementSpeedPct.Should().Be(0);

        return;

        //counts how often the monster may walk in the same time, without letting the effect run out
        int Steps()
        {
            var count = 0;

            for (var i = 0; i < 20_000; i++)
            {
                var before = target.Effects.ToList();
                target.Update(TimeSpan.FromMilliseconds(100));

                if (target.MoveTimer.IntervalElapsed)
                    count++;

                foreach (var effect in before)
                    effect.Remaining = TimeSpan.FromSeconds(3);
            }

            return count;
        }
    }

    [Test]
    public void BlindingBolt_ShouldBlindForSixSeconds()
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var target = CreateMonster(archer, Direction.Left, 4);
        Cast(archer, "blinding_bolt", target);
        target.Effects.Update(TimeSpan.FromSeconds(5));
        target.Effects.Should().ContainSingle();
        target.Effects.Update(TimeSpan.FromSeconds(1.1));
        target.Effects.Should().BeEmpty();
    }

    [Test]
    public void LifeArrow_ShouldReviveADyingPlayer()
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        var dying = World.CreatePlayer(archer.MapInstance).Aisling;
        dying.UserStatSheet.AddBonus(new Attributes { MaximumHp = 1000 });
        dying.Effects.Apply(dying, World.Get<IEffectFactory>().Create("skulled"));
        dying.Effects.Contains("Skulled").Should().BeTrue();

        Cast(archer, "life_arrow", dying);
        dying.Effects.Contains("Skulled").Should().BeFalse();
        dying.IsAlive.Should().BeTrue();
        dying.UserStatSheet.CurrentHp.Should().Be(50);
    }

    [Test]
    [Arguments("lay_needle_trap", 35, null, 0, 4)]
    [Arguments("lay_stiletto_trap", 220, null, 0, 8)]
    [Arguments("lay_coiled_bolt_trap", 500, null, 0, 11)]
    [Arguments("lay_bolt_trap", 1000, null, 0, 11)]
    [Arguments("lay_spring_trap", 1500, null, 0, 11)]
    [Arguments("lay_maiden_trap", 2500, null, 0, 11)]
    [Arguments("lay_greater_blind_snare", 0, "dall", 20)]
    [Arguments("lay_great_blind_snare", 0, "dall", 26)]
    [Arguments("lay_greater_sleep_snare", 0, "pramh", 14)]
    [Arguments("lay_great_sleep_snare", 0, "pramh", 20)]
    [Arguments("lay_greater_poison_snare", 0, "puinsein", 18)]
    [Arguments("lay_great_poison_snare", 0, "mor puinsein", 24)]
    public void Traps_ShouldWork(string key, int damage, string? effect, int seconds, int perDex = 0)
    {
        var archer = CreatePlayer(BaseClass.Archer).Aisling;
        Cast(archer, key, archer);
        var trap = archer.MapInstance.GetDistinctReactorsAtPoint(new Point(archer.X, archer.Y)).Should().ContainSingle().Subject;
        //facing the same way as the player, which would be a hit from behind for an assail
        var target = CreateMonster(archer, Direction.Right, 0);

        trap.OnWalkedOn(target);
        (HP - target.StatSheet.CurrentHp).Should().Be(damage + perDex * archer.StatSheet.EffectiveDex);
        archer.MapInstance.GetDistinctReactorsAtPoint(new Point(archer.X, archer.Y)).Should().BeEmpty();

        if (effect is null)
            return;

        var applied = target.Effects.Should().ContainSingle().Subject;
        applied.Name.Should().BeEquivalentTo(effect);
        applied.Remaining.TotalSeconds.Should().BeApproximately(seconds, 0.1);
    }

    [Test]
    [Arguments("moonSecret", false)]
    [Arguments("woodenBow", false)]
    [Arguments("moonDagger", true)]
    [Arguments(null, true)]
    public void MeleeAssails_ShouldNotWorkWithRangedWeapons(string? weapon, bool works)
    {
        foreach (var key in new[] { "assail", "rogueAssail", "slice" })
        {
            var rogue = CreatePlayer().Aisling;
            var target = CreateMonster(rogue, Direction.Left);

            if (weapon is not null)
                rogue.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create(weapon), out _).Should().BeTrue();

            (Hit(rogue, Know(rogue, key), target) > 0).Should().Be(works, key);
        }
    }

    [Test]
    public void ANewTrap_ShouldReplaceTheOneOnTheTile_WhateverKindAndWhoeverLaidIt()
    {
        var rogue = CreatePlayer(BaseClass.Rogue).Aisling;
        var other = World.CreatePlayer(rogue.MapInstance, 99, BaseClass.Rogue).Aisling;
        other.UserStatSheet.AddBonus(new Attributes { MaximumHp = HP, MaximumMp = 10_000 });
        other.UserStatSheet.SetHp(HP);
        var here = new Point(rogue.X, rogue.Y);

        other.WarpTo(new Point(rogue.X + 1, rogue.Y));
        Cast(other, "lay_needle_trap", other);
        other.WarpTo(here);

        foreach (var (caster, key) in new[]
                 {
                     (rogue, "lay_stiletto_trap"), (rogue, "lay_stiletto_trap"), (rogue, "lay_poison_snare"), (other, "lay_needle_trap")
                 })
        {
            Cast(caster, key, caster);
            var trap = rogue.MapInstance.GetEntitiesAtPoints<ReactorTile>(here).Should().ContainSingle().Subject;
            trap.Should().BeOfType<TemplatedReactorTile>().Subject.Template.TemplateKey.Should().Be(key["lay_".Length..]);
            trap.Owner.Should().Be(caster);
        }

        //without enough mana nothing is laid, so the old trap stays
        rogue.UserStatSheet.SetMp(0);
        World.Get<ISpellFactory>().Create("lay_stiletto_trap").Use(new SpellContext(rogue, rogue));
        rogue.MapInstance.GetEntitiesAtPoints<ReactorTile>(here).Should().ContainSingle().Which.Owner.Should().Be(other);

        //the trap on the next tile is untouched
        rogue.MapInstance.GetEntitiesAtPoints<ReactorTile>(new Point(rogue.X + 1, rogue.Y)).Should().ContainSingle();
    }

    [Test]
    public void ThrowSurigum_ShouldStillWork_NextToAMonsterAndThreeTilesAway()
    {
        foreach (var distance in new[] { 1, 3 })
        {
            var rogue = CreatePlayer(BaseClass.Rogue).Aisling;
            var target = CreateMonster(rogue, Direction.Left, distance);
            rogue.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create("moonSecret"), out _).Should().BeTrue();
            Hit(rogue, Know(rogue, "throw_surigum"), target).Should().BePositive();
        }
    }

    [Test]
    [Arguments("blossomDagger")]
    [Arguments(null)]
    public void KidneyShot_ShouldNeedADaggerOrSecret(string? weapon)
    {
        var assassin = CreatePlayer().Aisling;
        var target = CreateMonster(assassin, Direction.Left);

        if (weapon is not null)
            assassin.Equipment.TryEquip(EquipmentType.Weapon, World.Get<IItemFactory>().Create(weapon), out _).Should().BeTrue();

        (Hit(assassin, Know(assassin, "kidneyShot"), target) > 0).Should().Be(weapon is not null);
    }

    [Test]
    public void GroundStomp_ShouldStunWithinThreeTiles_ForThreeSeconds()
    {
        var champion = CreatePlayer(BaseClass.Champion);
        TryLearn(CreatePlayer(BaseClass.Champion, 70), "colan", "groundStomp", true).Should().BeFalse();
        TryLearn(champion, "colan", "groundStomp", true).Should().BeTrue();

        var near = CreateMonster(champion.Aisling, Direction.Left, 3);
        var far = CreateMonster(champion.Aisling, Direction.Left, 4);
        champion.Aisling.SkillBook.Single().Use(new ActivationContext(champion.Aisling, champion.Aisling));
        near.Effects.Should().ContainSingle();
        far.Effects.Should().BeEmpty();
        near.Effects.Update(TimeSpan.FromSeconds(3.1));
        near.Effects.Should().BeEmpty();
    }

    [Test]
    [Arguments("suomiVillage", 78, 74, "suomiSpecialSkillMaster", "fisk")]
    [Arguments("rucesionVillage", 9, 34, "rucesionSpecialSkillMaster", "baltasar")]
    public void TheTrainersInOtherTowns_ShouldHaveARoom_WithADoorBothWays(string village, int x, int y, string room, string trainer)
    {
        var maps = World.Get<ISimpleCache>();
        var outside = maps.Get<MapInstance>(village);
        var inside = maps.Get<MapInstance>(room);
        outside.GetEntitiesAtPoints<Door>(new Point(x, y)).Should().ContainSingle();

        var entry = Destination(outside, new Point(x, y), room);
        inside.IsWalkable(entry).Should().BeTrue();
        inside.GetEntities<Merchant>().Should().ContainSingle(npc => npc.Template.TemplateKey == trainer);

        var exits = inside.GetEntities<ReactorTile>().ToList();
        exits.Should().HaveCount(2);

        foreach (var exit in exits)
        {
            inside.IsWall(Point.From(exit)).Should().BeFalse();
            var back = Destination(inside, Point.From(exit), village);
            outside.IsWall(back).Should().BeFalse();
            back.ManhattanDistanceFrom(new Point(x, y)).Should().Be(1);
        }

        return;

        static Point Destination(MapInstance map, Point source, string expectedMap)
        {
            map.GetDistinctReactorsAtPoint(source).Should().ContainSingle();
            var town = map.InstanceId.StartsWith("suomi") ? "suomi" : "rucesion";

            var file = Path.Combine(
                QuestWorld.RepositoryRoot,
                "Data",
                "Configuration",
                "MapInstances",
                town,
                map.InstanceId,
                "reactors.json");
            using var json = JsonDocument.Parse(File.ReadAllText(file));

            var destination = json.RootElement
                                  .EnumerateArray()
                                  .Single(reactor => reactor.GetProperty("source").GetString() == $"({source.X}, {source.Y})")
                                  .GetProperty("scriptVars")
                                  .GetProperty("warp")
                                  .GetProperty("destination")
                                  .GetString()!;
            destination.Should().StartWith(expectedMap + ":(");
            var numbers = destination[(expectedMap.Length + 2)..^1].Split(',');

            return new Point(int.Parse(numbers[0]), int.Parse(numbers[1]));
        }
    }
}
