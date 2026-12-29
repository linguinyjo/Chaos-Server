using Chaos.Collections;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.ReactorTileScripts;

public class ShowWorldMapScript : ConfigurableReactorTileScriptBase
{
    //the original game plays this track while the world map is open
    private const byte WORLD_MAP_MUSIC = 15;
    private readonly ISimpleCache SimpleCache;

    #region ScriptVars
    protected string WorldMapKey { get; init; } = null!;
    #endregion

    /// <inheritdoc />
    public ShowWorldMapScript(ReactorTile subject, ISimpleCache simpleCache)
        : base(subject)
        => SimpleCache = simpleCache;

    /// <inheritdoc />
    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling)
            return;

        var worldMap = SimpleCache.Get<WorldMap>(WorldMapKey);

        //if we cant set the active object, return
        if (!aisling.ActiveObject.SetIfNull(worldMap))
            return;

        aisling.MapInstance.RemoveEntity(source);
        aisling.Client.SendWorldMap(worldMap);

        if (aisling.Client.CurrentMusic != WORLD_MAP_MUSIC)
            aisling.Client.SendSound(WORLD_MAP_MUSIC, true);
    }
}