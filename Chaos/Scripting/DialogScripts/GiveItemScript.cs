using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;

namespace Chaos.Scripting.DialogScripts;

/// <summary>
///     Gives the player an item when the dialog is shown, such as the octopus tentacle the pirate cook serves
/// </summary>
public class GiveItemScript : ConfigurableDialogScriptBase
{
    private readonly IItemFactory ItemFactory;

    #region ScriptVars
    /// <summary>
    ///     How many to give
    /// </summary>
    protected int Amount { get; init; } = 1;

    /// <summary>
    ///     The template key of the item to give
    /// </summary>
    protected string ItemTemplateKey { get; init; } = null!;
    #endregion

    /// <inheritdoc />
    public GiveItemScript(Dialog subject, IItemFactory itemFactory)
        : base(subject)
        => ItemFactory = itemFactory;

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        var item = ItemFactory.Create(ItemTemplateKey);
        item.Count = Amount;
        source.GiveItemOrSendToBank(item);
    }
}
