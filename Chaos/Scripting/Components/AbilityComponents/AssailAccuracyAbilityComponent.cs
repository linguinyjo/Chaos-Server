using Chaos.Common.Utilities;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;
using Chaos.Utilities;

namespace Chaos.Scripting.Components.AbilityComponents;

/// <summary>
///     Rolls whether a player's assail hits each target, and removes the targets it misses.
///     Runs before levelling and damage, so a swing that misses everything does no damage and doesn't level the skill
/// </summary>
public struct AssailAccuracyAbilityComponent : IComponent
{
    /// <inheritdoc />
    public void Execute(ActivationContext context, ComponentVars vars)
    {
        var options = vars.GetOptions<IAssailAccuracyComponentOptions>();

        if (context.SourceAisling is not { } aisling || options.AbilityTemplateKey is not { } templateKey || options.IsSpell == true)
            return;

        if (!aisling.SkillBook.TryGetObjectByTemplateKey(templateKey, out var skill) || !skill.Template.IsAssail)
            return;

        vars.RemoveTargetsIf<Creature>(target => !RollToHit(aisling, target));
    }

    /// <summary>
    ///     Rolls whether the assail hits, from the player's level, Dex and Hit against the target's level
    /// </summary>
    private static bool RollToHit(Aisling aisling, Creature target)
    {
        var chance = AssailAccuracy.HitChance(
            aisling.StatSheet.Level,
            aisling.StatSheet.EffectiveDex,
            aisling.StatSheet.EffectiveHit,
            target.StatSheet.Level);

        return DecimalRandomizer.RollChance(chance / 100m);
    }

    public interface IAssailAccuracyComponentOptions
    {
        string? AbilityTemplateKey { get; init; }
        bool? IsSpell { get; init; }
    }
}
