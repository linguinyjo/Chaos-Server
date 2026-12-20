#region
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.ItemScripts.Abstractions;
#endregion

namespace Chaos.Scripting.ItemScripts;

/// <summary>
///     Scrolls can't be used by players themselves, see <see cref="Chaos.Scripting.DialogScripts.EnchantItemScript" />
/// </summary>
public class EnchantScrollScript(Item subject) : ItemScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnUse(Aisling source) => source.SendOrangeBarMessage("Take this scroll to Cian in Mileth to enchant an item");
}
