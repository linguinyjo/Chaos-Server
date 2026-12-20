using Chaos.Common.Utilities;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions;
using Chaos.Extensions.Common;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.MonsterScripts.Abstractions;
using Chaos.Scripting.SpellScripts;

namespace Chaos.Scripting.MonsterScripts;

// ReSharper disable once ClassCanBeSealed.Global
public class CastingScript : MonsterScriptBase
{
    private readonly Monster Monster;

    /// <inheritdoc />
    public CastingScript(Monster subject)
        : base(subject)
    {
        Monster = subject;
    }

    /// <inheritdoc />
    public override void Update(TimeSpan delta)
    {
        base.Update(delta);

        if (Target is not { IsAlive: true } || !ShouldUseSpell || !Target.WithinRange(Subject))
            return;

        // Spells.ShuffleInPlace();

        var eligibleSpells = Spells
            .Where(spell =>
                Subject.CanUse(spell, Target, null, out _) && 
                !EffectAlreadyOnTarget(spell, Target) &&
                (IsNonElemental(spell.Template.Name) ||
                 SpellMatchesElement(spell.Template.Name, Monster.StatSheet.OffenseElement))
            )
            .Select(spell => new KeyValuePair<Spell, int>(
                spell, 
                GetSpellWeight(spell.Template.Name, Monster.StatSheet.OffenseElement)))
            .ToList();

        if (eligibleSpells.Count == 0 || eligibleSpells.Sum(x => x.Value) <= 0)
            return;

        var spell = eligibleSpells.PickRandomWeighted();
    
        if (!Subject.TryUseSpell(spell, Target.Id)) 
            return;
        
        Subject.WanderTimer.Reset();
        Subject.MoveTimer.Reset();
        Subject.SkillTimer.Reset();
    }

    /** Assign weights to spells - elemental spells get higher weight */
    private static int GetSpellWeight(string spellName, Element element)
    {
        // Matching elemental spells get highest weight
        if (SpellMatchesElement(spellName, element))
            return 4;
    
        // Non-elemental spells (utility/debuffs) get lower weight
        if (IsNonElemental(spellName))
            return 1;
    
        // Non-matching elemental spells get no weight (won't be selected)
        return 0;
    }

    /** If the spell is an effect and the target already has that effect filter it out */
    private static bool EffectAlreadyOnTarget(Spell spell, Creature target)
    {
        var effect = spell.Script.As<ApplyEffectScript>();
        return effect?.EffectKey is not null && target.Effects.Contains(effect.EffectKey);
    }

    /** Match offensive elemental spells to the monsters offensive element */
    private static bool SpellMatchesElement(string spellName, Element element)
    {
        switch (element)
        {
            case Element.Water:
                return spellName.Contains("sal", StringComparison.OrdinalIgnoreCase);
            case Element.Wind:
                return spellName.Contains("athar", StringComparison.OrdinalIgnoreCase);
            case Element.Earth:
                return spellName.Contains("creag", StringComparison.OrdinalIgnoreCase);
            case Element.Fire:
                return spellName.Contains("srad", StringComparison.OrdinalIgnoreCase);
            default:
                return false;
        }
    }

    private static bool IsNonElemental(string spellName)
    {
        // Check if the spell name doesn't contain any elemental keyword
        return !spellName.Contains("sal", StringComparison.OrdinalIgnoreCase) &&
               !spellName.Contains("athar", StringComparison.OrdinalIgnoreCase) &&
               !spellName.Contains("creag", StringComparison.OrdinalIgnoreCase) &&
               !spellName.Contains("srad", StringComparison.OrdinalIgnoreCase);
    }
}