namespace Chaos.Scripting.EffectScripts.PoisonEffects;

public sealed class BeagPuinseinEffect : PoisonEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(12);

    /// <inheritdoc />
    public override string Name => "beag puinsein";
}
