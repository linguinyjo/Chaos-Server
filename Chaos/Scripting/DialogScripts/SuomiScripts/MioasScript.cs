#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts.SuomiScripts;

/// <summary>
///     Mioas only teaches songs and Instrumental, and sells instruments to Bards
/// </summary>
public class MioasScript(Dialog subject) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!source.HasClass(BaseClass.Bard))
            return;

        Subject.InsertOption(0, "Learn a song", "generic_learnspell_initial");
        Subject.InsertOption(1, "Forget a song", "generic_forgetspell_initial");
        Subject.InsertOption(2, "Learn a skill", "generic_learnskill_initial");
        Subject.InsertOption(3, "Forget a skill", "generic_forgetskill_initial");
        Subject.InsertOption(4, "Buy an instrument", "generic_buyshop_initial");
    }
}
