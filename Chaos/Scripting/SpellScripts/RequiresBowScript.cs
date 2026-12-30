using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Scripting.SpellScripts.Abstractions;

namespace Chaos.Scripting.SpellScripts;

/// <summary>
///     Added to the spells that shoot an arrow: they can only be cast with a bow in hand, and cost nothing without one
/// </summary>
public sealed class RequiresBowScript(Spell subject) : SpellScriptBase(subject)
{
    /// <inheritdoc />
    public override bool CanUse(SpellContext context)
    {
        if (context.SourceAisling is not { } aisling || aisling.Equipment[EquipmentSlot.Weapon]?.Template.Category.EqualsI("Bow") is true)
            return true;

        aisling.SendOrangeBarMessage("You need a bow to do that");

        return false;
    }
}
