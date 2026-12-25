#region
using Chaos.Extensions.Common;
using Chaos.Models.Templates;
using Chaos.Schemas.Templates;
#endregion

namespace Chaos.Services.Quests;

/// <summary>
///     Holds all quests, and knows which npcs, monsters and tiles they involve. The factories use it to attach the quest
///     scripts to those objects, so that their own files don't have to mention any quest
/// </summary>
/// <remarks>
///     Filled by <see cref="QuestLoader" /> when the server starts. It can't load the quests by itself, because reading files
///     depends on the factories, which depend on this
/// </remarks>
public sealed class QuestRegistry
{
    private readonly HashSet<string> ListeningNpcs = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> Monsters = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> Npcs = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> OfferDialogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Quest> QuestLookup = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HashSet<Point>> Tiles = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Everything that was found to be wrong with the quest files
    /// </summary>
    public List<QuestProblem> Problems { get; } = [];

    public IReadOnlyCollection<Quest> Quests => QuestLookup.Values;

    /// <summary>
    ///     Finds the custom code with the given name
    /// </summary>
    public static Type? FindHookType(string? script)
        => script is null
            ? null
            : typeof(QuestHook).LoadImplementations()
                               .FirstOrDefault(type => type.Name.EqualsI($"{script}QuestHook"));

    /// <summary>
    ///     The key of the dialog a merchant shows when clicked, or null if it doesn't show any
    /// </summary>
    public static string? GetFirstDialogKey(MerchantTemplate template)
        => template.ScriptKeys.Contains("showDialog") && template.ScriptVars.TryGetValue("showDialog", out var vars)
            ? vars.Get<string>("dialogKey")
            : null;

    /// <summary>
    ///     The tiles of a map that are part of a quest
    /// </summary>
    public IReadOnlyCollection<Point> GetTiles(string mapInstanceId) => Tiles.TryGetValue(mapInstanceId, out var points) ? points : [];

    public bool InvolvesMonster(string templateKey) => Monsters.Contains(templateKey);

    public bool InvolvesNpc(string templateKey) => Npcs.Contains(templateKey);

    /// <summary>
    ///     Whether or not a quest is offered in this dialog, rather than in the first dialog of its npc
    /// </summary>
    public bool IsOfferDialog(string templateKey) => OfferDialogs.Contains(templateKey);

    /// <summary>
    ///     Whether or not a quest needs to know what players say near the npc
    /// </summary>
    public bool IsListeningNpc(string templateKey) => ListeningNpcs.Contains(templateKey);

    /// <summary>
    ///     Adds a quest. Objects that already exist in the world are not affected
    /// </summary>
    public void Register(Quest quest)
    {
        QuestLookup[quest.Key] = quest;
        Npcs.Add(quest.Data.Start.Npc);

        if (quest.Data.Start.Dialog is not null)
            OfferDialogs.Add(quest.Data.Start.Dialog);

        foreach (var step in quest.Data.Steps)
        {
            if (step.Npc is not null)
            {
                Npcs.Add(step.Npc);

                if (step.Type == QuestStepType.Say)
                    ListeningNpcs.Add(step.Npc);
            }

            Npcs.UnionWith(step.Reminders.Select(reminder => reminder.Npc));
            Monsters.UnionWith(step.Items.SelectMany(item => item.DroppedBy));
            Monsters.UnionWith(step.Monsters.SelectMany(goal => goal.AnyOf));

            if (step.Map is not null)
                AddTiles(step.Map, step.Tiles);

            if (step.Summon is not null)
                AddTiles(step.Summon.Map, step.Summon.Tiles);

            foreach (var place in step.Items.Select(item => item.FoundOn).OfType<QuestPlacesSchema>())
                AddTiles(place.Map, place.Tiles);
        }
    }

    private void AddTiles(string map, IEnumerable<Point> tiles)
    {
        if (!Tiles.TryGetValue(map, out var points))
            Tiles[map] = points = [];

        points.UnionWith(tiles);
    }

    public bool TryGetQuest(string key, [MaybeNullWhen(false)] out Quest quest) => QuestLookup.TryGetValue(key, out quest);
}

/// <summary>
///     Something that is wrong with a quest file
/// </summary>
/// <param name="Quest">
///     The key of the quest
/// </param>
/// <param name="Message">
///     What is wrong
/// </param>
/// <param name="IsError">
///     Whether the quest can't work like this, as opposed to this probably being a mistake
/// </param>
public sealed record QuestProblem(string Quest, string Message, bool IsError = true);
