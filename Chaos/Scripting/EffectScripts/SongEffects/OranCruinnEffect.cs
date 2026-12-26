#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranCruinnEffect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { Hit = 3 };

    /// <inheritdoc />
    public override byte Icon => 62;

    /// <inheritdoc />
    public override string Name => "oran cruinn";

    /// <inheritdoc />
    public override SongType SongType => SongType.Offensive;
}
