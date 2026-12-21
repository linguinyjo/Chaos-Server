namespace Chaos.Utilities;

/// <summary>
///     Works out how likely a player's basic attack (assail) is to hit
/// </summary>
/// <remarks>
///     Accuracy is the player's level + Dex + 2 × Hit, where the level counts only up to the monster's level: being below
///     a monster costs 1% per level, but out-levelling it adds nothing. The monster's level decides how much accuracy is needed: each level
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
    ///     How much one point of Hit counts, in points of Dex
    /// </summary>
    public const int HIT_WORTH_IN_DEX = 2;

    /// <summary>
    ///     The player's accuracy against a monster: level (up to the monster's level) + Dex + 2 × Hit
    /// </summary>
    public static int Accuracy(int level, int dex, int hit, int monsterLevel)
        => Math.Min(level, monsterLevel) + dex + hit * HIT_WORTH_IN_DEX;

    /// <summary>
    ///     The chance to hit, from 0 to 100
    /// </summary>
    public static decimal HitChance(int level, int dex, int hit, int monsterLevel)
        => Math.Clamp(BASE_CHANCE + Accuracy(level, dex, hit, monsterLevel) - AccuracyNeeded(monsterLevel), 0m, 100m);
}
