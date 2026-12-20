using Chaos.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.EffectComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.EffectScripts.Abstractions;

namespace Chaos.Scripting.EffectScripts.DebuffEffects;

/// <summary>
///  This works because of RelationshipBehavior which checks for the seun effect
/// </summary>
public class MorSeunEffect : EffectBase,
    NonOverwritableEffectComponent.INonOverwritableEffectComponentOptions,
    GetTargetsAbilityComponent<Creature>.IGetTargetsComponentOptions,
    AnimationAbilityComponent.IAnimationComponentOptions,
    SoundAbilityComponent.ISoundComponentOptions
{
    private const int MaxLevel = 96;
    private const int EnchanterEnmity = 20000;
    private Creature _source;

    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(50);

    /// <inheritdoc />
    public int? ExclusionRange { get; init; }

    /// <inheritdoc />
    public TargetFilter Filter { get; init; }

    /// <inheritdoc />
    public bool MustHaveTargets { get; init; }

    /// <inheritdoc />
    public int Range { get; init; }

    /// <inheritdoc />
    public AoeShape Shape { get; init; }

    /// <inheritdoc />
    public bool SingleTarget { get; init; } = true;

    /// <inheritdoc />
    public bool AnimatePoints { get; init; }

    /// <inheritdoc />
    public Animation? Animation { get; init; } = new()
    {
        TargetAnimation = 45,
        AnimationSpeed = 100
    };

    /// <inheritdoc />
    public List<string> ConflictingEffectNames { get; init; } =
    [
        "Beag Seun",
        "Seun",
        "Mor Seun"
    ];

    /// <inheritdoc />
    public override byte Icon => 20;

    /// <inheritdoc />
    public override string Name => "Mor Seun";

    public override void OnTerminated()
    {
        if (Subject is not Monster monster) return;
        var location = new Location(monster.MapInstance.Name, monster.X, monster.Y);
        var monsterTargets = Subject.MapInstance.GetEntitiesWithinRange<Monster>(location, 20);
        // This clears the monster from all other monster's aggro tables because it is no longer considered hostile
        foreach (var target in monsterTargets)
        {
            target.AggroList.Clear(monster);
        }

        monster.ResetAggro();
        monster.AggroList.AddAggro(_source, EnchanterEnmity);
    }

    /// <inheritdoc />
    public override void OnApplied()
    {
        new ComponentExecutor(Subject, Subject).WithOptions(this)
            .ExecuteAndCheck<GetTargetsAbilityComponent<Creature>>()
            ?.Execute<AnimationAbilityComponent>()
            .Execute<SoundAbilityComponent>();
        if (Subject is Monster monster)
        {
            monster.AggroList.Clear();
        }
    }

    /// <inheritdoc />
    public override bool ShouldApply(Creature source, Creature target)
    {
        _source = source;
        return target.StatSheet.Level <= MaxLevel && base.ShouldApply(source, target);
    }

    /// <inheritdoc />
    public byte? Sound { get; init; } = 27;
}