using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.EffectComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.Abstractions;
using Chaos.Scripting.FunctionalScripts.ApplyDamage;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.DebuffEffects;

public class GraspingRootsEffect : ContinuousAnimationEffectBase,
    NonOverwritableEffectComponent.INonOverwritableEffectComponentOptions,
    DamageAbilityComponent.IDamageComponentOptions,
    GetTargetsAbilityComponent<Creature>.IGetTargetsComponentOptions
{
    
    private Creature? _source;

    public GraspingRootsEffect()
    {
        ApplyDamageScript = ApplyAttackDamageScript.Create();
        SourceScript = this;
        AbilityTemplateKey = "grasping_roots";
    }

    public int? ExclusionRange { get; init; }
    public TargetFilter Filter { get; init; }
    public bool MustHaveTargets { get; init; } = false;
    public int Range { get; init; } = 8;
    public AoeShape Shape { get; init; }
    public bool SingleTarget { get; init; } = true;
    public IApplyDamageScript ApplyDamageScript { get; init; }
    public int? BaseDamage { get; init; } = 50;
    public Stat? DamageStat { get; init; } = Stat.INT;
    public decimal? DamageStatMultiplier { get; init; } = 3;
    public Element? Element { get; init; } = DarkAges.Definitions.Element.Earth;
    public decimal? PctHpDamage { get; init; }
    public decimal? PAtkMultiplier { get; init; }
    public bool? UseMatk { get; init; } = true;
    public int? FistBonus { get; init; }
    public string? AbilityTemplateKey { get; init; }
    public bool? IsSpell { get; init; } = true;

    public List<string> ConflictingEffectNames { get; init; } =
    [
        "grasping roots"
    ];
    
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(18000);

    /// <inheritdoc />
    protected override Animation Animation { get; } = new()
    {
        AnimationSpeed = 100,
        TargetAnimation = 106
    };

    /// <inheritdoc />
    protected override IIntervalTimer AnimationInterval { get; } = new IntervalTimer(TimeSpan.FromMilliseconds(3000));

    /// <inheritdoc />
    protected override IIntervalTimer Interval { get; } = new IntervalTimer(TimeSpan.FromMilliseconds(3000));

    /// <inheritdoc />
    public override byte Icon => 163;
    
    private const byte Sound = 104;

    /// <inheritdoc />
    public override string Name => "grasping roots";
    
    public override void OnApplied()
    {
        Subject.SetVision(VisionType.Blind);
        base.OnApplied();
    }

    public override void OnTerminated()
    {
        Subject.SetVision(VisionType.Normal);
        base.OnTerminated();
    }
    
    public override bool ShouldApply(Creature source, Creature target)
    {
        _source = source;
        return base.ShouldApply(source, target);
    }

    /// <inheritdoc />
    protected override void OnIntervalElapsed()
    {
        AislingSubject?.Client.SendSound(Sound, false); 
        new ComponentExecutor(_source, Subject)
            .WithOptions(this)
            .ExecuteAndCheck<GetTargetsAbilityComponent<Creature>>()
            ?.Execute<DamageAbilityComponent>();
    }
}