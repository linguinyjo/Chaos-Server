#region
using Chaos.Extensions.Common;
using Chaos.Models.Menu;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.NLog.Logging.Definitions;
using Chaos.NLog.Logging.Extensions;
using Chaos.Scripting.DialogScripts.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts.ShopScripts;

/// <summary>
///     Dyes the armor in the first inventory slot with the dye of a town. The town is set on the merchant,
///     as "dyeArmor": { "town": "Mileth" } in its scriptVars
/// </summary>
public class DyeArmorScript : ConfigurableDialogScriptBase
{
    private const byte DYE_OPTION = 1;
    private const byte SLOT = 1;
    private readonly ILogger<DyeArmorScript> Logger;
    private ulong OfferedItemId;
    private int Price;

    #region ScriptVars
    /// <summary>
    ///     The price, as a percentage of what the armor costs in a shop
    /// </summary>
    protected int PricePercent { get; init; }
    #endregion

    private string Town
        => Subject.DialogSource is Merchant merchant && merchant.Template.ScriptVars.TryGetValue("dyeArmor", out var vars)
            ? vars.GetRequired<string>("town")
            : throw new InvalidOperationException($"{Subject.DialogSource.Name} needs a \"town\" in the \"dyeArmor\" scriptVars");

    /// <inheritdoc />
    public DyeArmorScript(Dialog subject, ILogger<DyeArmorScript> logger)
        : base(subject)
        => Logger = logger;

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        var item = source.Inventory[SLOT];

        if (item is null)
        {
            Subject.Reply(source, "Put the armor you want me to dye in your first inventory slot, then come back to me.", "top");

            return;
        }

        if (!item.Template.Dyes.ContainsKey(Town))
        {
            Subject.Reply(source, $"I have no {Town} dye for your {item.DisplayName}.", "top");

            return;
        }

        if (Town.EqualsI(item.Dye ?? string.Empty))
        {
            Subject.Reply(source, $"Your {item.DisplayName} already has the colors of {Town}.", "top");

            return;
        }

        OfferedItemId = item.UniqueId;
        Price = Math.Max(1, (int)((long)item.Template.BuyCost * PricePercent / 100));
        Subject.InjectTextParameters(item.DisplayName, Price.ToString("N0"));
        Subject.InsertOption(0, $"Dye it in the colors of {Town}", "close");
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex != DYE_OPTION)
            return;

        var item = source.Inventory[SLOT];

        //the items could have been moved since the price was shown
        if (item?.UniqueId != OfferedItemId)
        {
            Subject.Reply(source, "That isn't the armor you showed me.", "top");

            return;
        }

        if (!source.TryTakeGold(Price))
        {
            Subject.Reply(source, $"You don't have enough gold, I need {Price:N0} gold for that.", "top");

            return;
        }

        Dye(source, item);
    }

    private void Dye(Aisling source, Item item)
    {
        var oldName = item.DisplayName;
        item.Dye = Town;
        source.Inventory.Update(SLOT);

        Logger.WithTopics(Topics.Entities.Aisling, Topics.Entities.Item, Topics.Entities.Gold, Topics.Actions.Update)
              .WithProperty(Subject)
              .WithProperty(Subject.DialogSource)
              .WithProperty(source)
              .WithProperty(item)
              .LogInformation(
                  "Aisling {@AislingName} had merchant {@MerchantName} turn {OldItemName} into {@ItemName} for {GoldAmount} gold",
                  source.Name,
                  Subject.DialogSource.Name,
                  oldName,
                  item.DisplayName,
                  Price);

        Subject.Reply(source, $"There you go, one {item.DisplayName}.", "top");
    }
}
