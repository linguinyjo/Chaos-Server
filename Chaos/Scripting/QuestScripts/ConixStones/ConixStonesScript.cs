using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;

namespace Chaos.Scripting.QuestScripts.ConixStones;

/// <summary>
///     Phailin gives experience for every conix stone a player brings her, as often as they like, from level 21 to 40
/// </summary>
public class ConixStonesScript(Dialog subject) : DialogScriptBase(subject)
{
    public const int EXP_PER_STONE = 5000;
    public const int MAX_LEVEL = 40;
    public const int MIN_LEVEL = 21;
    private const string HAND_IN = "grimlock_i_have_some_here";

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (source.StatSheet.Level is < MIN_LEVEL or > MAX_LEVEL)
            return;

        if (Subject.Template.TemplateKey != HAND_IN)
        {
            Subject.AddOption("I have some here", HAND_IN);

            return;
        }

        var count = source.Inventory.CountOfByTemplateKey("conixStone");

        if (count <= 0)
        {
            Subject.Reply(source, "You return to me empty handed?", "close");

            return;
        }

        source.Inventory.RemoveQuantityByTemplateKey("conixStone", count);
        source.GiveExperience(count * EXP_PER_STONE);
        Subject.Reply(source, "Ah yes, these will do just fine. I can feel them raidating with power.", "grimlock_alliance_completed");
    }
}
