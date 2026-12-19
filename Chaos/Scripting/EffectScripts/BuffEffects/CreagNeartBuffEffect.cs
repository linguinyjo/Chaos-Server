using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Scripting.EffectScripts.Abstractions;

namespace Chaos.Scripting.EffectScripts.BuffEffects;

public sealed class CreagNeartBuffEffect : EffectBase

{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public override byte Icon => 13;

    /// <inheritdoc />
    public override string Name => "creag neart";

    private static int StrengthBuff => 5;

    public override void OnTerminated()
    {
        Subject.StatSheet.SubtractBonus(new Attributes { Str = StrengthBuff });
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }

    /// <inheritdoc />
    public override void OnApplied()
    {
        Subject.StatSheet.AddBonus(new Attributes { Str = StrengthBuff });
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }
}