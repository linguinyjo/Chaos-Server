using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheElementalist;

/// <summary>
///     Handing Chandra's letter to Aoife turns a wizard into an Elementalist
/// </summary>
public sealed class PathOfTheElementalistQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Elementalist, "pathOfTheEnchanter");
