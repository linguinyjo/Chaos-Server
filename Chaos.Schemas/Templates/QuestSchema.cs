#region
using System.Text.Json.Serialization;
using Chaos.DarkAges.Definitions;
using Chaos.Geometry;
#endregion

namespace Chaos.Schemas.Templates;

/// <summary>
///     Represents a whole quest: who can start it, what has to be done, what is said along the way, and what is earned
/// </summary>
/// <remarks>
///     Misspelled property names are rejected when the file is loaded, rather than silently ignored
/// </remarks>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestSchema
{
    /// <summary>
    ///     Completing the quest only plays the sound, without the big swirl, even though it leaves a legend mark
    /// </summary>
    public bool NoCompletionAnimation { get; set; }

    /// <summary>
    ///     What happens when the player runs out of time or picks an option that fails the quest. Required if any step has a
    ///     time limit, or any choice has the outcome Fail or Restart
    /// </summary>
    public QuestFailureSchema? Failure { get; set; }

    /// <summary>
    ///     Only for quests that replace an older scripted quest, so that players keep the progress they already made
    /// </summary>
    public QuestProgressImportSchema? ImportProgress { get; set; }

    /// <summary>
    ///     Things worth knowing that aren't steps, such as an item that helps or an npc who can make one, for people reading
    ///     the quest such as on the game data site. The game doesn't show them
    /// </summary>
    public List<QuestNoteSchema> Notes { get; set; } = [];

    /// <summary>
    ///     Defaults to null, meaning the quest can only be completed once
    ///     <br />
    ///     If specified, the quest can be started again this many minutes after it was completed
    /// </summary>
    public int? RepeatAfterMinutes { get; set; }

    /// <summary>
    ///     Defaults to null, meaning the npc doesn't offer the quest until it can be done again
    ///     <br />
    ///     If specified, what the npc that offers a repeatable quest says while the player has to wait before doing it again
    /// </summary>
    public string? RepeatWaitText { get; set; }

    /// <summary>
    ///     What a player needs before the quest is offered to them
    /// </summary>
    public QuestRequirementsSchema Requires { get; set; } = new();

    /// <summary>
    ///     What is given when the last step is completed
    /// </summary>
    public QuestRewardsSchema Rewards { get; set; } = new();

    /// <summary>
    ///     Defaults to null
    ///     <br />
    ///     If specified, the name of a class deriving from QuestHook (without "QuestHook" at the end) that runs custom code
    ///     for this quest
    /// </summary>
    public string? Script { get; set; }

    /// <summary>
    ///     The conversation that offers the quest
    /// </summary>
    [JsonRequired]
    public QuestStartSchema Start { get; set; } = null!;

    /// <summary>
    ///     What the player has to do, in order
    /// </summary>
    [JsonRequired]
    public List<QuestStepSchema> Steps { get; set; } = null!;

    /// <summary>
    ///     A unique id for this quest. This must match the file name. Player progress is saved under this key, so it must not
    ///     change once players have started the quest
    /// </summary>
    [JsonRequired]
    public string TemplateKey { get; set; } = null!;

    /// <summary>
    ///     The name of the quest. This is the text players click on in an npc's menu
    /// </summary>
    [JsonRequired]
    public string Title { get; set; } = null!;
}

/// <summary>
///     What a player needs before a quest is offered to them
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestRequirementsSchema
{
    /// <summary>
    ///     Defaults to empty, meaning any class. If specified, the player must be one of these classes
    /// </summary>
    public List<BaseClass> Classes { get; set; } = [];

    /// <summary>
    ///     The template keys of other quests that must have been completed
    /// </summary>
    public List<string> CompletedQuests { get; set; } = [];

    /// <summary>
    ///     The highest level that can start this quest
    /// </summary>
    public int? MaxLevel { get; set; }

    /// <summary>
    ///     The lowest level that can start this quest
    /// </summary>
    public int? MinLevel { get; set; }
}

