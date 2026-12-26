#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranDionach1Effect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { DamageReduction = 20 };

    /// <inheritdoc />
    public override byte Icon => 11;

    /// <inheritdoc />
    public override string Name => "Oran Dionach 1";

    /// <inheritdoc />
    public override SongType SongType => SongType.Defensive;
}
