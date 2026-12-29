namespace Chaos.Scripting.EffectScripts.DisciplineEffects;

/// <summary>
///     More damage from assails. DamageAbilityComponent applies it
/// </summary>
public sealed class HundredFistsDisciplineEffect : DisciplineEffectBase
{
    public const string NAME = "Hundred Fists Discipline";
    public const int ASSAIL_BONUS_PCT = 20;

    /// <inheritdoc />
    public override byte Icon => 96;

    /// <inheritdoc />
    public override string Name => NAME;
}
