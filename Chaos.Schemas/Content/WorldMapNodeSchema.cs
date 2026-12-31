using System.Text.Json.Serialization;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry;

namespace Chaos.Schemas.Content;

/// <summary>
///     Represents the serializable schema of a world map node
/// </summary>
public sealed record WorldMapNodeSchema
{
    /// <summary>
    ///     Defaults to empty, meaning any class. If specified, only exactly these classes can use this node. An advanced
    ///     class is not let in by its base class, so a node for "Monk" is closed to Druids unless "Druid" is listed too
    /// </summary>
    public List<BaseClass> Classes { get; set; } = [];

    /// <summary>
    ///     What someone of another class is told when they click this node
    /// </summary>
    public string? RefusalMessage { get; set; }

    /// <summary>
    ///     The location this node leads to when clicked
    /// </summary>
    [JsonRequired]
    public Location Destination { get; set; } = null!;

    /// <summary>
    ///     A unique id specific to this node
    /// </summary>
    [JsonRequired]
    public string NodeKey { get; set; } = null!;

    /// <summary>
    ///     The point on the screen this node will be rendered at
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public Point ScreenPosition { get; set; }

    /// <summary>
    ///     The text displayed next to this node
    /// </summary>
    [JsonRequired]
    public string Text { get; set; } = null!;
}