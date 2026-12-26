using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheBishop;

/// <summary>
///     Handing Cormac's letter to Aoife turns a priest into a Bishop
/// </summary>
public sealed class PathOfTheBishopQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Bishop, "pathOfTheBard");
