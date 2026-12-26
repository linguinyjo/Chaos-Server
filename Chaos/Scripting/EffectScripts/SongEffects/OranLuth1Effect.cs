#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranLuth1Effect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { AtkSpeedPct = 10 };

    /// <inheritdoc />
    public override byte Icon => 148;

    /// <inheritdoc />
    public override string Name => "oran luth 1";

    /// <inheritdoc />
    public override SongType SongType => SongType.Offensive;
}
