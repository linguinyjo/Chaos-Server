namespace Chaos.Scripting.QuestScripts.DevlinsIngredients;

/// <summary>
///     The progress of players that started this quest before it was moved to Data/Configuration/Quests. Do not delete this,
///     or characters that have it saved can no longer be loaded
/// </summary>
public enum DevlinsIngredientsQuestStatus
{
    None = 0,
    FetchRawWax = 1,
    FetchRawHoney = 2,
    OneFinalTask = 3,
    ToShinewood = 4,
    Completed = 5
}
