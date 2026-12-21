namespace Chaos.Scripting.QuestScripts.AJourneyToSuomi;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum AJourneyToSuomiQuestStatus
{
    None = 0,
    FetchFruitShipment = 1,
    ReceivedFruitShipment = 2,
    Completed = 3
}
