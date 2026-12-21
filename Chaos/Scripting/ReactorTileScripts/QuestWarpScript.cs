using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Geometry;
using Chaos.Geometry.Abstractions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.ReactorTileScripts;

/// <summary>
///     Warps players who are at a certain step of a quest, such as into the room where its monster waits. Everyone else is
///     shown BlockedText, or can walk over the tile as if it weren't there
/// </summary>
public sealed class QuestWarpScript : ConfigurableReactorTileScriptBase
{
    private readonly IDialogFactory DialogFactory;
    private readonly QuestService QuestService;
    private readonly ISimpleCache SimpleCache;

    #region ScriptVars
    /// <summary>
    ///     Defaults to null, meaning nothing is shown
    ///     <br />
    ///     If specified, shown in a dialog window to players who aren't let through
    /// </summary>
    protected string? BlockedText { get; init; }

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
    public QuestWarpScript(
        ReactorTile subject,
        QuestService questService,
        ISimpleCache simpleCache,
        IDialogFactory dialogFactory)
        : base(subject)
    {
        DialogFactory = dialogFactory;
        QuestService = questService;
        SimpleCache = simpleCache;
    }

    /// <inheritdoc />
    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling)
            return;

        if (QuestService.IsAtStep(aisling, Quest, Step))
            aisling.TraverseMap(SimpleCache.Get<MapInstance>(Destination.Map), Destination);
        else if (BlockedText is not null)
            new Dialog(
                aisling,
                DialogFactory,
                ChaosDialogType.Normal,
                BlockedText)
            {
                NextDialogKey = "close"
            }.Display(aisling);
    }
}
