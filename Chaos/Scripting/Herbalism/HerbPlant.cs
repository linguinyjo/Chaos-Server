namespace Chaos.Scripting.Herbalism;

/// <summary>
///     A plant that a remedy can be made from
/// </summary>
/// <param name="Key">
///     What a tile calls this plant in its script vars
/// </param>
/// <param name="Ingredient">
///     The template key of the item that is used up with every attempt
/// </param>
/// <param name="Remedy">
///     The template key of the remedy
/// </param>
/// <param name="SuccessChance">
///     The chance out of 100 that an attempt works, for someone who just learned Herbal Lore and is alone
/// </param>
/// <param name="Description">
///     What a player sees when they step up to the plant
/// </param>
public sealed record HerbPlant(
    string Key,
    string Ingredient,
    string Remedy,
    int SuccessChance,
    string Description)
{
    public static IReadOnlyList<HerbPlant> All { get; } =
    [
        new("ancusa", "rawWax", "ancusaCeir", 50, "Long yellow ancusa hangs over the wall. Its sap keeps fire away, if it is set in wax."),
        new("betony", "wine", "betonyDeum", 50, "White betony grows here. Steeped in wine, it hardens the skin like armor."),
        new("fifleaf", "wine", "fifleafDeum", 50, "Fifleaf grows here between the grass. Steeped in wine, it closes wounds."),
        new("hemloch", "wine", "hemlochDeum", 50, "A bush of hemloch grows here. Steeped in wine, it brings the drinker to the edge of death."),
        new("hydele", "wine", "hydeleDeum", 30, "Deep red hydele blooms here. Steeped in wine, it heals any wound, but the petals spoil easily."),
        new("personaca", "wine", "personacaDeum", 50, "Broad leaves of personaca grow here. Steeped in wine, they drive out poison.")
    ];

    public static HerbPlant Get(string key)
        => All.FirstOrDefault(plant => plant.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
           ?? throw new KeyNotFoundException($"There is no herbalism plant called \"{key}\"");
}
