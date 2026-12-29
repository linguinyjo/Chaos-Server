using Chaos.Models.World;

namespace Chaos.Scripting.SpellScripts.WaystoneScripts;

/// <param name="Name">
///     What the teleport menu calls it
/// </param>
/// <param name="Location">
///     Where travellers arrive, next to the stone
/// </param>
public sealed record WaystoneInfo(string Name, Location Location);

public static class WaystoneData
{
    /// <summary>
    ///     Every waystone that can be travelled to
    /// </summary>
    private static readonly Dictionary<Waystone, WaystoneInfo> WaystoneDetails = new()
    {
        { Waystone.CthonicRemains, new WaystoneInfo("Cthonic Remains 15", new Location("cthonicRemains15", 62, 8)) }
    };

    public static WaystoneInfo GetWaystoneInfo(Waystone waystone) => WaystoneDetails[waystone];

    /// <summary>
    ///     The waystones the player has studied, and can travel to
    /// </summary>
    public static IReadOnlyList<Waystone> GetStudied(Aisling aisling)
        => aisling.Trackers.Flags.TryGetFlag<Waystone>(out var studied)
            ? WaystoneDetails.Keys
                             .Where(waystone => studied.HasFlag(waystone))
                             .ToList()
            : [];
}

[Flags]
public enum Waystone
{
    None = 0,

    //no longer in the game, but some characters studied them, and can't be loaded without the names
    MilethWaystone = 1 << 0,
    PietWaystone = 1 << 1,

    CthonicRemains = 1 << 2
}
