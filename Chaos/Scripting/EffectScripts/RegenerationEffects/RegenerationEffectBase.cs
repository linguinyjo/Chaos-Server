using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.Abstractions;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.RegenerationEffects;

/// <summary>
///     The healing over time of Druids: 3 heals in 3 seconds, one at the end of each second. The numbers are for each heal.
///     They all have the same icon, so a target can only have one of them at a time
/// </summary>
public abstract class RegenerationEffectBase : ContinuousAnimationEffectBase,
                                               HealAbilityComponent.IHealComponentOptions,
                                               GetTargetsAbilityComponent<Creature>.IGetTargetsComponentOptions
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(3);

    /// <inheritdoc />
    protected override Animation Animation { get; } = new()
    {
        AnimationSpeed = 100,
        TargetAnimation = 187
    };

    /// <inheritdoc />
    protected override IIntervalTimer AnimationInterval { get; } = new IntervalTimer(TimeSpan.FromSeconds(1));

    /// <inheritdoc />
    protected override IIntervalTimer Interval { get; } = new IntervalTimer(TimeSpan.FromSeconds(1), false);

    /// <inheritdoc />
    public override byte Icon => 146;

    public int? ExclusionRange { get; init; }
    public TargetFilter Filter { get; init; }
    public bool MustHaveTargets { get; init; }
    public int Range { get; init; } = 8;
    public AoeShape Shape { get; init; }
    public bool SingleTarget { get; init; } = true;
    public IApplyHealScript ApplyHealScript { get; init; } = FunctionalScripts.ApplyHealing.ApplyHealScript.Create();
    public int? BaseHeal { get; init; }
    public Stat? HealStat { get; init; } = Stat.WIS;
    public decimal? HealStatMultiplier { get; init; }
    public decimal? MagicAttackMultiplier { get; init; }
    public decimal? PctHpHeal { get; init; }
    public string? AbilityTemplateKey { get; init; }

    protected RegenerationEffectBase() => SourceScript = this;

    /// <inheritdoc />
    protected override void OnIntervalElapsed()
        => new ComponentExecutor(Source, Subject).WithOptions(this)
                                                 .ExecuteAndCheck<GetTargetsAbilityComponent<Creature>>()
                                                 ?.Execute<HealAbilityComponent>();
}
