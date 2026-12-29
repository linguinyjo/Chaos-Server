#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranSlanEffect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { Regen = 5 };

    /// <inheritdoc />
    public override byte Icon => 152;

    /// <inheritdoc />
    public override string Name => "oran slan";

    /// <inheritdoc />
    public override SongType SongType => SongType.Utility;
}
