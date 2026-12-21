using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.FromTheHeart;

public class IntoTheMazeReactorTileScript :  ReactorTileScriptBase
{
    private readonly IDialogFactory DialogFactory;
    private readonly IItemFactory ItemFactory;
    private readonly QuestService QuestService;

    /// <inheritdoc />
    public IntoTheMazeReactorTileScript(ReactorTile subject, IDialogFactory dialogFactory, IItemFactory itemFactory, QuestService questService)
        : base(subject)
    {
        QuestService = questService;
        DialogFactory = dialogFactory;
        ItemFactory = itemFactory;
    }

    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling) return;
        if (!QuestService.IsAtStep(aisling, FromTheHeartQuestScript.QUEST, "findBella")) return;
        var stone = ItemFactory.Create("strangeStone");
        var template = DialogFactory.Create("into_the_maze_initial", stone);
        template.Display(aisling);
    }
}