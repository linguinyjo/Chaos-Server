#region
using System.Text.RegularExpressions;
using Chaos.Schemas.Templates;
#endregion

namespace Chaos.Services.Quests;

/// <summary>
///     A quest that has been loaded and checked
/// </summary>
public sealed class Quest
{
    /// <summary>
    ///     The stage of a player that has finished the quest
    /// </summary>
    public const string COMPLETED = "completed";

    /// <summary>
    ///     The stage of a player that has not started the quest, or has to start again
    /// </summary>
    public const string NOT_STARTED = "notStarted";

    private readonly Dictionary<string, Regex[]> Phrases;
    private readonly Dictionary<string, int> StepIndexes;

    public QuestSchema Data { get; }

    /// <summary>
    ///     Whether or not the quest leaves a mark in the player's legend. The marks of advanced classes don't count, because
    ///     they belong to the class change
    /// </summary>
    public bool GivesLegendMark { get; }

    /// <summary>
    ///     The custom code of this quest, if it has any
    /// </summary>
    public QuestHook? Hook { get; }

    /// <summary>
    ///     The enum the scripted version of this quest used, if there was one
    /// </summary>
    public Type? ImportEnum { get; }

    public string Key => Data.TemplateKey;

    public Quest(QuestSchema data, QuestHook? hook = null)
    {
        Data = data;
        Hook = hook;
        ImportEnum = FindEnum(data.ImportProgress?.Enum);

        GivesLegendMark = data.Steps
                              .SelectMany(step => step.Choices.Select(choice => choice.Rewards).Concat(step.Items.Select(item => item.Rewards)).Append(step.Rewards))
                              .Append(data.Rewards)
                              .Any(rewards => rewards?.LegendMark is not null);

        StepIndexes = data.Steps
                          .Index()
                          .ToDictionary(step => step.Item.Key, step => step.Index, StringComparer.OrdinalIgnoreCase);

        Phrases = data.Steps.ToDictionary(
            step => step.Key,
            step => step.Phrases
                        .Select(phrase => new Regex(phrase, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                        .ToArray(),
            StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Finds an enum of the server by its name
    /// </summary>
    public static Type? FindEnum(string? name)
        => name is null
            ? null
            : typeof(Quest).Assembly
                           .GetTypes()
                           .FirstOrDefault(type => type.IsEnum && (type.Name == name));

    /// <summary>
    ///     The stage that comes after a given stage
    /// </summary>
    public string GetNextStage(string stage)
    {
        if (!StepIndexes.TryGetValue(stage, out var index))
            return Data.Steps[0].Key;

        return (index + 1) < Data.Steps.Count ? Data.Steps[index + 1].Key : COMPLETED;
    }

    /// <summary>
    ///     The step a stage refers to, or null if the quest isn't in progress
    /// </summary>
    public QuestStepSchema? GetStep(string stage) => StepIndexes.TryGetValue(stage, out var index) ? Data.Steps[index] : null;

    /// <summary>
    ///     Whether or not a message contains one of the phrases a step is waiting for
    /// </summary>
    public bool MatchesPhrase(QuestStepSchema step, string message) => Phrases[step.Key].Any(phrase => phrase.IsMatch(message));
}
