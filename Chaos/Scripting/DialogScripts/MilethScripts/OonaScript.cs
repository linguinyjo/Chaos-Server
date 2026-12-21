using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.DialogScripts.MilethScripts;

/// <summary>
///     Tells players on their way to Goran how to reach Suomi. The quest itself is Data/Configuration/Quests/aJourneyToSuomi.json
/// </summary>
public class OonaScript(Dialog subject, QuestService questService) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (questService.IsAtStep(source, "aJourneyToSuomi", "fetchShipment"))
            Subject.AddOption("How do I get to Suomi?", "oona_how_to_get_to_suomi");
    }
}
