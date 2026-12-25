using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;

namespace Chaos.Scripting.QuestScripts.ConixStones;

/// <summary>
///     Offers the conix stone trade to players up to level 40
/// </summary>
public class PhailinScript(Dialog subject) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (source.StatSheet.Level <= ConixStonesScript.MAX_LEVEL)
            Subject.AddOption("Conix stones", "grimlock_conix_stones_1");
    }
}
