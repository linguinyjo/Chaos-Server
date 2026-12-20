#region
using Chaos.DarkAges.Definitions;
using Chaos.DarkAges.Extensions;
using Chaos.Extensions.Common;
using Chaos.Models.Menu;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Networking.Abstractions;
using Chaos.NLog.Logging.Definitions;
using Chaos.NLog.Logging.Extensions;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Utilities;
#endregion

namespace Chaos.Scripting.DialogScripts;

/// <summary>
///     Enchants the item in the first inventory slot for a scroll and gold. The scrolls, prices and chances are in the
///     scriptVars of the dialog
/// </summary>
public class EnchantItemScript : ConfigurableDialogScriptBase
{
    private const byte ENCHANT_OPTION = 1;
    private const byte SLOT = 1;
    private const byte SUCCESS_SOUND = 19;
    private const byte FAILURE_SOUND = 10;
    private readonly IClientRegistry<IChaosWorldClient> ClientRegistry;
    private readonly IItemFactory ItemFactory;
    private readonly ILogger<EnchantItemScript> Logger;
    private ulong OfferedItemId;
    private ScrollVars Scroll = null!;

    #region ScriptVars
    /// <summary>
    ///     Reaching this level, or a higher one, is announced to everyone
    /// </summary>
    protected int AnnounceFromLevel { get; init; }

    /// <summary>
    ///     The chance that enchanting armor works, once it can fail
    /// </summary>
    protected int ArmorSuccessChance { get; init; }

    /// <summary>
    ///     The scroll and the price for each kind of item and circle
    /// </summary>
    protected List<ScrollVars> Scrolls { get; init; } = null!;

    /// <summary>
    ///     The chance that enchanting a weapon works, once it can fail
    /// </summary>
    protected int WeaponSuccessChance { get; init; }

    public sealed record ScrollVars
    {
        public LevelCircle Circle { get; init; }
        public EnchantKind Kind { get; init; }
        public int Price { get; init; }
        public string Scroll { get; init; } = null!;
    }
    #endregion

    /// <inheritdoc />
    public EnchantItemScript(
        Dialog subject,
        IClientRegistry<IChaosWorldClient> clientRegistry,
        IItemFactory itemFactory,
        ILogger<EnchantItemScript> logger)
        : base(subject)
    {
        ClientRegistry = clientRegistry;
        ItemFactory = itemFactory;
        Logger = logger;
    }

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        var item = source.Inventory[SLOT];

        if (item is null)
        {
            Subject.Reply(source, "Put the item you want me to enchant in your first inventory slot, then come back to me.", "top");

            return;
        }

        var kind = ItemEnchanter.GetKind(item);
        var scroll = Scrolls.FirstOrDefault(scroll => (scroll.Kind == kind) && (scroll.Circle == item.LevelCircle));

        if (scroll is null)
        {
            Subject.Reply(source, $"I can't enchant your {item.DisplayName}. There is no scroll for it.", "top");

            return;
        }

        var level = ItemEnchanter.GetLevel(item);

        if (level >= ItemEnchanter.MAX_LEVEL)
        {
            Subject.Reply(source, $"Your {item.DisplayName} can't get any stronger.", "top");

            return;
        }

        if (!source.Inventory.HasCountByTemplateKey(scroll.Scroll, 1))
        {
            var scrollName = ItemFactory.CreateFaux(scroll.Scroll)
                                        .DisplayName;

            Subject.Reply(source, $"You need an {scrollName} for your {item.DisplayName}. Bring me one, and {scroll.Price:N0} gold.", "top");

            return;
        }

        OfferedItemId = item.UniqueId;
        Scroll = scroll;

        var risk = level < ItemEnchanter.SAFE_LEVEL
            ? "It won't fail."
            : $"Be careful, there is a {100 - SuccessChance(scroll.Kind)}% chance that it shatters and is lost forever!";

        Subject.InjectTextParameters(
            item.DisplayName,
            level + 1,
            scroll.Price.ToString("N0"),
            risk);
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex != ENCHANT_OPTION)
            return;

        var item = source.Inventory[SLOT];

        //the items could have been moved since the price was shown
        if ((item?.UniqueId != OfferedItemId) || !source.Inventory.HasCountByTemplateKey(Scroll.Scroll, 1))
        {
            Subject.Reply(source, "That isn't what you showed me.", "top");

            return;
        }

        if (!source.TryTakeGold(Scroll.Price))
        {
            Subject.Reply(source, $"You don't have enough gold, I need {Scroll.Price:N0} gold for that.", "top");

            return;
        }

        source.Inventory.RemoveQuantityByTemplateKey(Scroll.Scroll, 1);

        if (ItemEnchanter.Roll(item, SuccessChance(Scroll.Kind)))
            Succeed(source, item);
        else
            Fail(source, item);
    }

    private void Succeed(Aisling source, Item item)
    {
        ItemEnchanter.AddLevel(item);
        source.Inventory.Update(SLOT);
        source.Client.SendSound(SUCCESS_SOUND, false);
        Log(source, item, "enchanted");

        if (ItemEnchanter.GetLevel(item) >= AnnounceFromLevel)
            Announce($"{source.Name} has enchanted a {item.DisplayName}!");

        //back to this dialog, to go for the next level
        Subject.Reply(source, $"It worked! Here is your {item.DisplayName}.", Subject.Template.TemplateKey);
    }

    private void Fail(Aisling source, Item item)
    {
        source.Inventory.Remove(SLOT);
        source.Client.SendSound(FAILURE_SOUND, false);
        Log(source, item, "shattered");
        Subject.Reply(source, $"Your {item.DisplayName} has shattered into a thousand pieces.", "top");
    }

    private void Announce(string message)
    {
        foreach (var client in ClientRegistry)

            //players that are still logging in don't have a character yet
            // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
            client.Aisling?.SendActiveMessage($"{MessageColor.Yellow.ToPrefix()}{message}");
    }

    private int SuccessChance(EnchantKind kind) => kind == EnchantKind.Weapon ? WeaponSuccessChance : ArmorSuccessChance;

    private void Log(Aisling source, Item item, string result)
        => Logger.WithTopics(Topics.Entities.Aisling, Topics.Entities.Item, Topics.Entities.Gold, Topics.Actions.Update)
                 .WithProperty(Subject)
                 .WithProperty(Subject.DialogSource)
                 .WithProperty(source)
                 .WithProperty(item)
                 .LogInformation(
                     "Aisling {@AislingName} paid {GoldAmount} gold to enchant an item, {@ItemName} was {Result}",
                     source.Name,
                     Scroll.Price,
                     item.DisplayName,
                     result);
}