/// <summary>
///     The conversation that offers a quest
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestStartSchema
{
    /// <summary>
    ///     What the player can answer to the last page. If empty, the quest starts when the last page is shown
    /// </summary>
    public List<QuestChoiceSchema> Choices { get; set; } = [];

    /// <summary>
    ///     Defaults to null, meaning the first dialog the npc shows
    ///     <br />
    ///     If specified, the template key of the menu that offers the quest, for a quest that is one of the answers in a
    ///     conversation the npc already has
    /// </summary>
    public string? Dialog { get; set; }

    /// <summary>
    ///     The gold the player pays when the quest starts. If they don't have it, the quest doesn't start
    /// </summary>
    public int Gold { get; set; }

    /// <summary>
    ///     Shown in the orange bar when the quest starts
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    ///     Defaults to the title of the quest
    ///     <br />
    ///     If specified, the text of the option in the npc's menu that offers the quest
    /// </summary>
    public string? OptionText { get; set; }

    /// <summary>
    ///     The template key of the merchant that offers the quest
    /// </summary>
    [JsonRequired]
    public string Npc { get; set; } = null!;

    /// <summary>
    ///     What the npc says, one entry per dialog window
    /// </summary>
    [JsonRequired]
    public List<string> Pages { get; set; } = null!;
}

/// <summary>
///     The kinds of thing a quest step can ask for
/// </summary>
public enum QuestStepType
{
    /// <summary>
    ///     Not a valid step. Every step needs a type
    /// </summary>
    None = 0,

    /// <summary>
    ///     Talk to an npc
    /// </summary>
    Talk = 1,

    /// <summary>
    ///     Bring items to an npc, who takes them
    /// </summary>
    Bring = 2,

    /// <summary>
    ///     Kill a number of monsters. Completed by the final kill
    /// </summary>
    Kill = 3,

    /// <summary>
    ///     Walk onto a tile. Completed immediately, or at the end of a conversation if pages are specified
    /// </summary>
    Visit = 4,

    /// <summary>
    ///     Come back to an npc after some time has passed
    /// </summary>
    Wait = 5,

    /// <summary>
    ///     Say something out loud near an npc
    /// </summary>
    Say = 6,

    /// <summary>
    ///     Completed by custom code, through QuestService.CompleteStep
    /// </summary>
    Custom = 7
}

