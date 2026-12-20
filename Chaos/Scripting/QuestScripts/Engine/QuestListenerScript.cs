#region
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.MerchantScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.QuestScripts.Engine;

/// <summary>
///     Attached automatically to npcs that wait for a player to say something for a quest
/// </summary>
public sealed class QuestListenerScript(Merchant subject, QuestService questService) : MerchantScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnPublicMessage(Creature source, string message)
    {
        if (source is Aisling aisling)
            questService.OnSpoken(aisling, Subject, message);
    }
}
