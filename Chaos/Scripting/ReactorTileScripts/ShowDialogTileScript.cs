using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;

namespace Chaos.Scripting.ReactorTileScripts;

/// <summary>
///     Shows a dialog to a player who walks onto the tile, such as the raft out to the pirate ship asking if they want to
///     board
/// </summary>
public sealed class ShowDialogTileScript : ConfigurableReactorTileScriptBase
{
    private readonly IDialogFactory DialogFactory;

    #region ScriptVars
    /// <summary>
    ///     The template key of the dialog to show
    /// </summary>
    protected string DialogKey { get; init; } = null!;

    /// <summary>
    ///     Defaults to null, meaning the dialog is shown every time
    ///     <br />
    ///     If specified, each player sees the dialog only once. Tiles with the same tag share this
    /// </summary>
    protected string? OnceTag { get; init; }
    #endregion

    /// <inheritdoc />
    public ShowDialogTileScript(ReactorTile subject, IDialogFactory dialogFactory)
        : base(subject)
        => DialogFactory = dialogFactory;

    /// <inheritdoc />
    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling)
            return;

        if (OnceTag is not null && !aisling.Trackers.Tags.TryAdd(OnceTag, bool.TrueString))
            return;

        DialogFactory.Create(DialogKey, aisling)
                     .Display(aisling);
    }
}
