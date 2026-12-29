using Chaos.Scripting.EffectScripts.Abstractions;

namespace Chaos.Scripting.EffectScripts.DebuffEffects;

/// <summary>
///     The target can't walk, but can still turn and attack. It has the icon of grasping roots, so only one of them works at a time.
///     RestrictionBehavior does the holding
/// </summary>
public sealed class BeagRootEffect : EffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(10);

    /// <inheritdoc />
    public override byte Icon => 163;

    /// <inheritdoc />
    public override string Name => "beag root";
}
