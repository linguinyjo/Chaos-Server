#region
using Chaos.Collections;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Storage.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts.TutorialScripts;

/// <summary>
///     Ends the tutorial when the player picks the first option: gives them some gold to start with, once, and lets them wake
///     up in the inn of Mileth
/// </summary>
public class TutorialWakeUpScript : ConfigurableDialogScriptBase
{
    private const string LEFT_TAG = "tutorial.left";
    private readonly ISimpleCache SimpleCache;

    #region ScriptVars
    protected Location Destination { get; init; } = null!;
    protected int Gold { get; init; }
    #endregion

    /// <inheritdoc />
    public TutorialWakeUpScript(Dialog subject, ISimpleCache simpleCache)
        : base(subject)
        => SimpleCache = simpleCache;

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex != 1)
            return;

        if (source.Trackers.Tags.TryAdd(LEFT_TAG, bool.TrueString))
            source.TryGiveGold(Gold);

        source.TraverseMap(SimpleCache.Get<MapInstance>(Destination.Map), Destination);
    }
}
