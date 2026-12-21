using System.Runtime.CompilerServices;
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
/// <remarks>
///     One spacebar press fires every assail the player has, but to the player it's one attack with one animation. So
///     the first assail rolls against each monster and the rest of that press reuse the same result: all of them hit
///     that monster, or none do. The client sends each assail separately, a moment apart, so a roll is reused for a
///     short time rather than per press. Assails fire about once a second, so the next press always rolls again.
/// </remarks>
public struct AssailAccuracyAbilityComponent : IComponent
{
    /// <summary>
    ///     How long one roll is shared between assails
    /// </summary>
    public static readonly TimeSpan SharedRollWindow = TimeSpan.FromMilliseconds(300);

    private static readonly ConditionalWeakTable<Aisling, Dictionary<uint, (long RolledAt, bool Hit)>> Rolls = new();

    /// <inheritdoc />
    public void Execute(ActivationContext context, ComponentVars vars)
    {
        var options = vars.GetOptions<IAssailAccuracyComponentOptions>();

        if (context.SourceAisling is not { } aisling || options.AbilityTemplateKey is not { } templateKey || options.IsSpell == true)
            return;

        if (!aisling.SkillBook.TryGetObjectByTemplateKey(templateKey, out var skill) || !skill.Template.IsAssail)
            return;

        vars.RemoveTargetsIf<Creature>(target => !SharedRollToHit(aisling, target));
    }

    /// <summary>
    ///     Reuses this player's roll against the target if one was made a moment ago, otherwise rolls again
    /// </summary>
    private static bool SharedRollToHit(Aisling aisling, Creature target)
    {
        var rolls = Rolls.GetOrCreateValue(aisling);
        var now = Environment.TickCount64;
        var window = (long)SharedRollWindow.TotalMilliseconds;

        lock (rolls)
        {
            //forget old rolls, so monsters that died or moved away don't pile up
            foreach (var id in rolls.Where(kvp => now - kvp.Value.RolledAt > window).Select(kvp => kvp.Key).ToList())
                rolls.Remove(id);

            if (rolls.TryGetValue(target.Id, out var recent))
                return recent.Hit;

            var hit = RollToHit(aisling, target);
            rolls[target.Id] = (now, hit);

            return hit;
        }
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
