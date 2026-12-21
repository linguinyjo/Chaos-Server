using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.QuestScripts.PorteForest;

namespace Chaos.Scripting.DialogScripts.suomiScripts;

public class GoranScript(Dialog subject) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (PorteForestQuestHelper.IsQuestAvailable(source))
            Subject.AddOption("Porte Forest", "goran_porte_forest_quest_initial");
    }
}
