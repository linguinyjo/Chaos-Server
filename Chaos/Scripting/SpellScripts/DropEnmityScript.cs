#region
using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.SpellScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
#endregion

namespace Chaos.Scripting.SpellScripts;

/// <summary>
///     Makes the monsters in range forget the caster. Their anger at everyone else stays
/// </summary>
public class DropEnmityScript(Spell subject, IEffectFactory effectFactory) : ConfigurableSpellScriptBase(subject), GenericAbilityComponent<Creature>.IAbilityComponentOptions
{
    /// <inheritdoc />
    public override void OnUse(SpellContext context)
    {
        var vars = new ComponentVars();
        vars.SetOptions(this);

        if (!new GenericAbilityComponent<Creature>().Execute(context, vars))
            return;

        if (CasterAnimation is not null)
            context.Source.Animate(CasterAnimation, context.Source.Id);

        foreach (var monster in vars.GetTargets<Monster>())
            monster.ResetAggro(context.Source);

        if (!string.IsNullOrEmpty(CasterEffectKey))
            context.Source.Effects.Apply(context.Source, effectFactory.Create(CasterEffectKey), this);
    }

    #region ScriptVars
    /// <summary>
    ///     Shown on the caster, even if there is no monster in range
    /// </summary>
    public Animation? CasterAnimation { get; init; }

    /// <summary>
    ///     An effect the caster gets, such as hide
    /// </summary>
    public string? CasterEffectKey { get; init; }

    /// <inheritdoc />
    public bool ShouldNotBreakHide { get; init; }

    /// <inheritdoc />
    public AoeShape Shape { get; init; }

    /// <inheritdoc />
    public bool SingleTarget { get; init; }

    /// <inheritdoc />
    public int? ExclusionRange { get; init; }

    /// <inheritdoc />
    public TargetFilter Filter { get; init; }

    /// <inheritdoc />
    public int Range { get; init; }

    /// <inheritdoc />
    public bool MustHaveTargets { get; init; }

    /// <inheritdoc />
    public byte? Sound { get; init; }

    /// <inheritdoc />
    public BodyAnimation BodyAnimation { get; init; }

    /// <inheritdoc />
    public bool? ScaleBodyAnimationSpeedByAttackSpeed { get; init; }

    /// <inheritdoc />
    public ushort? AnimationSpeed { get; init; }

    /// <inheritdoc />
    public Animation? Animation { get; init; }

    /// <inheritdoc />
    public bool AnimatePoints { get; init; }

    /// <inheritdoc />
    public int? ManaCost { get; init; }

    /// <inheritdoc />
    public decimal PctManaCost { get; init; }

    /// <inheritdoc />
    public bool CanResist { get; init; }
    #endregion
}
