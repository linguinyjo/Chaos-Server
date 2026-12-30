#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts.EastWoodlandsScripts;

/// <summary>
///     Coibhi only teaches Druids. Everyone else just hears about the order
/// </summary>
public class CoibhiScript(Dialog subject) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!source.HasClass(BaseClass.Druid))
            return;

        Subject.Type = ChaosDialogType.Menu;
        Subject.AddOption("Learn Spell", "generic_learnspell_initial");
        Subject.AddOption("Forget Spell", "generic_forgetspell_initial");
        Subject.AddOption("Learn Skill", "generic_learnskill_initial");
        Subject.AddOption("Forget Skill", "generic_forgetskill_initial");
        Subject.AddOption("Tell me about the Druids", "coibhi_2");
    }
}
