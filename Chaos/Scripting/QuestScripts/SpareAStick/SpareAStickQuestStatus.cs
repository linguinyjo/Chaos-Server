namespace Chaos.Scripting.QuestScripts.SpareAStick;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum SpareAStickQuestStatus
{
    None = 0,
    Started = 1,
    Completed = 2
}
