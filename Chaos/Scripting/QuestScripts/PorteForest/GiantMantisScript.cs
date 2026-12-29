using Chaos.Collections;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.MonsterScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.QuestScripts.PorteForest;

/// <summary>
///     Calls guardians of the forest to the summit as the mantis is hurt
/// </summary>
public class GiantMantisScript : MonsterScriptBase
{
    private static readonly (int, int)[] Coordinates = [(9, 9), (4, 10), (6, 16), (14, 11), (14, 16)];
    private readonly Monster Monster;
    private readonly IMonsterFactory MonsterFactory;
    private readonly ISimpleCache SimpleCache;
    private bool _triggered15Percent = false;
    private bool _triggered33Percent;
    private bool _triggered66Percent;

    /// <inheritdoc />
    public GiantMantisScript(Monster subject, IMonsterFactory monsterFactory, ISimpleCache simpleCache)
        : base(subject)
    {
        Monster = subject;
        MonsterFactory = monsterFactory;
        SimpleCache = simpleCache;
    }

    /// <inheritdoc />
    public override void OnAttacked(Creature source, int damage, int? aggroOverride)
    {
        var healthPercentage = (float)Subject.StatSheet.CurrentHp / Subject.StatSheet.MaximumHp * 100;

        // Check 66% threshold
        if (!_triggered66Percent && healthPercentage <= 66)
        {
            var mapInstance = SimpleCache.Get<MapInstance>("porteForestPeak");
            var points = GenerateSpawnPoints(2);
            foreach (var point in points)
            {
                var monster = MonsterFactory.Create("guardianOfPorteForest", mapInstance, point);
                mapInstance.AddEntity(monster, point);
                monster.Script.OnSpawn();
            }

            _triggered66Percent = true;
        }

        // Check 33% threshold
        if (!_triggered33Percent && healthPercentage <= 33)
        {
            var mapInstance = SimpleCache.Get<MapInstance>("porteForestPeak");
            var points = GenerateSpawnPoints(4);
            foreach (var point in points)
            {
                var monster = MonsterFactory.Create("guardianOfPorteForest", mapInstance, point);
                mapInstance.AddEntity(monster, point);
                monster.Script.OnSpawn();
            }

            _triggered33Percent = true;
        }

        // Check 15% threshold
        if (!_triggered15Percent && healthPercentage <= 15)
        {
            var mapInstance = SimpleCache.Get<MapInstance>("porteForestPeak");
            var points = GenerateSpawnPoints(5);
            foreach (var point in points)
            {
                var monster = MonsterFactory.Create("guardianOfPorteForest", mapInstance, point);
                mapInstance.AddEntity(monster, point);
                monster.Script.OnSpawn();
            }

            _triggered15Percent = true;
        }
    }

    private static List<Point> GenerateSpawnPoints(int count)
    {
        var random = new Random();
        var selectedPoints = new List<Point>();

        if (count > Coordinates.Length)
        {
            throw new ArgumentException("Requested count exceeds the number of available coordinates.");
        }

        var usedIndices = new HashSet<int>();
        while (selectedPoints.Count < count)
        {
            var index = random.Next(Coordinates.Length);
            if (usedIndices.Contains(index)) continue;
            selectedPoints.Add(Coordinates[index]);
            usedIndices.Add(index);
        }

        return selectedPoints;
    }

    /// <summary>
    ///     The guardians die with the mantis. Progress and the way out are steps of Data/Configuration/Quests/porteForest
    /// </summary>
    public override void OnDeath()
    {
        foreach (var monster in Monster.MapInstance.GetEntities<Monster>().ToList())
            Monster.MapInstance.RemoveEntity(monster);
    }
}