using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.ApplyDamage;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.DebuffEffects;

/// <summary>
///     The roots of Druids do the same as a blind, and also hurt the target every 3 seconds. Better ones last longer, as
///     long as the blinds do. They all have the same icon, so a target can only have one of them at a time.
///     RestrictionBehavior does the holding
/// </summary>
public abstract class RootEffectBase : ContinuousAnimationEffectBase,
                                       DamageAbilityComponent.IDamageComponentOptions,
                                       GetTargetsAbilityComponent<Creature>.IGetTargetsComponentOptions
{
    private const byte SOUND = 104;

    /// <inheritdoc />
    protected override Animation Animation { get; } = new()
    {
        AnimationSpeed = 100,
        TargetAnimation = 106
    };

    /// <inheritdoc />
    protected override IIntervalTimer AnimationInterval { get; } = new IntervalTimer(TimeSpan.FromSeconds(3));

    /// <inheritdoc />
    protected override IIntervalTimer Interval { get; } = new IntervalTimer(TimeSpan.FromSeconds(3), false);

    /// <inheritdoc />
    public override byte Icon => 163;

    public int? ExclusionRange { get; init; }
    public TargetFilter Filter { get; init; }
    public bool MustHaveTargets { get; init; }
    public int Range { get; init; } = 8;
    public AoeShape Shape { get; init; }
    public bool SingleTarget { get; init; } = true;
    public IApplyDamageScript ApplyDamageScript { get; init; } = ApplyAttackDamageScript.Create();
    public int? BaseDamage { get; init; }
    public Stat? DamageStat { get; init; } = Stat.INT;
    public decimal? DamageStatMultiplier { get; init; }
    public Element? Element { get; init; } = DarkAges.Definitions.Element.Earth;
    public decimal? PctHpDamage { get; init; }
    public decimal? PAtkMultiplier { get; init; }
    public bool? UseMatk { get; init; } = true;
    public decimal? MatkMultiplier { get; init; }
    public int? FistBonus { get; init; }
    public string? AbilityTemplateKey { get; init; }
    public bool? IsSpell { get; init; } = true;

    protected RootEffectBase() => SourceScript = this;

    /// <inheritdoc />
    public override void OnApplied()
    {
        Subject.SetVision(VisionType.Blind);
        base.OnApplied();
    }

    /// <inheritdoc />
    public override void OnTerminated()
    {
        Subject.SetVision(VisionType.Normal);
        base.OnTerminated();
    }

    /// <inheritdoc />
    protected override void OnIntervalElapsed()
    {
        AislingSubject?.Client.SendSound(SOUND, false);

        new ComponentExecutor(Source, Subject).WithOptions(this)
                                              .ExecuteAndCheck<GetTargetsAbilityComponent<Creature>>()
                                              ?.Execute<DamageAbilityComponent>();
    }
}
