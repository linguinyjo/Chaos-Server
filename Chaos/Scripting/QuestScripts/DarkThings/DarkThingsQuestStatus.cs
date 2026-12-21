namespace Chaos.Scripting.QuestScripts.DarkThings;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum DarkThingsQuestStatus
{
    None = 0,
    FetchSpidersEye = 1,
    FetchCentipedeGland = 2,
    FetchSpidersSilk = 3,
    FetchBatWing = 4,
    FetchScorpionSting = 5
}
