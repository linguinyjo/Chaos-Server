using Chaos.DarkAges.Definitions;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.DebuffEffects;

public class MorFasNadurEffect : EffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(8000);

    /// <inheritdoc />
    public override byte Icon => 119;

    /// <inheritdoc />
    public override string Name => "mor fas nadur";

    private static int Multiplier => 40;

    public override void OnTerminated()
    {
        Subject.StatSheet.SubtractBonus(new Attributes { ElementalMultiplier = Multiplier });
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }

    /// <inheritdoc />
    public override void OnApplied()
    {
        Subject.StatSheet.AddBonus(new Attributes { ElementalMultiplier = Multiplier });
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }
}