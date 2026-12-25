using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheGladiator;

/// <summary>
///     Handing Colan's letter to Aoife turns a warrior into a Gladiator
/// </summary>
public sealed class PathOfTheGladiatorQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Gladiator, "pathOfTheChampion");
