namespace Chaos.Scripting.EffectScripts.PoisonEffects;

public sealed class PoisonEffect : PoisonEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(15);

    /// <inheritdoc />
    public override string Name => "Poison";
}
