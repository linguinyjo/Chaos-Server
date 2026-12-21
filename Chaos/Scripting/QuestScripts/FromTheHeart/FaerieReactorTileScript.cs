using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.FromTheHeart;

public class FaerieReactorTileScript :  ReactorTileScriptBase
{
    private readonly IDialogFactory DialogFactory;
    private readonly IItemFactory ItemFactory;
    private readonly QuestService QuestService;

    /// <inheritdoc />
    public FaerieReactorTileScript(ReactorTile subject, IDialogFactory dialogFactory, IItemFactory itemFactory, QuestService questService)
        : base(subject)
    {
        QuestService = questService;
        DialogFactory = dialogFactory;
        ItemFactory = itemFactory;
    }

    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling) return;
        if (!QuestService.IsAtStep(aisling, FromTheHeartQuestScript.QUEST, "findFaerie")) return;
        var randomItem = ItemFactory.Create("redScarf");
        var template = DialogFactory.Create("red_scarf", randomItem);
        template.Display(aisling);
    }
}