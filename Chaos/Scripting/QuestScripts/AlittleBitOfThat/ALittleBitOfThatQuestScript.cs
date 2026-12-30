using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.QuestScripts.DevlinsIngredients;
using Chaos.Services.Factories.Abstractions;

namespace Chaos.Scripting.QuestScripts.AlittleBitOfThat;

public class ALittleBitOfThatQuestScript : DialogScriptBase
{
    private const string COUNTER_KEY = "aLittleBitOfThat.given";
    private const int GOLD_PER_ITEM = 500;

    /// <summary>
    ///     How many rotten items Cian takes from a player in all. Players aren't told
    /// </summary>
    private const int MAX_ITEMS = 20;

    private const string ENOUGH_TEXT = "You've done me a great service, but I have all the items I need for my research now.";

    private static readonly string[] RottenItems =
    [
        "rottenApple",
        "rottenGrapes",
        "rottenTomato",
        "rottenCherry",
        "mouldyBaguette"
    ];

    private readonly Dialog Dialog;
    private readonly IDialogFactory DialogFactory;

    /// <inheritdoc />
    public ALittleBitOfThatQuestScript(Dialog subject, IDialogFactory dialogFactory)
        : base(subject)
    {
        DialogFactory = dialogFactory;
        Dialog = subject;
    }

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        source.Trackers.Counters.TryGetValue(COUNTER_KEY, out var alreadyGiven);
        var wanted = MAX_ITEMS - alreadyGiven;

        if (wanted <= 0)
        {
            CreateDialog(ENOUGH_TEXT, "Close").Display(source);

            return;
        }

        var taken = 0;

        //whatever goes over the limit stays with the player
        foreach (var itemKey in RottenItems)
        {
            var count = Math.Min(source.Inventory.CountOfByTemplateKey(itemKey), wanted - taken);

            if (count <= 0)
                continue;

            source.Inventory.RemoveQuantityByTemplateKey(itemKey, count);
            taken += count;
        }

        if (taken == 0)
        {
            CreateDialog(
                    "Hmmmm, looks like you don't have any rotten items I'm interested in. Come back if you happen to find anything. The more rotten the better!",
                    "Close")
                .Display(source);

            return;
        }

        source.Trackers.Counters.AddOrIncrement(COUNTER_KEY, taken);
        var gold = taken * GOLD_PER_ITEM;
        source.TryGiveGold(gold);

        var text = taken == wanted
            ? $"Thanks! I've given you {gold} gold for your rotten items. {ENOUGH_TEXT}"
            : $"Thanks! I've given you {gold} gold for your rotten items. Please bring me more if you can.";

        CreateDialog(text, "Close").Display(source);
    }

    private Dialog CreateDialog(string text, string nextKey)
    {
        return new Dialog(
            Dialog.DialogSource,
            DialogFactory,
            ChaosDialogType.Normal,
            text)
        {
            NextDialogKey = nextKey
        };
    }

    public override void OnDisplayed(Aisling source)
    {
    }

    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
    }
}