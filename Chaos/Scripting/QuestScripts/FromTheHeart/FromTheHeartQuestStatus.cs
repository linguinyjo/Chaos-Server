namespace Chaos.Scripting.QuestScripts.FromTheHeart;

/// <summary>
///     The progress of players that started From the Heart before it was moved to Data/Configuration/Quests. Do not delete
///     this, or characters that have it saved can no longer be loaded
/// </summary>
public enum FromTheHeartQuestStatus
{
    None = 0,
    SpokenToMarlin = 1,
    SpokenToJean = 2,
    SpokenToFaerie = 3,
    SpokenToMarlinAgain = 4,
    FetchScorpionSting = 5,
    Completed = 6,
}
