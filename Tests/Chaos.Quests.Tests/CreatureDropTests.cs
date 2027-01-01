#region
using Chaos.Geometry;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The parts that creatures leave behind, and who buys them
/// </summary>
[NotInParallel]
public sealed class CreatureDropTests
{
    private static QuestWorld World = null!;

    [Test]
    [Arguments("hmNikuru", "primitiveSpear 0.005, ironRubyGauntlet 0.002")]
    [Arguments("hmNagetier", "lightDagger 0.005, ironRubyGauntlet 0.002")]
    [Arguments("hmLich", "paddedGauntlet 0.003, silkBoots 0.003")]
    [Arguments("nagetierdieter1", "longSword 0.003, sunDagger 0.003, ironRubyGauntlet 0.002")]
    [Arguments("nagetierdieter5", "longSword 0.003, sunDagger 0.003, ironRubyGauntlet 0.002")]
    [Arguments("qualgeist10", "magusDiana 0.003, holyDiana 0.003, paddedGauntlet 0.003, silkBoots 0.003, ironSapphireGauntlet 0.002")]
    [Arguments("mummy10", "stilla 0.002, royalSilverRing 0.002, spikedGreaves 0.003, silkBoots 0.003, wolfClaw 0.005")]
    [Arguments("boneCollector9", "longSword 0.003, hybrasylEarrings 0.003, mythrilEarrings 0.003, ironSapphireGauntlet 0.002")]
    [Arguments("scarletbeetle1", "ironSapphireGauntlet 0.002")]
    [Arguments("karl3Octopus", "saffianBoots 0.005, ironHeartstoneGauntlet 0.002, wolfClaw 0.002")]
    [Arguments("karl4Gog", "ironShield 0.003, saffianBoots 0.005, ironHeartstoneGauntlet 0.002")]
    [Arguments("ew14GoblinWarrior", GOBLIN_GEAR)]
    [Arguments("ew16GoblinGuard", GOBLIN_GEAR)]
    [Arguments("ew18Hobgoblin", "woodenClub 0.005, " + GOBLIN_GEAR)]
    [Arguments("ew20Shrieker", "ironBracer 0.005, cordovanBoots 0.005")]
    [Arguments("ew20Wisp", "")]
    [Arguments("ew20Faerie", "")]
    public void Creatures_ShouldDropEquipment(string monsterKey, string expected)
    {
        var monster = World.Get<IMonsterFactory>()
                           .Create(monsterKey, World.CreateMap(), new Point(5, 5));
        var items = World.Get<IItemFactory>();

        monster.Template
               .LootTables
               .SelectMany(table => table.LootDrops)
               .Where(drop => items.Create(drop.ItemTemplateKey).Template.EquipmentType is not null)
               .Select(drop => $"{drop.ItemTemplateKey} {drop.DropChance:0.###}".ToLowerInvariant())
               .Should()
               .BeEquivalentTo(expected.ToLowerInvariant().Split(", ", StringSplitOptions.RemoveEmptyEntries));
    }

    [Test]
    public void EveryMonsterFromLevel45_ShouldDropCircle3Scrolls()
    {
        var monsters = World.Get<Chaos.Storage.Abstractions.ISimpleCache<Chaos.Models.Templates.MonsterTemplate>>();
        monsters.ForceLoad();
        var checkedMonsters = 0;

        foreach (var monster in monsters)
        {
            decimal? expected = monster.StatSheet.Level switch
            {
                >= 67 => 0.01m,
                >= 62 => 0.009m,
                >= 56 => 0.008m,
                >= 45 => 0.007m,
                _     => null
            };

            var drops = monster.LootTables.SelectMany(table => table.LootDrops).ToList();

            foreach (var scroll in new[] { "enchantArmorScroll3rd", "enchantWeaponScroll3rd" })
                drops.Where(drop => drop.ItemTemplateKey.Equals(scroll, StringComparison.OrdinalIgnoreCase))
                     .Select(drop => (decimal)drop.DropChance)
                     .Should()
                     .Equal(expected is null ? [] : [expected.Value], $"{monster.TemplateKey} {scroll}");

            if (expected is not null)
                checkedMonsters++;
        }

        checkedMonsters.Should().BeGreaterThan(100);
    }

    private const string GOBLIN_GEAR =
        "ironShield 0.003, goblinHelmet 0.002, ironGauntlet 0.005, ironBracer 0.005, cordovanBoots 0.005, ironEmeraldGauntlet 0.002";

