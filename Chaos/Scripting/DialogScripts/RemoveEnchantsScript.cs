using Chaos.Models.Menu;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.TypeMapper.Abstractions;

namespace Chaos.Scripting.DialogScripts;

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

        //enchantments are the scripts that the item doesn't have by itself
        var enchantments = item.ScriptKeys
                               .Except(item.Template.ScriptKeys, StringComparer.OrdinalIgnoreCase)
                               .ToList();

        if (enchantments.Count == 0)
        {
            Subject.Reply(source, $"There are no enchantments on your {item.DisplayName}", "close");

            return;
        }

        source.Inventory.Remove(SLOT);

        foreach (var enchantment in enchantments)
            item.ScriptKeys.Remove(enchantment);

        item.Prefix = null;

        //a copy is created without the stats that the enchantments gave
        source.Inventory.TryAdd(SLOT, ItemCloner.Clone(item));

        Subject.Reply(source, "I have removed all enchantments from the item", "close");
    }
}
