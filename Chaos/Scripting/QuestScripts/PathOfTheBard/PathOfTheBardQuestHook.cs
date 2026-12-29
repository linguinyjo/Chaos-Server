using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheBard;

/// <summary>
///     Handing Mioas's letter to Aoife turns a priest into a Bard
/// </summary>
public sealed class PathOfTheBardQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Bard, "pathOfTheBishop");
