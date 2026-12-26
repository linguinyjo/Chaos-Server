#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranNeartEffect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { PhysicalAttack = 15 };

    /// <inheritdoc />
    public override byte Icon => 159;

    /// <inheritdoc />
    public override string Name => "oran neart";

    /// <inheritdoc />
    public override SongType SongType => SongType.Offensive;
}
