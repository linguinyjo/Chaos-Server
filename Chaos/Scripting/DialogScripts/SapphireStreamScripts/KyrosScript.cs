#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts.SapphireStreamScripts;

/// <summary>
///     Kyros only teaches Disciples
/// </summary>
public class KyrosScript(Dialog subject) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!source.HasClass(BaseClass.Disciple))
            return;

        Subject.InsertOption(0, "Learn Skill", "generic_learnskill_initial");
        Subject.InsertOption(1, "Forget Skill", "generic_forgetskill_initial");
        Subject.InsertOption(2, "Learn Spell", "generic_learnspell_initial");
        Subject.InsertOption(3, "Forget Spell", "generic_forgetspell_initial");
    }
}
