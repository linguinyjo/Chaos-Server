#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranLuth2Effect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(3);

    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { AtkSpeedPct = 15 };

    /// <inheritdoc />
    public override byte Icon => 148;

    /// <inheritdoc />
    public override string Name => "oran luth 2";

    /// <inheritdoc />
    public override SongType SongType => SongType.Offensive;
}
