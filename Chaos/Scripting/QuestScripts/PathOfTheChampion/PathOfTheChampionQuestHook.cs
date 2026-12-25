using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheChampion;

/// <summary>
///     Handing Thibault's letter to Aoife turns a warrior into a Champion
/// </summary>
public sealed class PathOfTheChampionQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Champion, "pathOfTheGladiator");
