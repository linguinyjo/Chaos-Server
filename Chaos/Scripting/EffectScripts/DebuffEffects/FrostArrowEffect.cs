using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.EffectScripts.Abstractions;

namespace Chaos.Scripting.EffectScripts.DebuffEffects;

/// <summary>
///     Attacks and movement take twice as long. Only monsters move slower, because the client decides how fast players walk
/// </summary>
public sealed class FrostArrowEffect : EffectBase
{
    private const int SLOW_PCT = 100;

    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(3);

    /// <inheritdoc />
    public override byte Icon => 151;

    /// <inheritdoc />
    public override string Name => "Frost Arrow";

    /// <inheritdoc />
    public override void OnApplied() => ChangeSpeed(-SLOW_PCT);

    /// <inheritdoc />
    public override void OnTerminated() => ChangeSpeed(SLOW_PCT);

    private void ChangeSpeed(int percent)
    {
        Subject.StatSheet.AddBonus(new Attributes { AtkSpeedPct = percent });

        if (Subject is Monster monster)
            monster.MovementSpeedPct += percent;

        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }
}
