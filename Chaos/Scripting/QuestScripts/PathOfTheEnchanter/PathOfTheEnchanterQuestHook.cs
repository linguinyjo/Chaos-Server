using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheEnchanter;

/// <summary>
///     Handing the Fae Princess' letter to Aoife turns a wizard into an Enchanter
/// </summary>
public sealed class PathOfTheEnchanterQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Enchanter, "pathOfTheElementalist");
