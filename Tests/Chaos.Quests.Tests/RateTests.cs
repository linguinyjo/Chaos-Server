#region
using System.Text;
using Chaos.Geometry;
using Chaos.Models.World;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Servers.Options;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The rates for experience, gold and drops, which count for players from a certain level on
/// </summary>
[NotInParallel]
public sealed class RateTests
{
    private const string MONSTER = "ew11GoblinWarrior";
    private const int KILLS = 12000;
    private const int KILLS_PER_MAP = 200;
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    [Arguments(10, 1)]
    [Arguments(11, 3)]
    [Arguments(30, 3)]
    public void Rates_ShouldCountFromLevel11(int level, int times)
    {
        var normal = Kill(level, KILLS);
        var options = (WorldOptions)WorldOptions.Instance;

        try
        {
            WorldOptions.Instance = options with { RatesFromLevel = 11, ExperienceRate = 3, GoldRate = 3, DropRate = 3 };
            var boosted = Kill(level, KILLS);

            boosted.Experience.Should().Be(normal.Experience * times);
            (boosted.Gold / (double)normal.Gold).Should().BeApproximately(times, times * 0.15);
            (boosted.Items / (double)normal.Items).Should().BeApproximately(times, times * 0.2);

            //what a player gave to the monster comes back once
            var given = Kill(level, 1, 1_000_000).Gold;
            given.Should().BeInRange(1_000_000, 1_010_000);
        } finally
        {
            WorldOptions.Instance = options;
        }
    }

    //a fresh map for every batch, because drops piling up on one map make each kill slower
    private static (long Experience, long Gold, int Items) Kill(int level, int count, int givenGold = 0)
    {
        var batches = Enumerable.Range(0, count)
                                .Chunk(KILLS_PER_MAP)
                                .Select(batch => KillOnOneMap(level, batch.Length, givenGold))
                                .ToList();

        return (batches.Sum(batch => batch.Experience), batches.Sum(batch => batch.Gold), batches.Sum(batch => batch.Items));
    }

    private static (long Experience, long Gold, int Items) KillOnOneMap(int level, int count, int givenGold)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, level).Aisling;
        player.UserStatSheet.AddTnl(int.MaxValue);

        for (var i = 0; i < count; i++)
        {
            var monster = World.Get<IMonsterFactory>().Create(MONSTER, map, new Point(player.X + 1, player.Y));
            map.SimpleAdd(monster);
            monster.Gold += givenGold;
            monster.Contribution.AddContribution(player, 1);
            monster.Script.OnDeath();
        }

        return (player.UserStatSheet.TotalExp, map.GetEntities<Money>().Sum(money => (long)money.Amount), map.GetEntities<GroundItem>().Sum(item => item.Item.Count));
    }
}
