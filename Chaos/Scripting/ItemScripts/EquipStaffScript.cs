using Chaos.DarkAges.Definitions;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.ItemScripts.Abstractions;

namespace Chaos.Scripting.ItemScripts;

public class EquipStaffScript : ConfigurableItemScriptBase
{
    /// <inheritdoc />
    public EquipStaffScript(Item subject)
        : base(subject)
    {
    }


    #region ScriptVars

    public SpellCategory? SpellCategory { get; init; }

    /// <summary>
    ///     The staff can't bring a spell below this number of lines
    /// </summary>
    public int? MinLines { get; init; }

    #endregion

    /// <inheritdoc />
    public override void OnEquipped(Aisling aisling)
    {
        foreach (var spell in aisling.SpellBook)
            if (spell.Template.SpellCategory == SpellCategory)
            {
                aisling.SpellBook.Update(spell.Slot,
                    lSpell => lSpell.ReduceCastLines(1, MinLines ?? 0));
            }
    }

    /// <inheritdoc />
    public override void OnUnEquipped(Aisling aisling)
    {
        foreach (var spell in aisling.SpellBook)
            if (spell.Template.SpellCategory == SpellCategory)
            {
                aisling.SpellBook.Update(spell.Slot, lSpell => lSpell.CastLines = lSpell.Template.CastLines);
            }
    }
}