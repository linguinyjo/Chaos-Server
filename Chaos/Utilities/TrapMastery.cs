#region
using Chaos.Extensions.Common;
using Chaos.Models.Panel;
using Chaos.Models.World;
#endregion

namespace Chaos.Utilities;

/// <summary>
///     Archers who know Trap Mastery need one line less for every trap
/// </summary>
public static class TrapMastery
{
    public const string SKILL_KEY = "trap_mastery";

    /// <summary>
    ///     Gives the spell the number of lines this player needs for it, if it is a trap
    /// </summary>
    public static void SetLines(Aisling aisling, Spell spell)
    {
        if (!IsTrap(spell))
            return;

        var reduction = aisling.SkillBook.ContainsByTemplateKey(SKILL_KEY) ? 1 : 0;
        spell.CastLines = (byte)Math.Max(0, spell.Template.CastLines - reduction);
    }

    /// <summary>
    ///     Does the same for every trap in the spell book, after the player learned or forgot a skill
    /// </summary>
    public static void OnSkillChanged(Aisling aisling, Skill skill)
    {
        if (!skill.Template.TemplateKey.EqualsI(SKILL_KEY))
            return;

        foreach (var spell in aisling.SpellBook.Where(IsTrap).ToList())
            aisling.SpellBook.Update(spell.Slot, trap => SetLines(aisling, trap));
    }

    private static bool IsTrap(Spell spell) => spell.Template.ScriptKeys.Contains("layReactorTile");
}
