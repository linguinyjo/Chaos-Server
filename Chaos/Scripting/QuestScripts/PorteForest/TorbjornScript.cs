using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PorteForest;

/// <summary>
///     Once paid in trent roots, Torbjorn tells players what he knows about Porte Forest whenever they ask
/// </summary>
public class TorbjornScript(Dialog subject, QuestService questService) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (PorteForestProgress.HasPaidTorbjorn(questService, source))
            Subject.AddOption("Ask about Porte Forest", "torbjorn_porte_information");
    }
}
