namespace Chaos.Scripting.EffectScripts.RegenerationEffects;

/// <summary>
///     In all as strong as beag ioc (150 + 2 x wis + magic attack), but it gains more from wis and magic attack
/// </summary>
public sealed class Regeneration1Effect : RegenerationEffectBase
{
    /// <inheritdoc />
    public override string Name => "regeneration 1";

    public Regeneration1Effect()
    {
        AbilityTemplateKey = "regeneration_1";
        BaseHeal = 50;
        HealStatMultiplier = 1;
        MagicAttackMultiplier = 0.5m;
    }
}
