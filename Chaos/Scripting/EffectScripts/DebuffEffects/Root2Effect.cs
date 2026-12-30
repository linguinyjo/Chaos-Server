namespace Chaos.Scripting.EffectScripts.DebuffEffects;

public sealed class Root2Effect : RootEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(14);

    /// <inheritdoc />
    public override string Name => "root 2";

    public Root2Effect()
    {
        AbilityTemplateKey = "grasping_roots";
        BaseDamage = 50;
        DamageStatMultiplier = 3;
        MatkMultiplier = 1;
    }
}
