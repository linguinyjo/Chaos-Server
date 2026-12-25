#region
using Chaos.Models.World;
using Chaos.Schemas.Templates;
#endregion

namespace Chaos.Services.Quests;

/// <summary>
///     Derive from this for the rare quest that needs custom code, and put the name of the class (without "QuestHook" at the
///     end) in the "script" property of the quest file. Dependencies can be injected through the constructor
/// </summary>
/// <remarks>
///     One instance is shared by all players, so don't store anything about a player in here
/// </remarks>
public abstract class QuestHook
{
    /// <summary>
    ///     An additional requirement for being offered the quest
    /// </summary>
    public virtual bool CanStart(Aisling player) => true;

    /// <summary>
    ///     Called after a player completed the quest and received its rewards
    /// </summary>
    public virtual void OnCompleted(Aisling player) { }

    /// <summary>
    ///     Called after a player started the quest
    /// </summary>
    public virtual void OnStarted(Aisling player) { }

    /// <summary>
    ///     Called after a player completed a step and received its rewards
    /// </summary>
    public virtual void OnStepCompleted(Aisling player, QuestStepSchema step) { }
}
