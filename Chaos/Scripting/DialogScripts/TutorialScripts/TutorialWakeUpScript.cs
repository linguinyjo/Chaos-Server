#region
using Chaos.Collections;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts.TutorialScripts;

/// <summary>
///     Ends the tutorial when the player picks the first option: gives them some gold to start with, once, and lets them wake
///     up in the inn of Mileth. Whoever finished every lesson gets a reward too
/// </summary>
public class TutorialWakeUpScript : ConfigurableDialogScriptBase
{
    private const string LEFT_TAG = "tutorial.left";
    private readonly IItemFactory ItemFactory;
    private readonly QuestService Quests;
    private readonly ISimpleCache SimpleCache;

    #region ScriptVars
    protected Location Destination { get; init; } = null!;
    protected int Gold { get; init; }

    /// <summary>
    ///     The quests that have to be completed for the reward
    /// </summary>
    protected ICollection<string> Lessons { get; init; } = [];

    protected string Reward { get; init; } = null!;
    protected int RewardCount { get; init; }
    #endregion

    /// <inheritdoc />
    public TutorialWakeUpScript(
        Dialog subject,
        ISimpleCache simpleCache,
        IItemFactory itemFactory,
        QuestService quests)
        : base(subject)
    {
        SimpleCache = simpleCache;
        ItemFactory = itemFactory;
        Quests = quests;
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex != 1)
            return;

        if (source.Trackers.Tags.TryAdd(LEFT_TAG, bool.TrueString))
        {
            source.TryGiveGold(Gold);

            if (Lessons.All(lesson => Quests.HasCompleted(source, lesson)))
                for (var i = 0; i < RewardCount; i++)
                    source.GiveItemOrSendToBank(ItemFactory.Create(Reward));
        }

        source.TraverseMap(SimpleCache.Get<MapInstance>(Destination.Map), Destination);
    }
}