    [Before(Class)]
    public static void CreateWorld() => World = new QuestWorld();

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    [Arguments("pd2Anemone", "anemoneAntenna", 10)]
    [Arguments("pd7Brawlfish", "brawlfishScale", 8)]
    [Arguments("karl1Kraken", "krakensTentacle", 8)]
    [Arguments("karl1Kraken", "krakensFlank", 5)]
    [Arguments("karl1Glupe", "goo", 10)]
    [Arguments("karl1Turtle", "turtleShell", 15)]
    [Arguments("karl2Turtle", "turtleShell", 15)]
    [Arguments("karl2Crab", "crabClaw", 8)]
    [Arguments("karl2Crab", "crabShell", 5)]
    [Arguments("karl3Octopus", "liver", 8)]
    [Arguments("karl4Octopus", "liver", 8)]
    [Arguments("karl3Slug", "liver", 5)]
    [Arguments("karl3Spore", "sporeSac", 10)]
    [Arguments("karl4Gog", "gogsMaw", 10)]
    [Arguments("karl4Gog", "liver", 10)]
    [Arguments("dcWestFiendPupa1", "fiendPupasSkull", 10)]
    [Arguments("dcWestGhast6", "ghastsSkull", 8)]
    [Arguments("dcEastGhast1", "ghastsSkull", 8)]
    [Arguments("dcEastGargoyle1", "gargoylesSkull", 5)]
    [Arguments("dcNorthGargoyle6", "gargoylesSkull", 5)]
    [Arguments("dcNorthGargoyleFiend1", "gargoyleFiendsSkull", 10)]
    [Arguments("hmZombiPeasant", "zombisFlesh", 10)]
    [Arguments("hmWalkingZombie", "zombisBone", 10)]
    [Arguments("hmGreenWidow", "spidersSilk", 30)]
    [Arguments("hmNikuru", "nikurusArm", 10)]
    [Arguments("hmBlackCat", "catsTail", 10)]
    [Arguments("hmUnseelieWisp", "darkFlame", 10)]
    [Arguments("hmLich", "phylactery", 30)]
    [Arguments("hmQualgeist", "qualgeistsHead", 30)]
    [Arguments("qualgeist2", "qualgeistsHead", 30)]
    [Arguments("mummy6", "mummysBandage", 15)]
    [Arguments("boneCollector9", "boneCollectorsBones", 10)]
    [Arguments("scarletbeetle1", "scarletBeetlesAntenna", 10)]
    [Arguments("giantMantis", "mantisEye", 25)]
    [Arguments("ew14GoblinWarrior", "goblinSkull", 10)]
    [Arguments("ew15GoblinGuard", "goblinSkull", 10)]
    [Arguments("ew18Hobgoblin", "hobgoblinSkull", 5)]
    [Arguments("ew20Shrieker", "mushroom", 1)]
    [Arguments("ew20Faerie", "faeriesWing", 6)]
    public void Creatures_ShouldDropTheirParts_AndDarShouldBuyThem(string monsterKey, string itemKey, int percent)
    {
        const int KILLS = 20_000;
        var map = World.CreateMap();

        var monster = World.Get<IMonsterFactory>()
                           .Create(monsterKey, map, new Point(5, 5));

        Enumerable.Range(0, KILLS)
                  .SelectMany(_ => monster.LootTable!.GenerateLoot())
                  .Count(item => item.Template.TemplateKey == itemKey)
                  .Should()
                  .BeCloseTo(KILLS * percent / 100, KILLS * 2 / 100);

        World.CreateNpc(map, "dar")
             .Template
             .ItemsToBuy
             .Should()
             .Contain(itemKey);
    }

    //gold = 26 x difficulty^0.2545 x area bonus, the difficulty being the one from the experience formula. The floppies were set by hand
    [Test]
    [Arguments("whiteFloppy", 10, 20)]
    [Arguments("greenFloppy", 125, 290)]
    [Arguments("crypt9Mimic", 270, 500)]
    [Arguments("hmNagetier", 450, 850)]
    [Arguments("nagetierdieter3", 650, 1200)]
    [Arguments("oiPirateBrute", 1200, 2250)]
    public void GoldHoarders_ShouldCarryGold_ForTheirDifficulty(string monsterKey, int minimum, int maximum)
    {
        var map = World.CreateMap();
        var factory = World.Get<IMonsterFactory>();

        var gold = Enumerable.Range(0, 500)
                             .Select(_ => factory.Create(monsterKey, map, new Point(5, 5)).Gold)
                             .ToList();

        gold.Should().OnlyContain(amount => (amount >= minimum) && (amount <= maximum));
        gold.Distinct().Count().Should().BeGreaterThan(5);
    }
}
