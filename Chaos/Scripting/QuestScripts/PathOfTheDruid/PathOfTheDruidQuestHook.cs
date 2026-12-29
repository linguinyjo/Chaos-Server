using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheDruid;

/// <summary>
///     Handing Coibhi's letter to Aoife turns a monk into a Druid
/// </summary>
public sealed class PathOfTheDruidQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Druid, "pathOfTheDisciple");
