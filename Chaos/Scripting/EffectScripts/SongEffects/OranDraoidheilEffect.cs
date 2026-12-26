#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranDraoidheilEffect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { MagicAttack = 20 };

    /// <inheritdoc />
    public override byte Icon => 150;

    /// <inheritdoc />
    public override string Name => "oran draoidheil";

    /// <inheritdoc />
    public override SongType SongType => SongType.Offensive;
}
