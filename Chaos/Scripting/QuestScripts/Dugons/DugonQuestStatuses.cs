namespace Chaos.Scripting.QuestScripts.Dugons;

// These are only used to carry over progress from before the dugon quests became quest files. Don't remove them, because
// characters that have them saved can't be loaded without them

public enum WhiteDugonQuestStatus
{
    None = 0,
    Started = 1,
    KilledBat = 2,
    ReturnedToSabonim = 3,
    MeditationCompleted = 4,
    Completed = 5
}

public enum GreenDugonQuestStatus
{
    None = 0,
    Started = 1,
    KilledCrab = 2,
    ReturnedToSabonim = 3,
    MeditationCompleted = 4,
    Completed = 5
}

public enum BlueDugonQuestStatus
{
    None = 0,
    Started = 1,
    KilledTurtle = 2,
    ReturnedToSabonim = 3,
    MeditationCompleted = 4,
    Completed = 5
}
