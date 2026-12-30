using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.DialogScripts.MilethScripts;

/// <summary>
///     Advises players who finished their training. The training itself is Data/Configuration/Quests/trainingQuest.json
/// </summary>
public class VorlofScript(Dialog subject, QuestService questService) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!questService.HasCompleted(source, "trainingQuest"))
            return;

        var isPeasant = source.UserStatSheet.BaseClass is BaseClass.Peasant;
        Subject.AddOption("What should I do now?", isPeasant ? "vorlof_help_for_peasant" : "vorlof_help_for_first_circle_a");
        Subject.AddOption("Tell me about the elements again", "vorlof_elements_a");
    }
}