/// <summary>
///     One thing the player has to do
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestStepSchema
{
    /// <summary>
    ///     Kill and Visit: the number of an animation to show on the player when the step is completed
    /// </summary>
    public ushort? Animation { get; set; }

    /// <summary>
    ///     Kill: defaults to true
    ///     <br />
    ///     If false, a kill only counts for the player who did the most damage, and not for the rest of their group
    /// </summary>
    public bool SharedWithGroup { get; set; } = true;

    /// <summary>
    ///     Kill and Visit: the number of the sound to play when the step is completed, if it shouldn't be the usual one
    /// </summary>
    public byte? Sound { get; set; }

    /// <summary>
    ///     What the player can answer to the last page. If empty, the step is completed when the last page is shown
    /// </summary>
    public List<QuestChoiceSchema> Choices { get; set; } = [];

    /// <summary>
    ///     What the player has to do, in a few words, for people reading the quest such as on the game data site. Most useful
    ///     on Custom steps, which code completes. The game doesn't show it
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     Bring: what to bring
    ///     <br />
    ///     Visit: what the player has to carry when they get there, which is taken
    /// </summary>
    public List<QuestItemSchema> Items { get; set; } = [];

    /// <summary>
    ///     A short name for this step, unique within the quest. Player progress is saved under this key, so it must not change
    ///     once players have reached the step
    /// </summary>
    [JsonRequired]
    public string Key { get; set; } = null!;

    /// <summary>
    ///     Visit: the instance id of the map
    /// </summary>
    public string? Map { get; set; }

    /// <summary>
    ///     Shown in the orange bar when the step is completed
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    ///     Bring: defaults to false
    ///     <br />
    ///     If true, the player only has to bring one of the items, picked at random. Pages, reminders and messages of the
    ///     quest can name it with {Item}. A quest can have only one such step
    /// </summary>
    public bool PickOne { get; set; }

    /// <summary>
    ///     Kill: what to kill
    /// </summary>
    public List<QuestMonsterSchema> Monsters { get; set; } = [];

    /// <summary>
    ///     Talk, Bring, Wait and Say: the template key of the merchant
    /// </summary>
    public string? Npc { get; set; }

    /// <summary>
    ///     What is said when the step's goal is met, one entry per dialog window
    /// </summary>
    public List<string> Pages { get; set; } = [];

    /// <summary>
    ///     Say: regular expressions, any of which completes the step. Capital letters are ignored
    /// </summary>
    public List<string> Phrases { get; set; } = [];

    /// <summary>
    ///     What npcs say if the player talks to them before the step's goal is met
    /// </summary>
    public List<QuestReminderSchema> Reminders { get; set; } = [];

    /// <summary>
    ///     Given when this step is completed, in addition to the quest's own rewards
    /// </summary>
    public QuestRewardsSchema? Rewards { get; set; }

    /// <summary>
    ///     Kill: defaults to null
    ///     <br />
    ///     If specified, the monster appears when a player at this step walks onto certain tiles, for monsters that aren't
    ///     normally there
    /// </summary>
    public QuestSummonSchema? Summon { get; set; }

    /// <summary>
    ///     Visit: the tiles that complete the step
    /// </summary>
    public List<Point> Tiles { get; set; } = [];

    /// <summary>
    ///     Defaults to null, meaning no limit
    ///     <br />
    ///     If specified, the player fails and has to start the quest again if the step takes longer than this
    /// </summary>
    public int? TimeLimitMinutes { get; set; }

    /// <summary>
    ///     What kind of step this is
    /// </summary>
    [JsonRequired]
    public QuestStepType Type { get; set; }

    /// <summary>
    ///     Wait: how long the player has to wait
    /// </summary>
    public int? WaitMinutes { get; set; }

    /// <summary>
    ///     Kill: defaults to null, meaning any
    ///     <br />
    ///     If specified, the template key of the weapon to kill with. A kill then counts only for the player who lands the
    ///     killing blow, and only if they hit that monster with nothing else. Others can help, with whatever they like
    /// </summary>
    public string? Weapon { get; set; }
}

/// <summary>
///     What an npc says while a step is not finished yet
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestReminderSchema
{
    /// <summary>
    ///     The template key of the merchant
    /// </summary>
    [JsonRequired]
    public string Npc { get; set; } = null!;

    /// <summary>
    ///     Defaults to null
    ///     <br />
    ///     If specified, the template key of an item the npc gives again if the player no longer has it, such as after dying
    /// </summary>
    public string? ReplaceItem { get; set; }

    /// <summary>
    ///     What the npc says
    /// </summary>
    [JsonRequired]
    public string Text { get; set; } = null!;
}

/// <summary>
///     Something worth knowing about a quest that isn't one of its steps
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestNoteSchema
{
    /// <summary>
    ///     The template keys of items the note is about
    /// </summary>
    public List<string> Items { get; set; } = [];

    /// <summary>
    ///     The template key of a merchant the note is about
    /// </summary>
    public string? Npc { get; set; }

    /// <summary>
    ///     The note
    /// </summary>
    [JsonRequired]
    public string Text { get; set; } = null!;
}

/// <summary>
///     What choosing an option does
/// </summary>
public enum QuestChoiceOutcome
{
    /// <summary>
    ///     The quest moves on
    /// </summary>
    Continue = 0,

    /// <summary>
    ///     Nothing changes. The player can talk to the npc again
    /// </summary>
    Stop = 1,

    /// <summary>
    ///     The player stays on this step, but has to wait for the failure cooldown before trying again
    /// </summary>
    Fail = 2,

    /// <summary>
    ///     The player has to start the whole quest again, after the failure cooldown
    /// </summary>
    Restart = 3
}

