using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.FromTheHeart;

public class MazeWarpReactorTileScript :  ReactorTileScriptBase
{
    private readonly IDialogFactory DialogFactory;
    private readonly IItemFactory ItemFactory;
    private readonly QuestService QuestService;

    /// <inheritdoc />
    public MazeWarpReactorTileScript(ReactorTile subject, IDialogFactory dialogFactory, IItemFactory itemFactory, QuestService questService)
        : base(subject)
    {
        QuestService = questService;
        DialogFactory = dialogFactory;
        ItemFactory = itemFactory;
    }

    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling) return;

        //the maze has no other way out, so the stone keeps working after the quest
        if (!QuestService.IsAtStep(aisling, FromTheHeartQuestScript.QUEST, "findBella")
            && !QuestService.HasCompleted(aisling, FromTheHeartQuestScript.QUEST)) return;

        var randomItem = ItemFactory.Create("strangeStone");
        var template = DialogFactory.Create("maze_secret_warp", randomItem);
        template.Display(aisling);
    }
}