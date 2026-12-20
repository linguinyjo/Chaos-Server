#region
using System.Text.Json.Serialization;
#endregion

namespace Chaos.Schemas.Data;

/// <summary>
///     Represents the serializable schema for the sprites of an item that was dyed by the tailor of a town
/// </summary>
public sealed record ItemDyeSchema
{
    /// <summary>
    ///     The sprite id used to display the dyed item when it is equipped
    /// </summary>
    [JsonRequired]
    public ushort DisplaySprite { get; set; }

    /// <summary>
    ///     The sprite id used to display the dyed item in the inventory
    /// </summary>
    [JsonRequired]
    public ushort PanelSprite { get; set; }
}