/// <summary>
///     Something the player can answer
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestChoiceSchema
{
    /// <summary>
    ///     Defaults to 0
    ///     <br />
    ///     If specified, the gold the player pays for this choice when the step is completed. If they don't have it, nothing
    ///     happens
    /// </summary>
    public int Gold { get; set; }

    /// <summary>
    ///     Given when this choice completes the step, in addition to the step's own rewards
    /// </summary>
    public QuestRewardsSchema? Rewards { get; set; }

    /// <summary>
    ///     What choosing this does
    /// </summary>
    [JsonRequired]
    public QuestChoiceOutcome Outcome { get; set; }

    /// <summary>
    ///     What is said in reply, one entry per dialog window. The outcome takes effect when the last of them is shown
    /// </summary>
    public List<string> Pages { get; set; } = [];

    /// <summary>
    ///     The text of the option
    /// </summary>
    [JsonRequired]
    public string Text { get; set; } = null!;
}

/// <summary>
///     An item to bring
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestItemSchema
{
    /// <summary>
    ///     How many are needed
    /// </summary>
    public int Count { get; set; } = 1;

    /// <summary>
    ///     The chance for each player to receive the item when one of the DroppedBy monsters dies
    /// </summary>
    public int DropChancePct { get; set; } = 100;

    /// <summary>
    ///     The template keys of monsters that give this item when killed, only to players that still need it for this step.
    ///     Every group member on the map receives their own. Leave empty for items that are found some other way
    /// </summary>
    public List<string> DroppedBy { get; set; } = [];

    /// <summary>
    ///     Tiles that give this item when walked on, with the drop chance, only to players that still need it for this step
    /// </summary>
    public QuestPlacesSchema? FoundOn { get; set; }

    /// <summary>
    ///     The template key of the item
    /// </summary>
    [JsonRequired]
    public string Item { get; set; } = null!;

    /// <summary>
    ///     What is given for bringing this item, on top of the rewards of the step. Only for steps that pick one of their
    ///     items, so harder items can be worth more
    /// </summary>
    public QuestRewardsSchema? Rewards { get; set; }
}

/// <summary>
///     Monsters to kill
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestMonsterSchema
{
    /// <summary>
    ///     The template keys of the monsters that count
    /// </summary>
    [JsonRequired]
    public List<string> AnyOf { get; set; } = null!;

    /// <summary>
    ///     How many have to be killed
    /// </summary>
    public int Count { get; set; } = 1;

    /// <summary>
    ///     What these monsters are called when telling the player how many they have killed. Progress is saved under this name
    /// </summary>
    [JsonRequired]
    public string Name { get; set; } = null!;
}

/// <summary>
///     Makes a monster appear for players who have to kill it
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestSummonSchema
{
    /// <summary>
    ///     Where the monster appears
    /// </summary>
    [JsonRequired]
    public Point At { get; set; }

    /// <summary>
    ///     The instance id of the map
    /// </summary>
    [JsonRequired]
    public string Map { get; set; } = null!;

    /// <summary>
    ///     Defaults to null
    ///     <br />
    ///     If specified, shown in the orange bar when the monster appears
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    ///     The template key of the monster. There is only ever one of them on the map, which players can fight together
    /// </summary>
    [JsonRequired]
    public string Monster { get; set; } = null!;

    /// <summary>
    ///     The tiles that make it appear. If it is gone, such as after a restart, walking onto them again brings it back
    /// </summary>
    [JsonRequired]
    public List<Point> Tiles { get; set; } = null!;
}

