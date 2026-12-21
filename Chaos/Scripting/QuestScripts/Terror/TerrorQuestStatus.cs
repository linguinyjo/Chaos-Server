namespace Chaos.Scripting.QuestScripts.Terror;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum TerrorQuestStatus
{
    None = 0,
    GardenStarted = 1,
    GardenSlain = 2,
    AlleyStarted = 3,
    AlleySlain = 4,
    CryptStarted = 5,
    CryptSlain = 6,
    Completed = 9
}
