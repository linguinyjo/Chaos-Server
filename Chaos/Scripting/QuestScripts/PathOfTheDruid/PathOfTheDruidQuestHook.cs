using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheDruid;

/// <summary>
///     Returning to the Druid Circle after killing the corrupted wolf turns a monk into a Druid
/// </summary>
public sealed class PathOfTheDruidQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Druid, "pathOfTheDisciple");
