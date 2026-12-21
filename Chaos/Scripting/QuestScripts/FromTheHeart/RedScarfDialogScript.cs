using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.QuestScripts.DarkThings;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.FromTheHeart;

public class RedScarfDialogScript : DialogScriptBase
{
    private readonly Dialog Dialog;
    private readonly IDialogFactory DialogFactory;
    private readonly IItemFactory ItemFactory;
    private readonly QuestService QuestService;


    /// <inheritdoc />
    public RedScarfDialogScript(Dialog subject, IDialogFactory dialogFactory, IItemFactory itemFactory, QuestService questService)
        : base(subject)
    {
        QuestService = questService;
        DialogFactory = dialogFactory;
        Dialog = subject;
        ItemFactory = itemFactory;
    }

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
    }

    public override void OnDisplayed(Aisling source)
    {
    }

    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex is not 1) return;
        if (!QuestService.IsAtStep(source, FromTheHeartQuestScript.QUEST, "findFaerie")) return;
        var randomItem = ItemFactory.Create("komadium");
        var template = DialogFactory.Create("red_scarf_wait", randomItem);
        template.Display(source);
    }
}