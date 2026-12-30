#region
using Chaos.Collections;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;
using Chaos.Utilities;
#endregion

namespace Chaos.Scripting.DialogScripts.TutorialScripts;

/// <summary>
///     Ends the tutorial when the player picks the first option: lets them wake up in the inn of Mileth. Whoever
///     finished every lesson gets some gold and a reward, once. Whoever left early still learns what the lessons teach
/// </summary>
public class TutorialWakeUpScript : ConfigurableDialogScriptBase
{
    private const string LEFT_TAG = "tutorial.left";
    private readonly IItemFactory ItemFactory;
    private readonly QuestService Quests;
    private readonly ISimpleCache SimpleCache;
    private readonly ISkillFactory SkillFactory;
    private readonly ISpellFactory SpellFactory;

    #region ScriptVars
    protected Location Destination { get; init; } = null!;
    protected int Gold { get; init; }

    /// <summary>
    ///     The quests that have to be completed for the reward
    /// </summary>
    protected ICollection<string> Lessons { get; init; } = [];

    protected string Reward { get; init; } = null!;
    protected int RewardCount { get; init; }

    /// <summary>
    ///     Shown instead of the text of the dialog, as long as a lesson is missing
    /// </summary>
    protected string UnfinishedText { get; init; } = null!;

    /// <summary>
    ///     What the lessons teach, for whoever leaves without it
    /// </summary>
    protected ICollection<string> Skills { get; init; } = [];

    protected ICollection<string> Spells { get; init; } = [];
    #endregion

    /// <inheritdoc />
    public TutorialWakeUpScript(
        Dialog subject,
        ISimpleCache simpleCache,
        IItemFactory itemFactory,
        ISkillFactory skillFactory,
        ISpellFactory spellFactory,
        QuestService quests)
        : base(subject)
    {
        SimpleCache = simpleCache;
        ItemFactory = itemFactory;
        SkillFactory = skillFactory;
        SpellFactory = spellFactory;
        Quests = quests;
    }

    private bool HasFinished(Aisling source) => Lessons.All(lesson => Quests.HasCompleted(source, lesson));

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!HasFinished(source))
            Subject.ReplaceText(UnfinishedText);
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex != 1)
            return;

        foreach (var key in Skills.Where(key => !source.SkillBook.ContainsByTemplateKey(key)))
            ComplexActionHelper.LearnSkill(source, SkillFactory.Create(key));

        foreach (var key in Spells.Where(key => !source.SpellBook.ContainsByTemplateKey(key)))
            ComplexActionHelper.LearnSpell(source, SpellFactory.Create(key), null);

        if (source.Trackers.Tags.TryAdd(LEFT_TAG, bool.TrueString) && HasFinished(source))
        {
            source.TryGiveGold(Gold);

            for (var i = 0; i < RewardCount; i++)
                source.GiveItemOrSendToBank(ItemFactory.Create(Reward));
        }

        source.TraverseMap(SimpleCache.Get<MapInstance>(Destination.Map), Destination);
    }
}
