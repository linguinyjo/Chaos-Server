using Chaos.Collections;
using Chaos.Common.Utilities;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.World;
using Chaos.Services.Other;
using Chaos.Storage.Abstractions;

namespace Chaos.Models.WorldMap;

public sealed record WorldMapNode
{
    private static readonly KeyMapper<ushort> KeyMapper = new WorldMapNodeKeyMapper();
    private readonly ISimpleCache SimpleCache;
    public IReadOnlyCollection<BaseClass> Classes { get; init; } = [];
    public Location Destination { get; init; }
    public string NodeKey { get; init; }
    public string? RefusalMessage { get; init; }
    public Point ScreenPosition { get; init; }
    public string Text { get; init; }
    public ushort UniqueId { get; init; }

    public WorldMapNode(
        ISimpleCache simpleCache,
        string nodeKey,
        Location destination,
        Point screenPosition,
        string text)
    {
        SimpleCache = simpleCache;
        Destination = destination;
        NodeKey = nodeKey;
        UniqueId = KeyMapper.GetId(nodeKey);
        ScreenPosition = screenPosition;
        Text = text;
    }

    /// <summary>
    ///     Whether or not this aisling's class can use this node. Diacht can go anywhere
    /// </summary>
    public bool IsOpenTo(Aisling aisling)
        => (Classes.Count == 0)
           || (aisling.UserStatSheet.BaseClass == BaseClass.Diacht)
           || Classes.Contains(aisling.UserStatSheet.BaseClass);

    public void OnClick(Aisling aisling)
    {
        if (!IsOpenTo(aisling))
        {
            //they are on no map right now, so show them the world map again to choose another place
            if (aisling.ActiveObject.TryGet<Collections.WorldMap>() is { } worldMap)
                aisling.Client.SendWorldMap(worldMap);

            aisling.SendOrangeBarMessage(RefusalMessage ?? "Your class may not enter this area.");

            return;
        }

        var destinationMap = SimpleCache.Get<MapInstance>(Destination.Map);
        aisling.TraverseMap(destinationMap, Destination, fromWolrdMap: true);

        aisling.ActiveObject.Set(null);
    }
}