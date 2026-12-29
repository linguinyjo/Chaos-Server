namespace Chaos.Scripting.EffectScripts.DisciplineEffects;

/// <summary>
///     Less damage from skills and assails, but not from spells. DamageAbilityComponent applies it
/// </summary>
public sealed class AvoidanceDisciplineEffect : DisciplineEffectBase
{
    public const string NAME = "Avoidance Discipline";
    public const int PHYSICAL_REDUCTION_PCT = 20;

    /// <inheritdoc />
    public override byte Icon => 54;

    /// <inheritdoc />
    public override string Name => NAME;
}
