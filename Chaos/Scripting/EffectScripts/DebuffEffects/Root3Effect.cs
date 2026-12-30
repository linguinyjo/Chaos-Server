namespace Chaos.Scripting.EffectScripts.DebuffEffects;

public sealed class Root3Effect : RootEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(20);

    /// <inheritdoc />
    public override string Name => "root 3";

    public Root3Effect()
    {
        AbilityTemplateKey = "root_3";
        BaseDamage = 100;
        DamageStatMultiplier = 3;
        MatkMultiplier = 1;
    }
}
