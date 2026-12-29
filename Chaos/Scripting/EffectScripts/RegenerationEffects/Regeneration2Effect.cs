namespace Chaos.Scripting.EffectScripts.RegenerationEffects;

/// <summary>
///     In all as strong as ioc (300 + 4 x wis + 4 x magic attack), but it gains more from wis and magic attack
/// </summary>
public sealed class Regeneration2Effect : RegenerationEffectBase
{
    /// <inheritdoc />
    public override string Name => "regeneration 2";

    public Regeneration2Effect()
    {
        AbilityTemplateKey = "regeneration_2";
        BaseHeal = 100;
        HealStatMultiplier = 2;
        MagicAttackMultiplier = 2;
    }
}
