#region
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.ItemScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
#endregion

namespace Chaos.Scripting.ItemScripts;

/// <summary>
///     Uses up the item to put an effect on the player. Using another one starts the time over
/// </summary>
public class ApplyEffectConsumableScript(Item subject, IEffectFactory effectFactory) : ConfigurableItemScriptBase(subject)
{
    #region ScriptVars
    protected string EffectKey { get; init; } = null!;
    #endregion

    /// <inheritdoc />
    public override void OnUse(Aisling source)
    {
        var effect = effectFactory.Create(EffectKey);

        source.Effects.Dispel(effect.Name);
        source.Effects.Apply(source, effect, this);
        source.Inventory.RemoveQuantity(Subject.Slot, 1);
    }
}
