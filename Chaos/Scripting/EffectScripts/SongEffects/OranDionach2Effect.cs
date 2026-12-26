#region
using Chaos.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

public sealed class OranDionach2Effect : AttributeSongEffectBase
{
    /// <inheritdoc />
    protected override Attributes Bonus { get; } = new() { DamageReduction = 30 };

    /// <inheritdoc />
    public override byte Icon => 11;

    /// <inheritdoc />
    public override string Name => "Oran Dionach 2";

    /// <inheritdoc />
    public override SongType SongType => SongType.Defensive;
}
