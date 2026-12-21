using Chaos.Models.World;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.PorteForest;

/// <summary>
///     Where a player is in Data/Configuration/Quests/porteForest/porteForest.json, for the npcs that help along the way
/// </summary>
public static class PorteForestProgress
{
    public const string QUEST = "porteForest";

    /// <summary>
    ///     Torbjorn has told them about the Turuc Pendant, and they haven't killed the mantis yet. Bertil makes tarps for them
    /// </summary>
    public static bool IsInTheDeepWood(QuestService questService, Aisling player)
        => questService.IsAtStep(player, QUEST, "findPendant") || questService.IsAtStep(player, QUEST, "killMantis");

    /// <summary>
    ///     They brought Torbjorn the trent roots, so he tells them what he knows about the forest
    /// </summary>
    public static bool HasPaidTorbjorn(QuestService questService, Aisling player)
        => IsInTheDeepWood(questService, player)
           || questService.IsAtStep(player, QUEST, "meetRennie")
           || questService.HasCompleted(player, QUEST);
}
