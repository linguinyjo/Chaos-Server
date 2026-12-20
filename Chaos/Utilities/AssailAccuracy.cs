namespace Chaos.Utilities;

/// <summary>
///     Works out how likely a player's basic attack (assail) is to hit
/// </summary>
/// <remarks>
///     Accuracy is the player's level + Dex + Hit. The monster's level decides how much accuracy is needed: each level
///     from 1 to 41 counts 1.5, each level from 42 to 71 counts 1.75, and each level above 71 counts 2 (a placeholder until
///     the game above 71 is designed). Meeting the need gives 90% to hit, and every point above or below it is worth 1%.
///     There is no floor, so a badly under-prepared player can miss every swing.
/// </remarks>
public static class AssailAccuracy
{
    private const decimal BASE_CHANCE = 90m;

    private static readonly (int UpToLevel, decimal PerLevel)[] Bands =
    [
        (41, 1.5m),
        (71, 1.75m),
        (int.MaxValue, 2m)
    ];

    /// <summary>
    ///     The accuracy needed to hit a monster of this level 90% of the time
    /// </summary>
    public static decimal AccuracyNeeded(int monsterLevel)
    {
        var needed = 0m;
        var previous = 0;

        foreach ((var upToLevel, var perLevel) in Bands)
        {
            if (monsterLevel <= previous)
                break;

            needed += (Math.Min(monsterLevel, upToLevel) - previous) * perLevel;
            previous = upToLevel;
        }

        return needed;
    }

    /// <summary>
    ///     The player's accuracy: level + Dex + Hit
    /// </summary>
    public static int Accuracy(int level, int dex, int hit) => level + dex + hit;

    /// <summary>
    ///     The chance to hit, from 0 to 100
    /// </summary>
    public static decimal HitChance(int level, int dex, int hit, int monsterLevel)
        => Math.Clamp(BASE_CHANCE + Accuracy(level, dex, hit) - AccuracyNeeded(monsterLevel), 0m, 100m);
}
