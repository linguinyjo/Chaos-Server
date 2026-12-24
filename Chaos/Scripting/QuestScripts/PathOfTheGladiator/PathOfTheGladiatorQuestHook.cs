using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.ClassChangeScripts;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheGladiator;

/// <summary>
///     Handing Colan's letter to Aoife turns a warrior into a Gladiator
/// </summary>
public sealed class PathOfTheGladiatorQuestHook : QuestHook
{
    /// <inheritdoc />
    public override bool CanStart(Aisling player) => ClassAdvancement.CanAdvanceTo(player, BaseClass.Gladiator);

    /// <inheritdoc />
    public override void OnCompleted(Aisling player)
    {
        if (ClassAdvancement.CanAdvanceTo(player, BaseClass.Gladiator))
            ClassAdvancement.Perform(player, BaseClass.Gladiator);
    }
}
