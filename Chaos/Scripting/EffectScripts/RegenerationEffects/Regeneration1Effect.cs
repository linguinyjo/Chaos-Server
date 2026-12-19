using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.EffectComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.Abstractions;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.RegenerationEffects;

/// <summary>
///  The healing power will be roughly half the equivalent level of ioc
/// </summary>
public sealed class Regeneration1Effect : ContinuousAnimationEffectBase,
    NonOverwritableEffectComponent.INonOverwritableEffectComponentOptions,
    HealAbilityComponent.IHealComponentOptions,
    GetTargetsAbilityComponent<Creature>.IGetTargetsComponentOptions
{
    private Creature? _source;

    public Regeneration1Effect()
    {
        SourceScript = this;
        AbilityTemplateKey = "regeneration_1";
    }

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
    protected override IIntervalTimer Interval { get; } = new IntervalTimer(TimeSpan.FromSeconds(1));

    public int? ExclusionRange { get; init; }
    public TargetFilter Filter { get; init; } 
    public bool MustHaveTargets { get; init; }
    public int Range { get; init; } = 8;
    public AoeShape Shape { get; init; }
    public bool SingleTarget { get; init; } = true;
    public IApplyHealScript ApplyHealScript { get; init; } = FunctionalScripts.ApplyHealing.ApplyHealScript.Create();
    public int? BaseHeal { get; init; } = 100;
    public Stat? HealStat { get; init; } = Stat.WIS;
    public decimal? HealStatMultiplier { get; init; } = 2;
    public decimal? MagicAttackMultiplier { get; init; } = 1;
    public decimal? PctHpHeal { get; init; }
    public string? AbilityTemplateKey { get; init; }

    public List<string> ConflictingEffectNames { get; init; } = ["regeneration 1"];

    /// <inheritdoc />
    public override byte Icon => 146;

    /// <inheritdoc />
    public override string Name => "regeneration 1";

    public override bool ShouldApply(Creature source, Creature target)
    {
        _source = source;
        return base.ShouldApply(source, target);
    }

    /// <inheritdoc />
    protected override void OnIntervalElapsed()
    {
        if (_source != null)
            new ComponentExecutor(_source, Subject)
                .WithOptions(this)
                .ExecuteAndCheck<GetTargetsAbilityComponent<Creature>>()
                ?.Execute<HealAbilityComponent>();
    }
}