#region
using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Extensions;
using Chaos.Extensions.Geometry;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.FunctionalScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.ApplyDamage;
using Chaos.Scripting.SkillScripts.Abstractions;
#endregion

namespace Chaos.Scripting.SkillScripts;

public class DamageScript : ConfigurableSkillScriptBase,
                            GenericAbilityComponent<Creature>.IAbilityComponentOptions,
                            DamageAbilityComponent.IDamageComponentOptions,
                            AbilityLevellingAbilityComponent.IAbilityLevellingComponentOptions,
                            AssailAccuracyAbilityComponent.IAssailAccuracyComponentOptions,
                            RequireWeaponTypeAbilityComponent.IRequireWeaponTypeComponentOptions,
                            RequireShieldAbilityComponent.IRequireShieldComponentOptions
{
    /// <inheritdoc />
    public DamageScript(Skill subject)
        : base(subject)
    {
        ApplyDamageScript = ApplyAttackDamageScript.Create();
        AbilityTemplateKey = subject.Template.TemplateKey;
        IsSpell = false;
    }

    /// <inheritdoc />
    public override bool CanUse(ActivationContext context)
    {
        if (!base.CanUse(context))
            return false;

        if (RequiresBehind is not true)
            return true;

        var inFront = context.Source.DirectionalOffset(context.Source.Direction);

        //two creatures that look the same way, one behind the other
        if (context.Source.MapInstance
                   .GetEntitiesAtPoints<Creature>(inFront)
                   .Any(target => target.Direction == context.Source.Direction))
            return true;

        context.SourceAisling?.SendOrangeBarMessage("You must be behind your target.");

        return false;
    }

    /// <inheritdoc />
    public override void OnUse(ActivationContext context) =>
        new ComponentExecutor(context).WithOptions(this)
            .ExecuteAndCheck<RequireWeaponTypeAbilityComponent>()
            ?.ExecuteAndCheck<RequireShieldAbilityComponent>()
            ?.ExecuteAndCheck<GenericAbilityComponent<Creature>>()
            ?.Execute<AssailAccuracyAbilityComponent>()
            .Execute<AbilityLevellingAbilityComponent>()
            .Execute<DamageAbilityComponent>();
    
    #region ScriptVars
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

    public IApplyDamageScript ApplyDamageScript { get; init; }

    /// <inheritdoc />
    public int? BaseDamage { get; init; }

    /// <inheritdoc />
    public Stat? DamageStat { get; init; }

    /// <inheritdoc />
    public decimal? DamageStatMultiplier { get; init; }

    /// <inheritdoc />
    public Element? Element { get; init; }

    /// <inheritdoc />
    public decimal? PctHpDamage { get; init; }

    /// <inheritdoc />
    public int? ManaCost { get; init; }

    /// <inheritdoc />
    public decimal PctManaCost { get; init; }

    /// <inheritdoc />
    public bool ShouldNotBreakHide { get; init; }
    
    /// <inheritdoc />
    public decimal? PAtkMultiplier { get; init; }
    
    /// <inheritdoc />
    public bool? UseMatk { get; init; }

    /// <inheritdoc />
    public int? FistBonus { get; init; }

    /// <inheritdoc />
    public bool CanResist { get; init; }
    /// <inheritdoc /> // RequireWeaponType probably a better name for this
    public string? WeaponCategory { get; init; }
    /// <inheritdoc />
    public bool? RequireShield { get; init; }

    /// <summary>
    ///     Whether the skill can only be used from behind the target
    /// </summary>
    public bool? RequiresBehind { get; init; }

    /// <inheritdoc />
    public AbilityLevellingRate? LevelUpRate { get; init; }
    public string? AbilityTemplateKey { get; init; }
    public bool? IsSpell { get; init; }
    #endregion

}