/// <summary>
///     What a player is given
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestRewardsSchema
{
    /// <summary>
    ///     The amount of experience
    /// </summary>
    public long Experience { get; set; }

    /// <summary>
    ///     The amount of experience at a level, for rewards that grow with the player. Between two levels it rises evenly, starting
    ///     from <see cref="Experience" /> at level 1. After the last one it stays the same. It is never less than
    ///     <see cref="Experience" />
    /// </summary>
    public SortedDictionary<int, long> ExperienceByLevel { get; set; } = [];

    /// <summary>
    ///     The amount of gold. If the player can't hold it, it goes to their bank
    /// </summary>
    public int Gold { get; set; }

    /// <summary>
    ///     Item template keys and amounts. Anything the player can't carry goes to their bank
    /// </summary>
    public Dictionary<string, int> Items { get; set; } = [];

    /// <summary>
    ///     A legend mark to add
    /// </summary>
    public QuestLegendMarkSchema? LegendMark { get; set; }

    /// <summary>
    ///     The template keys of skills to teach
    /// </summary>
    public List<string> Skills { get; set; } = [];

    /// <summary>
    ///     The template keys of spells to teach
    /// </summary>
    public List<string> Spells { get; set; } = [];

    /// <summary>
    ///     Item template keys to take away, such as a quest item that is no longer needed. Every one the player carries is
    ///     taken, and having none doesn't stop the reward
    /// </summary>
    public List<string> TakeItems { get; set; } = [];

    /// <summary>
    ///     Where to send the player
    /// </summary>
    public Location? Teleport { get; set; }
}

/// <summary>
///     A legend mark to add as a reward
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestLegendMarkSchema
{
    /// <summary>
    ///     Defaults to false, meaning a mark the player already has is replaced
    ///     <br />
    ///     If true, a mark the player already has counts up instead, for quests that can be repeated
    /// </summary>
    public bool Accumulate { get; set; }

    /// <summary>
    ///     The color of the mark
    /// </summary>
    [JsonRequired]
    public MarkColor Color { get; set; }

    /// <summary>
    ///     The icon of the mark
    /// </summary>
    [JsonRequired]
    public MarkIcon Icon { get; set; }

    /// <summary>
    ///     A unique id for the mark. If the player already has a mark with this key, it is replaced
    /// </summary>
    [JsonRequired]
    public string Key { get; set; } = null!;

    /// <summary>
    ///     The text of the mark
    /// </summary>
    [JsonRequired]
    public string Text { get; set; } = null!;
}

/// <summary>
///     What happens when a player fails
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestFailureSchema
{
    /// <summary>
    ///     How long the player has to wait before trying again
    /// </summary>
    public int CooldownMinutes { get; set; }

    /// <summary>
    ///     What an npc of this quest says the first time the player talks to them after running out of time
    /// </summary>
    [JsonRequired]
    public string Text { get; set; } = null!;

    /// <summary>
    ///     Defaults to WaitText
    ///     <br />
    ///     If specified, what the npc says instead of WaitText while the player is waiting to try a step again, rather than the
    ///     whole quest
    /// </summary>
    public string? StepWaitText { get; set; }

    /// <summary>
    ///     What the npc says while the player is still waiting to try again
    /// </summary>
    [JsonRequired]
    public string WaitText { get; set; } = null!;
}

/// <summary>
///     Describes how to carry over progress from a scripted quest that tracked its stage with an enum
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestProgressImportSchema
{
    /// <summary>
    ///     The name of the enum the old quest used. The enum itself must not be deleted from the code, or the characters that
    ///     have it saved can no longer be loaded
    /// </summary>
    [JsonRequired]
    public string Enum { get; set; } = null!;

    /// <summary>
    ///     The step of this quest that matches each value of the enum, or "completed"
    /// </summary>
    [JsonRequired]
    public Dictionary<string, string> Stages { get; set; } = null!;
}

/// <summary>
///     Some tiles of a map
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestPlacesSchema
{
    /// <summary>
    ///     Defaults to null, meaning no limit
    ///     <br />
    ///     If specified, how long a player has to wait after picking the item up before they can pick it up here again
    /// </summary>
    public int? CooldownMinutes { get; set; }

    /// <summary>
    ///     The instance id of the map
    /// </summary>
    [JsonRequired]
    public string Map { get; set; } = null!;

    /// <summary>
    ///     The tiles
    /// </summary>
    [JsonRequired]
    public List<Point> Tiles { get; set; } = null!;
}
