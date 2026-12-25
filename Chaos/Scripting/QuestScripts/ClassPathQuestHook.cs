using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.ClassChangeScripts;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts;

/// <summary>
///     A quest that turns a player who mastered their base class into one of its two advanced classes when it is completed.
///     Players can change their mind by starting the quest of the other class, which gives up this one
/// </summary>
public abstract class ClassPathQuestHook(QuestService questService, BaseClass advancedClass, string otherPath) : QuestHook
{
    /// <inheritdoc />
    public override bool CanStart(Aisling player) => ClassAdvancement.CanAdvanceTo(player, advancedClass);

    /// <inheritdoc />
    public override void OnStarted(Aisling player) => questService.Abandon(player, otherPath);

    /// <inheritdoc />
    public override void OnCompleted(Aisling player)
    {
        if (ClassAdvancement.CanAdvanceTo(player, advancedClass))
            ClassAdvancement.Perform(player, advancedClass);
    }
}
