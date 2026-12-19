using Chaos.DarkAges.Definitions;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.monkEffects;

public sealed class ClawFistEffect : EffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(12);

    /// <inheritdoc />
    public override byte Icon => 59;

    /// <inheritdoc />
    public override string Name => "Claw Fist";

    private static int SkillDamage => 50;

    public override void OnTerminated()
    {
        Subject.StatSheet.SubtractBonus(new Attributes { SkillDamagePct = SkillDamage });
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }

    /// <inheritdoc />
    public override void OnApplied()
    {
        Subject.StatSheet.AddBonus(new Attributes { SkillDamagePct = SkillDamage });
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }
}