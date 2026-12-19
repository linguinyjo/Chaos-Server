namespace Chaos.Scripting.QuestScripts.GeneralsOfDarkness;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum GeneralsOfDarknessQuestStatus
{
    None = 0,
    Started = 1,
    SpokenToEdric = 2,
    GatheredTheArmor = 3,
    ScoutMissionAccepted = 4,
    ScoutedTheHearth = 5,
    ReturnedToEdric = 6,
    SlayTheGenerals = 7,
    Completed = 8
}
