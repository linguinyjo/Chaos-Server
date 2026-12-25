using Chaos.Collections;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.QuestScripts.FromTheHeart;

/// <summary>
///     The parts of Data/Configuration/Quests/fromTheHeart.json that are more than a conversation: the faerie wine set
///     down for the faerie, what she tells of Bella, and the pulses in the stone that lead through the maze
/// </summary>
public class FromTheHeartQuestScript(Dialog subject, QuestService questService, ISimpleCache simpleCache) : DialogScriptBase(subject)
{
    public const string QUEST = "fromTheHeart";

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (Subject.Template.TemplateKey.Equals("faerie_where_is_she_now", StringComparison.OrdinalIgnoreCase))
            questService.CompleteStep(source, QUEST, "findFaerie");
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        switch (Subject.Template.TemplateKey.ToLowerInvariant())
        {
            //"Yes", set down some faerie wine
            case "red_scarf_wait" when optionIndex is 1:
                if (!source.Inventory.HasCountByTemplateKey("komadium", 1))
                {
                    Subject.Reply(source, "You go to take some from your inventory and then realise that you have none.", "Close");

                    return;
                }

                source.Inventory.RemoveQuantityByTemplateKey("komadium", 1);

                break;

            //"Feel it"
            case "into_the_maze_initial" when optionIndex is 2:
                var maximumLevel = simpleCache.Get<MapInstance>("chamber2West")
                                              .MaximumLevel;

                if (source.StatSheet.Level > (maximumLevel ?? int.MaxValue))
                {
                    source.SendOrangeBarMessage($"You must be at most level {maximumLevel} to enter this area.");

                    return;
                }

                Traverse(source, new Location("chamber2West", 13, 26), "A large pulse sucks you in");

                break;

            //"Touch the stone"
            case "maze_secret_warp" when optionIndex is 2:
                Traverse(source, new Location("heartOfStone", 3, 3), "You slip through on a pulse of soft light");

                break;
        }
    }

    private void Traverse(Aisling source, Location destination, string message)
    {
        source.TraverseMap(simpleCache.Get<MapInstance>(destination.Map), destination);
        source.SendOrangeBarMessage(message);
    }
}
