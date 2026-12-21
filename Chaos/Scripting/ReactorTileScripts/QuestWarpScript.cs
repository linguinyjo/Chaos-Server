using Chaos.Collections;
using Chaos.Extensions.Geometry;
using Chaos.Geometry.Abstractions;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.ReactorTileScripts;

/// <summary>
///     Warps players who are at a certain step of a quest, such as into the room where its monster waits. Everyone else can
///     walk over the tile as if it weren't there
/// </summary>
public sealed class QuestWarpScript : ConfigurableReactorTileScriptBase
{
    private readonly QuestService QuestService;
    private readonly ISimpleCache SimpleCache;

    #region ScriptVars
    /// <summary>
    ///     Where to send the player
    /// </summary>
    protected Location Destination { get; init; } = null!;

    /// <summary>
    ///     The template key of the quest
    /// </summary>
    protected string Quest { get; init; } = null!;

    /// <summary>
    ///     The key of the step the player has to be at
    /// </summary>
    protected string Step { get; init; } = null!;
    #endregion

    /// <inheritdoc />
    public QuestWarpScript(ReactorTile subject, QuestService questService, ISimpleCache simpleCache)
        : base(subject)
    {
        QuestService = questService;
        SimpleCache = simpleCache;
    }

    /// <inheritdoc />
    public override void OnWalkedOn(Creature source)
    {
        if (source is Aisling aisling && QuestService.IsAtStep(aisling, Quest, Step))
            aisling.TraverseMap(SimpleCache.Get<MapInstance>(Destination.Map), Destination);
    }
}
