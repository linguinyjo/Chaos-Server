namespace Chaos.Scripting.EffectScripts.PoisonEffects;

public sealed class MorPuinseinEffect : PoisonEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(24);

    /// <inheritdoc />
    public override string Name => "mor puinsein";
}
