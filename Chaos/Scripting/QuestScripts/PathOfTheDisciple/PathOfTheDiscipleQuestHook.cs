using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheDisciple;

/// <summary>
///     Handing Kyros's letter to Aoife turns a monk into a Disciple
/// </summary>
public sealed class PathOfTheDiscipleQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Disciple, "pathOfTheDruid");
