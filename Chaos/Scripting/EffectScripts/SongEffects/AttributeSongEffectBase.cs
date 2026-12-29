#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

/// <summary>
///     A song that raises attributes for as long as it lasts
/// </summary>
public abstract class AttributeSongEffectBase : SongEffectBase
{
    protected abstract Attributes Bonus { get; }

    /// <inheritdoc />
    public override void OnApplied()
    {
        Subject.StatSheet.AddBonus(Bonus);
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }

    /// <inheritdoc />
    public override void OnTerminated()
    {
        Subject.StatSheet.SubtractBonus(Bonus);
        AislingSubject?.Client.SendAttributes(StatUpdateType.Full);
    }
}
