using Chaos.Models.Menu;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.TypeMapper.Abstractions;
using Chaos.Utilities;

namespace Chaos.Scripting.DialogScripts;

/// <summary>
///     Removes enchantments such as an element from the item in the first inventory slot. The level of the item (+1 to +16)
///     stays
/// </summary>
public class RemoveEnchantsScript : DialogScriptBase
{
    private const byte SLOT = 1;
    private readonly ICloningService<Item> ItemCloner;

    /// <inheritdoc />
    public RemoveEnchantsScript(Dialog subject, ICloningService<Item> itemCloner)
        : base(subject)
        => ItemCloner = itemCloner;

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex != 1)
            return;

        var item = source.Inventory[SLOT];

        if (item == null)
        {
            Subject.Reply(
                source,
                "Make sure you have the item you want me to remove the enchants from in your first inventory slot",
                "close");

            return;
        }

        //enchantments are the scripts that the item doesn't have by itself, except for its levels
        var enchantments = item.ScriptKeys
                               .Except(item.Template.ScriptKeys, StringComparer.OrdinalIgnoreCase)
                               .Where(scriptKey => !ItemEnchanter.IsLevelScript(scriptKey))
                               .ToList();

        if (enchantments.Count == 0)
        {
            Subject.Reply(source, $"There is nothing for me to remove from your {item.DisplayName}", "close");

            return;
        }

        source.Inventory.Remove(SLOT);

        foreach (var enchantment in enchantments)
            item.ScriptKeys.Remove(enchantment);

        //the name of the enchantment could have replaced the level, there is a script for each level
        var level = item.ScriptKeys.Count(ItemEnchanter.IsLevelScript);
        item.Prefix = level > 0 ? $"+{level}" : null;

        //a copy is created without the stats that the enchantments gave
        source.Inventory.TryAdd(SLOT, ItemCloner.Clone(item));

        Subject.Reply(source, $"I have removed the enchantments from your {item.DisplayName}", "close");
    }
}
