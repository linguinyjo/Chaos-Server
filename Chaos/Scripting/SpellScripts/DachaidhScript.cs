using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Scripting.DialogScripts;
using Chaos.Scripting.SpellScripts.Abstractions;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.SpellScripts;

/// <summary>
///     Sends the caster to their home, the inn they chose with <see cref="SetHomeScript" />
/// </summary>
public class DachaidhScript(Spell subject, ISimpleCache simpleCache) : ConfigurableSpellScriptBase(subject)
{
    public const string HOME_TAG = "home";

    #region ScriptVars
    public int ManaCost { get; init; }
    #endregion

    /// <inheritdoc />
    public override void OnUse(SpellContext context)
    {
        if (context.SourceAisling is not { } aisling)
            return;

        if (!aisling.Trackers.Tags.TryGetValue(HOME_TAG, out var home) || !Location.TryParse(home, out var destination))
        {
            aisling.SendActiveMessage("You have no home yet. Ask the keeper of an inn.");

            return;
        }

        if (aisling.MapInstance.InstanceId.EqualsI(destination.Map))
        {
            aisling.SendActiveMessage("You are already home.");

            return;
        }

        if (!aisling.StatSheet.TrySubtractMp(ManaCost))
        {
            aisling.SendActiveMessage("You do not have enough mana.");

            return;
        }

        aisling.Client.SendAttributes(StatUpdateType.Vitality);
        aisling.Client.SendSound(47, false);
        aisling.TraverseMap(simpleCache.Get<MapInstance>(destination.Map), destination);
    }
}
