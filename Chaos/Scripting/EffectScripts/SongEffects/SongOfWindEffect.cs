#region
using Chaos.Definitions;
using Chaos.Scripting.EffectScripts.BuffEffects;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

/// <summary>
///     Gives the group the same fast wolf form as Spirit of Wolf. It shares its icon, so a player can't have both and lose
///     the form when the first of them ends
/// </summary>
public sealed class SongOfWindEffect : SongEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public override byte Icon => 92;

    /// <inheritdoc />
    public override string Name => "song of wind";

    /// <inheritdoc />
    public override SongType SongType => SongType.Utility;

    /// <inheritdoc />
    public override void OnApplied() => AislingSubject?.SetSprite(SpiritOfWolfBuffEffect.WolfFormSprite);

    /// <inheritdoc />
    public override void OnTerminated() => AislingSubject?.SetSprite(0);
}
