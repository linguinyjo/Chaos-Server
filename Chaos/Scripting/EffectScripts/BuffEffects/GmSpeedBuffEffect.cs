using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.EffectScripts.Abstractions;

namespace Chaos.Scripting.EffectScripts.BuffEffects;

/// <summary>
///     GM only: turns an admin into a wolf with a single walk frame, so they move about 5 times as fast. The client times
///     each step by the form's walk frames, and the server doesn't limit walking speed in a form. Sprite 968 is added to
///     hades.dat by the client patch.
/// </summary>
public sealed class GmSpeedBuffEffect : EffectBase
{
    public const ushort FormSprite = 968;

    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromHours(1);

    /// <inheritdoc />
    public override byte Icon => 92;

    /// <inheritdoc />
    public override string Name => "GM Speed";

    /// <inheritdoc />
    public override void OnApplied() => AislingSubject?.SetSprite(FormSprite);

    /// <inheritdoc />
    public override void OnTerminated() => AislingSubject?.SetSprite(0);

    /// <inheritdoc />
    public override bool ShouldApply(Creature source, Creature target)
    {
        if (target is not Aisling { IsAdmin: true })
        {
            (source as Aisling)?.SendActiveMessage("Only a GM can use this.");

            return false;
        }

        return base.ShouldApply(source, target);
    }
}
