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
