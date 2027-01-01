using Chaos.DarkAges.Definitions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PathOfTheAssassin;

/// <summary>
///     Handing Dislaidir's letter to Aoife turns a rogue into an Assassin
/// </summary>
public sealed class PathOfTheAssassinQuestHook(QuestService questService)
    : ClassPathQuestHook(questService, BaseClass.Assassin, "pathOfTheArcher");
