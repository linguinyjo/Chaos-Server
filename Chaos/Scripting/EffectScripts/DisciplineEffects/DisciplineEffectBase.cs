#region
using Chaos.Extensions.Common;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.EffectScripts.Abstractions;
#endregion

namespace Chaos.Scripting.EffectScripts.DisciplineEffects;

/// <summary>
///     A buff of the Disciple that stays on until it is switched off. Switching one on ends the one that was active
/// </summary>
public abstract class DisciplineEffectBase : EffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromDays(100);

    /// <inheritdoc />
    public override bool ShouldApply(Creature source, Creature target)
    {
        var disciplines = target.Effects
                                .Where(effect => effect is DisciplineEffectBase)
                                .ToList();

        var conflictingEffect = target.Effects
                                      .Except(disciplines)
                                      .FirstOrDefault(effect => effect.Name.EqualsI(Name) || (effect.Icon == Icon));

        if (conflictingEffect is not null)
        {
            (source as Aisling)?.SendActiveMessage($"Target is already affected by {conflictingEffect.Name}.");

            return false;
        }

        foreach (var discipline in disciplines)
            target.Effects.Terminate(discipline.Name);

        return true;
    }
}
