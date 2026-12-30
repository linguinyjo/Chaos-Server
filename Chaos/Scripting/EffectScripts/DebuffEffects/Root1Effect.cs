namespace Chaos.Scripting.EffectScripts.DebuffEffects;

public sealed class Root1Effect : RootEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(10);

    /// <inheritdoc />
    public override string Name => "root 1";

    public Root1Effect()
    {
        AbilityTemplateKey = "beag_root";
        BaseDamage = 20;
        DamageStatMultiplier = 1.5m;
        MatkMultiplier = 0.5m;
    }
}
