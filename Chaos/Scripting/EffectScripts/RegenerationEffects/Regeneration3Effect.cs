namespace Chaos.Scripting.EffectScripts.RegenerationEffects;

/// <summary>
///     In all exactly as strong as mor ioc (600 + 6 x wis + 6 x magic attack)
/// </summary>
public sealed class Regeneration3Effect : RegenerationEffectBase
{
    /// <inheritdoc />
    public override string Name => "regeneration 3";

    public Regeneration3Effect()
    {
        AbilityTemplateKey = "regeneration_3";
        BaseHeal = 200;
        HealStatMultiplier = 2;
        MagicAttackMultiplier = 2;
    }
}
