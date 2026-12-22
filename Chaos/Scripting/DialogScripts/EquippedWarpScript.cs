using Chaos.Collections;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.DialogScripts;

/// <summary>
///     Warps a player who is wearing one of the listed items, such as a pirate bandanna to board the pirate ship. Anyone
///     else is shown the dialog's own text instead
/// </summary>
public class EquippedWarpScript : ConfigurableDialogScriptBase
{
    private readonly ISimpleCache SimpleCache;

    #region ScriptVars
    /// <summary>
    ///     Where to send the player
    /// </summary>
    protected Location Destination { get; init; } = null!;

    /// <summary>
    ///     The template keys of the items, any one of which lets the player through when worn
    /// </summary>
    protected List<string> ItemTemplateKeys { get; init; } = [];
    #endregion

    /// <inheritdoc />
    public EquippedWarpScript(Dialog subject, ISimpleCache simpleCache)
        : base(subject)
        => SimpleCache = simpleCache;

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!ItemTemplateKeys.Any(source.Equipment.ContainsByTemplateKey))
            return;

        Subject.Close(source);
        source.TraverseMap(SimpleCache.Get<MapInstance>(Destination.Map), Destination);
    }
}
