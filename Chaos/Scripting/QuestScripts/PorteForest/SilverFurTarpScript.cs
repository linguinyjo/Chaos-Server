using System.Text.RegularExpressions;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.MerchantScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PorteForest;

/// <summary>
///     Bertil makes Silver Fur Tarps for players in the deep wood of Porte Forest who say "tarp" near her
/// </summary>
public sealed partial class SilverFurTarpScript(Merchant subject, QuestService questService, IDialogFactory dialogFactory)
    : MerchantScriptBase(subject)
{
    [GeneratedRegex("tarp", RegexOptions.IgnoreCase)]
    private static partial Regex TarpRegex();

    /// <inheritdoc />
    public override void OnPublicMessage(Creature source, string message)
    {
        if (source is not Aisling aisling || !TarpRegex().IsMatch(message) || !PorteForestProgress.IsInTheDeepWood(questService, aisling))
            return;

        new Dialog(
            Subject,
            dialogFactory,
            ChaosDialogType.Normal,
            "So you're interested in one of my special Tarps are you?")
        {
            NextDialogKey = "bertil_porte_tarp_a"
        }.Display(aisling);
    }
}
