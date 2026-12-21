namespace Chaos.Scripting.QuestScripts.TrainingQuest;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum TrainingQuestStatus
{
    None = 0,
    SpokenToRiona = 1,
    SpokenToVorlof = 2,
    SpokenToDar = 3,
    CompletedDarsRequest = 4,
    FromDarToVorlof = 5,
    SpokenToTorrance = 6,
    CompletedTorrencesRequest = 7,
    Completed = 8
}
