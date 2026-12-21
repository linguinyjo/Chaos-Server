namespace Chaos.Scripting.QuestScripts.PorteForest;

/// <summary>
///     The progress of players that started Porte Forest before it was moved to Data/Configuration/Quests. Do not delete
///     this, or characters that have it saved can no longer be loaded
/// </summary>
public enum PorteForestQuestStatus
{
    None = 0,
    Started = 1,
    SpokenToTorbjorn = 2,
    DeliveredTheRoots = 3,
    FoundThePendant = 4,
    KilledTheMantis = 5,
    Completed = 6
}

/// <summary>
///     The progress of players that eased the suffering of Porte Forest before it was moved to Data/Configuration/Quests.
///     Do not delete this, or characters that have it saved can no longer be loaded
/// </summary>
public enum EasedSufferingQuestStatus
{
    Started = 0,
    Completed = 1
}
