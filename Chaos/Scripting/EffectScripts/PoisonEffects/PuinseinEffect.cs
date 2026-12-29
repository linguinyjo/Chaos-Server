namespace Chaos.Scripting.EffectScripts.PoisonEffects;

public sealed class PuinseinEffect : PoisonEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(18);

    /// <inheritdoc />
    public override string Name => "puinsein";
}
