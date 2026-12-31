#region
using System.Text;
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.EffectScripts.SongEffects;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     A player can have one offensive, one defensive and one utility song. A new one replaces the old one of its type
/// </summary>
[NotInParallel]
public sealed class BardSongTests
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

    private static Aisling CreateBard(MapInstance? map = null)
    {
        var bard = World.CreatePlayer(map ?? World.CreateMap(), 99, BaseClass.Bard).Aisling;
        bard.UserStatSheet.AddBonus(new Attributes { MaximumMp = 100_000, MaximumHp = 1000 });
        bard.UserStatSheet.SetMp(100_000);
        bard.UserStatSheet.SetHp(1000);
        Equip(bard, "woodenHarp");

        return bard;
    }

    private static void Equip(Aisling bard, string weapon)
    {
        bard.UserStatSheet.SetMaxWeight(200);
        bard.Equip(EquipmentType.Weapon, World.Get<IItemFactory>().Create(weapon));
    }

    private static void Sing(Aisling bard, string song)
        => bard.TryUseSpell(World.Get<ISpellFactory>().Create(song)).Should().BeTrue();

    //a song from someone else in the group
    private static void Hear(Aisling aisling, string effectKey)
        => aisling.Effects.Apply(aisling, World.Get<IEffectFactory>().Create(effectKey));

    private static IEnumerable<string> SongsOn(Aisling aisling) => aisling.Effects.Select(effect => effect.Name.ToLower());

    [Test]
    public void AnOffensiveSong_ShouldReplaceTheLastOne()
    {
        var bard = CreateBard();
        var sheet = bard.UserStatSheet;
        (var physical, var magic, var speed) = (sheet.EffectivePhysicalAttack, sheet.EffectiveMagicAttack, sheet.EffectiveAttackSpeedPct);

        Sing(bard, "oran_neart");
        SongsOn(bard).Should().Equal("oran neart");
        sheet.EffectivePhysicalAttack.Should().Be(physical + 15);

        Sing(bard, "oran_draoidheil");
        SongsOn(bard).Should().Equal("oran draoidheil");
        sheet.EffectivePhysicalAttack.Should().Be(physical);
        sheet.EffectiveMagicAttack.Should().Be(magic + 20);

        Sing(bard, "oran_luth_1");
        SongsOn(bard).Should().Equal("oran luth 1");
        sheet.EffectiveMagicAttack.Should().Be(magic);
        sheet.EffectiveAttackSpeedPct.Should().Be(speed + 10);

        bard.Effects.Terminate("oran luth 1");
        sheet.EffectiveAttackSpeedPct.Should().Be(speed);
    }

    [Test]
    public void OneSongOfEachType_ShouldWorkTogether_AndLeaveHealingSongsAlone()
    {
        var bard = CreateBard();

        foreach (var song in (string[])["OranBeatha1", "OranLuth1", "OranDionach1", "SongOfWind"])
            Hear(bard, song);

        SongsOn(bard).Should().BeEquivalentTo("oran beatha 1", "oran luth 1", "oran dionach 1", "song of wind");
        bard.Sprite.Should().NotBe(0);

        bard.UserStatSheet.DamageReductionMod.Should().Be(20);
        Hear(bard, "OranDionach2");
        SongsOn(bard).Should().BeEquivalentTo("oran beatha 1", "oran luth 1", "oran dionach 2", "song of wind");
        bard.UserStatSheet.DamageReductionMod.Should().Be(30);

        bard.Effects.Terminate("song of wind");
        bard.Sprite.Should().Be(0);
    }

    [Test]
    public void HitRateAndRegenSongs_ShouldFollowTheSameRule()
    {
        var bard = CreateBard();
        var sheet = bard.UserStatSheet;
        (var hit, var regen) = (sheet.HitMod, sheet.RegenMod);
        Hear(bard, "SongOfWind");
        Hear(bard, "OranNeart");

        Sing(bard, "oran_cruinn");
        Sing(bard, "oran_slan");

        SongsOn(bard).Should().BeEquivalentTo("oran cruinn", "oran slan");
        sheet.HitMod.Should().Be(hit + 3);
        sheet.RegenMod.Should().Be(regen + 5);

        Hear(bard, "SongOfWind");
        SongsOn(bard).Should().BeEquivalentTo("oran cruinn", "song of wind");
        sheet.RegenMod.Should().Be(regen);
    }

    [Test]
    public void TheSameSong_ShouldStartAgain_WithoutAddingUp()
    {
        var bard = CreateBard();
        var physical = bard.UserStatSheet.EffectivePhysicalAttack;

        Sing(bard, "oran_neart");
        bard.Effects.Update(TimeSpan.FromSeconds(100));
        Sing(bard, "oran_neart");

        bard.Effects.Single().Remaining.Should().Be(TimeSpan.FromMinutes(2));
        bard.UserStatSheet.EffectivePhysicalAttack.Should().Be(physical + 15);
    }

    [Test]
    public void EverySong_ShouldHaveThreeLines_AndNeedAnInstrument()
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "Templates", "Spells", "songs");

        var songs = Directory.GetFiles(folder, "*.json")
                             .Select(path => World.Get<ISpellFactory>().Create(Path.GetFileNameWithoutExtension(path)))
                             .ToList();

        songs.Should().HaveCount(15);
        var bard = CreateBard();

        foreach (var song in songs)
        {
            song.CastLines.Should().Be(3);
            song.Template.SpellCategory.Should().Be(SpellCategory.Song);
            bard.Script.CanUseSpell(song).Should().BeTrue();
        }

        //neither empty hands nor a staff will do
        bard.UnEquip(EquipmentSlot.Weapon);
        songs.Should().OnlyContain(song => !bard.Script.CanUseSpell(song));
        Equip(bard, "magicRod");
        songs.Should().OnlyContain(song => !bard.Script.CanUseSpell(song));

        //other spells don't need one
        bard.Script.CanUseSpell(World.Get<ISpellFactory>().Create("beag_ioc")).Should().BeTrue();
    }

    [Test]
    [Arguments("rosewoodHarp", 41, 70)]
    [Arguments("ironwoodHarp", 71, 100)]
    public void Mioas_ShouldSellBetterInstruments_ToBards(string harpKey, int level, int magicAttack)
    {
        var player = World.CreatePlayer(World.CreateMap(), level, BaseClass.Bard);
        var bard = player.Aisling;

        //worn items only give their stats after this, as when logging in
        bard.BeginObserving();
        bard.UserStatSheet.SetMaxWeight(200);
        bard.UserStatSheet.AddBonus(new Attributes { MaximumHp = 1000 });
        bard.UserStatSheet.SetHp(1000);
        player.Click(World.CreateNpc(bard.MapInstance, "mioas"));
        player.Pick("Buy an instrument");

        bard.ActiveDialog
            .Get()!
            .Items
            .Should()
            .Contain(details => details.Item.Template.TemplateKey.Equals(harpKey, StringComparison.OrdinalIgnoreCase));

        //nobody can play it without Instrumental
        player.Give(harpKey);
        bard.Inventory.Single().Script.OnUse(bard);
        bard.HasInstrumentEquipped().Should().BeFalse();
        bard.SkillBook.TryAddToNextSlot(World.Get<ISkillFactory>().Create("instrumental")).Should().BeTrue();

        //too low a level can't wear it
        var harp = bard.Inventory.Single();
        var before = bard.UserStatSheet.EffectiveMagicAttack;
        bard.UserStatSheet.SetLevel(level - 1);
        harp.Script.OnUse(bard);
        bard.HasInstrumentEquipped().Should().BeFalse();

        bard.UserStatSheet.SetLevel(level);
        harp.Script.OnUse(bard);
        bard.HasInstrumentEquipped().Should().BeTrue();
        bard.UserStatSheet.EffectiveMagicAttack.Should().Be(before + magicAttack);

        //only Bards are offered instruments
        var priest = World.CreatePlayer(World.CreateMap(), level, BaseClass.Priest);
        priest.Click(World.CreateNpc(priest.Aisling.MapInstance, "mioas"));
        priest.LastDialog.Should().NotContain("instrument>");
    }

    //a heal every 2 seconds for 12 seconds, the first one at once
    [Test]
    [Arguments("oran_beatha_1", 27, 1.35, 0.9)]
    [Arguments("oran_beatha_2", 90, 1.8, 1.8)]
    public void TheHealSongs_ShouldHealMoreWithTraining(string songKey, int baseHeal, double perWis, double perMagicAttack)
    {
        foreach ((var level, var bonus) in new[] { (0, 1m), (50, 1.25m), (100, 1.5m) })
        {
            var bard = CreateBard();
            var sheet = bard.UserStatSheet;
            sheet.AddBonus(new Attributes { MaximumHp = 100_000, Wis = 40, MagicAttack = 60 });
            sheet.SetHp(1);
            var song = World.Get<ISpellFactory>().Create(songKey);
            song.Level = (byte)level;
            bard.SpellBook.TryAddToNextSlot(song).Should().BeTrue();

            //the level raises the part from wisdom and magic attack too
            var heal = Convert.ToInt32((baseHeal + Convert.ToInt32((decimal)perWis * sheet.EffectiveWis) + Convert.ToInt32((decimal)perMagicAttack * sheet.EffectiveMagicAttack)) * bonus);

            bard.TryUseSpell(song).Should().BeTrue();

            for (var i = 0; i < 20; i++)
                bard.Effects.Update(TimeSpan.FromSeconds(1));

            sheet.CurrentHp.Should().Be(1 + 7 * heal);
        }
    }

    [Test]
    public void ASecondBard_ShouldReplaceTheFirstBardsSong()
    {
        var map = World.CreateMap();
        (var first, var second) = (CreateBard(map), CreateBard(map));
        var physical = first.UserStatSheet.EffectivePhysicalAttack;
        Sing(first, "oran_neart");

        first.Effects.Apply(second, World.Get<IEffectFactory>().Create("OranDraoidheil"));

        SongsOn(first).Should().Equal("oran draoidheil");
        first.UserStatSheet.EffectivePhysicalAttack.Should().Be(physical);
    }

    [Test]
    public void SongOfWindAndSpiritOfWolf_ShouldNotBothApply()
    {
        var bard = CreateBard();
        Hear(bard, "spiritOfWolfBuff");
        Hear(bard, "SongOfWind");

        SongsOn(bard).Should().Equal("spirit of wolf");
    }

    [Test]
    public void SongOfWind_ShouldEndWhenThePlayerCasts()
    {
        var bard = CreateBard();
        Sing(bard, "song_of_wind");
        bard.Sprite.Should().NotBe(0);

        Sing(bard, "oran_neart");

        SongsOn(bard).Should().Equal("oran neart");
        bard.Sprite.Should().Be(0);
    }

    [Test]
    [Arguments("OranLuth1", SongType.Offensive)]
    [Arguments("OranLuth2", SongType.Offensive)]
    [Arguments("OranNeart", SongType.Offensive)]
    [Arguments("OranDraoidheil", SongType.Offensive)]
    [Arguments("OranCruinn", SongType.Offensive)]
    [Arguments("OranDionach1", SongType.Defensive)]
    [Arguments("OranDionach2", SongType.Defensive)]
    [Arguments("SongOfWind", SongType.Utility)]
    [Arguments("OranSlan", SongType.Utility)]
    public void EverySongBuff_ShouldHaveItsType(string effectKey, SongType type)
        => World.Get<IEffectFactory>()
                .Create(effectKey)
                .Should()
                .BeAssignableTo<SongEffectBase>()
                .Which
                .SongType
                .Should()
                .Be(type);
}
