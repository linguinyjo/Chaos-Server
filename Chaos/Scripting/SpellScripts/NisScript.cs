#region
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Scripting.SpellScripts.Abstractions;
using Chaos.Services.Quests;
using Chaos.Time;
#endregion

namespace Chaos.Scripting.SpellScripts;

/// <summary>
///     Tells the caster what time it is in Temuair. It is the first spell a new player learns
/// </summary>
public sealed class NisScript(Spell subject, QuestService questService) : SpellScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnUse(SpellContext context)
    {
        if (context.SourceAisling is not { } aisling)
            return;

        aisling.SendActiveMessage(GameTime.Now.ToString("y, MMM d, h tt"));

        questService.CompleteStep(aisling, "tutorialMagic", "castNis");
    }
}
