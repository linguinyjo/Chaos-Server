namespace Chaos.Scripting.EffectScripts.DisciplineEffects;

/// <summary>
///     A chance to dodge skills and assails, but not spells. DamageAbilityComponent applies it. Players know it as Shadow
///     Discipline; it keeps its old name here because saved characters refer to it
/// </summary>
public sealed class AvoidanceDisciplineEffect : DisciplineEffectBase
{
    public const string NAME = "Shadow Discipline";
    public const int DODGE_CHANCE_PCT = 15;

    /// <inheritdoc />
    public override byte Icon => 54;

    /// <inheritdoc />
    public override string Name => NAME;
}
