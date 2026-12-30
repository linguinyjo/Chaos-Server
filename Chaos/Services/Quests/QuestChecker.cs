#region
using System.Text.RegularExpressions;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.Templates;
using Chaos.Schemas.Content;
using Chaos.Schemas.Templates;
using Chaos.Services.Storage.Options;
using Chaos.Storage.Abstractions;
using Microsoft.Extensions.Options;
#endregion

namespace Chaos.Services.Quests;

/// <summary>
///     Checks quest files for mistakes, such as misspelled items, npcs that don't exist, or steps that can't be completed
/// </summary>
public sealed class QuestChecker
{
    private readonly ISimpleCache Cache;
    private readonly IEntityRepository EntityRepository;
    private readonly Lazy<PlacedContent> Placed;

    public QuestChecker(ISimpleCache cache, IEntityRepository entityRepository, IOptions<MapInstanceCacheOptions> mapOptions)
    {
        Cache = cache;
        EntityRepository = entityRepository;
        Placed = new Lazy<PlacedContent>(() => PlacedContent.Load(mapOptions.Value.Directory, entityRepository));
    }

    /// <summary>
    ///     Checks a set of quests, which may refer to each other
    /// </summary>
    public List<QuestProblem> Check(ICollection<QuestSchema> quests)
    {
        var problems = new List<QuestProblem>();

        foreach (var quest in quests)
            try
            {
                new QuestCheck(quest, this, problems).Run();
            } catch (Exception e)
            {
                problems.Add(new QuestProblem(quest.TemplateKey, $"the file can't be checked. {e.GetBaseException().Message}"));
            }

        CheckRequiredQuests(quests, problems);

        return problems;
    }

    /// <summary>
    ///     A quest can start if all quests it requires can start. Anything left over requires something that is missing or
    ///     broken, or is part of a circle of quests that wait for each other
    /// </summary>
    private static void CheckRequiredQuests(ICollection<QuestSchema> quests, List<QuestProblem> problems)
    {
        var brokenQuests = problems.Where(problem => problem.IsError)
                                   .Select(problem => problem.Quest)
                                   .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var waiting = quests.Where(quest => !brokenQuests.Contains(quest.TemplateKey))
                            .ToList();
        var startable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (waiting.FirstOrDefault(quest => quest.Requires.CompletedQuests.All(startable.Contains)) is { } next)
        {
            startable.Add(next.TemplateKey);
            waiting.Remove(next);
        }

        foreach (var quest in waiting)
        {
            var missing = quest.Requires.CompletedQuests.Where(key => !startable.Contains(key));

            problems.Add(
                new QuestProblem(
                    quest.TemplateKey,
                    $"it requires quests that don't exist, are disabled, or in turn require this one: {string.Join(", ", missing)}"));
        }
    }

    /// <summary>
    ///     What is actually present in the world
    /// </summary>
    private sealed record PlacedContent(Dictionary<string, string> MapDirectories, HashSet<string> Npcs, HashSet<string> Monsters)
    {
        public static PlacedContent Load(string directory, IEntityRepository repository)
        {
            var mapDirectories = Directory.EnumerateFiles(directory, "instance.json", SearchOption.AllDirectories)
                                          .Select(path => Path.GetDirectoryName(path)!)
                                          .DistinctBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                                          .ToDictionary(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);

            return new PlacedContent(
                mapDirectories,
                LoadSpawns<MerchantSpawnSchema>("merchants.json", spawn => spawn.MerchantTemplateKey),
                LoadSpawns<MonsterSpawnSchema>("monsters.json", spawn => spawn.MonsterTemplateKey));

            HashSet<string> LoadSpawns<T>(string fileName, Func<T, string> keySelector)
                => mapDirectories.Values
                                 .Select(path => Path.Combine(path, fileName))
                                 .Where(File.Exists)
                                 .SelectMany(path => repository.LoadMany<T>(path))
                                 .Select(keySelector)
                                 .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    }

    private sealed class QuestCheck(QuestSchema quest, QuestChecker checker, List<QuestProblem> problems)
    {
        private void CheckConversation(string where, ICollection<string> pages, ICollection<QuestChoiceSchema> choices)
        {
            if (pages.Concat(choices.SelectMany(choice => choice.Pages))
                     .Any(string.IsNullOrWhiteSpace))
                Error($"{where} has an empty page");

            if (choices.Count == 0)
                return;

            if (pages.Count == 0)
                Error($"{where} has choices, but no pages to show them on");

            if (choices.All(choice => choice.Outcome != QuestChoiceOutcome.Continue))
                Error($"{where} has choices, but none of them has the outcome Continue");

            if (choices.Any(choice => string.IsNullOrWhiteSpace(choice.Text)))
                Error($"{where} has a choice without text");

            if (choices.Any(choice => choice.Outcome is QuestChoiceOutcome.Fail or QuestChoiceOutcome.Restart) && quest.Failure is null)
                Error($"{where} has a choice that fails, but the quest has no \"failure\"");
        }

        private void CheckImport()
        {
            if (quest.ImportProgress is not { } import)
                return;

            if (Quest.FindEnum(import.Enum) is not { } enumType)
            {
                Error($"importProgress uses the enum \"{import.Enum}\", which doesn't exist");

                return;
            }

            foreach ((var value, var stage) in import.Stages)
            {
                if (!Enum.IsDefined(enumType, value))
                    Error($"importProgress uses \"{value}\", which isn't a value of {import.Enum}");

                if (!stage.EqualsI(Quest.COMPLETED) && !quest.Steps.Any(step => step.Key.EqualsI(stage)))
                    Error($"importProgress uses the step \"{stage}\", which doesn't exist");
            }
        }

        private void CheckMonster(string where, string key)
        {
            if (CheckTemplate<MonsterTemplate>(where, "monster", key) && !checker.Placed.Value.Monsters.Contains(key))
                Warn($"{where} uses the monster \"{key}\", which isn't in any map's monsters.json");
        }

        private void CheckNpc(string where, string? key)
        {
            if (key is null)
            {
                Error($"{where} needs an npc");

                return;
            }

            if (!CheckTemplate<MerchantTemplate>(where, "npc", key))
                return;

            if (!checker.Placed.Value.Npcs.Contains(key))
                Warn($"{where} uses the npc \"{key}\", who isn't in any map's merchants.json");

            var dialogKey = QuestRegistry.GetFirstDialogKey(checker.Cache.Get<MerchantTemplate>(key));

            if (dialogKey is null)
                Error($"{where} uses the npc \"{key}\", who doesn't show a dialog when clicked");
            else
                CheckTemplate<DialogTemplate>($"{where}'s npc \"{key}\"", "dialog", dialogKey);
        }

        private void CheckPoints(string where, string map, IEnumerable<Point> points)
        {
            if (!checker.Placed.Value.MapDirectories.TryGetValue(map, out var directory))
            {
                Error($"{where} uses the map \"{map}\", which doesn't exist");

                return;
            }

            var instance = checker.EntityRepository.Load<MapInstanceSchema>(Path.Combine(directory, "instance.json"));
            var template = checker.Cache.Get<MapTemplate>(instance.TemplateKey);

            foreach (var point in points)
                if (!template.IsWithinMap(point))
                    Error($"{where} uses {point} on \"{map}\", which is outside the map");
                else if (template.IsWall(point))
                    Error($"{where} uses {point} on \"{map}\", which is a wall");
        }

        private void CheckPositive(string where, int value)
        {
            if (value < 1)
                Error($"{where} must be at least 1, but is {value}");
        }

        private void CheckRewards(string where, QuestRewardsSchema? rewards)
        {
            if (rewards is null)
                return;

            where = $"the reward of {where}";

            if ((rewards.Experience < 0) || (rewards.Gold < 0))
                Error($"{where} has negative experience or gold");

            foreach ((var level, var experience) in rewards.ExperienceByLevel)
                if ((level < 2) || (experience < 0))
                    Error($"{where} has a wrong experienceByLevel: level {level}, {experience} experience. Levels start at 2");

            foreach ((var item, var count) in rewards.Items)
            {
                CheckTemplate<ItemTemplate>(where, "item", item);
                CheckPositive($"{where}'s amount of \"{item}\"", count);
            }

            foreach (var skill in rewards.Skills)
                CheckTemplate<SkillTemplate>(where, "skill", skill);

            foreach (var spell in rewards.Spells)
                CheckTemplate<SpellTemplate>(where, "spell", spell);

            foreach (var item in rewards.TakeItems)
                CheckTemplate<ItemTemplate>(where, "item to take", item);

            if (rewards.Teleport is { } teleport)
                CheckPoints(where, teleport.Map, [new Point(teleport.X, teleport.Y)]);
        }

        private void CheckStep(QuestStepSchema step)
        {
            var where = $"step \"{step.Key}\"";
            var needsNpc = step.Type is QuestStepType.Talk or QuestStepType.Bring or QuestStepType.Wait or QuestStepType.Say;

            if (string.IsNullOrWhiteSpace(step.Key) || step.Key.EqualsI(Quest.COMPLETED) || step.Key.EqualsI(Quest.NOT_STARTED))
                Error($"a step can't be called \"{step.Key}\"");

            CheckConversation(where, step.Pages, step.Choices);
            CheckRewards(where, step.Rewards);

            foreach (var choice in step.Choices)
            {
                CheckRewards($"{where}'s choice \"{choice.Text}\"", choice.Rewards);

                if (choice.Gold < 0)
                    Error($"{where}'s choice \"{choice.Text}\" costs less than no gold");
            }

            foreach (var reminder in step.Reminders)
            {
                CheckNpc($"{where}'s reminder", reminder.Npc);

                if (reminder.ReplaceItem is not null)
                    CheckTemplate<ItemTemplate>($"{where}'s reminder", "item", reminder.ReplaceItem);
            }

            if (step.TimeLimitMinutes.HasValue)
            {
                CheckPositive($"{where}'s timeLimitMinutes", step.TimeLimitMinutes.Value);

                if (quest.Failure is null)
                    Error($"{where} has a time limit, but the quest has no \"failure\"");
            }

            if (needsNpc)
            {
                CheckNpc(where, step.Npc);

                if (step.Pages.Count == 0)
                    Error($"{where} needs at least one page");
            }

            CheckUnused(step.Npc is not null, "npc", needsNpc);
            CheckUnused(step.Pages.Count > 0, "pages", needsNpc || (step.Type == QuestStepType.Visit));
            CheckUnused(step.Items.Count > 0, "items", step.Type is QuestStepType.Bring or QuestStepType.Visit);
            CheckUnused(step.Monsters.Count > 0, "monsters", step.Type == QuestStepType.Kill);
            CheckUnused(step.Phrases.Count > 0, "phrases", step.Type == QuestStepType.Say);
            CheckUnused(step.WaitMinutes.HasValue, "waitMinutes", step.Type == QuestStepType.Wait);
            CheckUnused(step.Map is not null, "map", step.Type == QuestStepType.Visit);
            CheckUnused(step.Tiles.Count > 0, "tiles", step.Type == QuestStepType.Visit);
            CheckUnused(step.Sound.HasValue, "sound", step.Type is QuestStepType.Kill or QuestStepType.Visit);
            CheckUnused(step.Animation.HasValue, "animation", step.Type is QuestStepType.Kill or QuestStepType.Visit);
            CheckUnused(!step.SharedWithGroup, "sharedWithGroup", step.Type == QuestStepType.Kill);
            CheckUnused(step.PickOne, "pickOne", step.Type == QuestStepType.Bring);
            CheckUnused(step.Weapon is not null, "weapon", step.Type == QuestStepType.Kill);

            CheckUnused(step.Summon is not null, "summon", step.Type == QuestStepType.Kill);

            if (step.Weapon is not null)
                CheckTemplate<ItemTemplate>(where, "weapon", step.Weapon);

            foreach (var item in step.Items)
            {
                CheckTemplate<ItemTemplate>(where, "item", item.Item);
                CheckRewards($"{where}'s item \"{item.Item}\"", item.Rewards);

                if (item.Rewards is not null && !step.PickOne)
                    Error($"{where}'s item \"{item.Item}\" has its own rewards, which needs pickOne");

                CheckPositive($"{where}'s amount of \"{item.Item}\"", item.Count);

                if (item.DropChancePct is < 1 or > 100)
                    Error($"{where}'s item \"{item.Item}\" has a drop chance of {item.DropChancePct}%");

                foreach (var monster in item.DroppedBy)
                    CheckMonster(where, monster);

                if (item.FoundOn is { } place)
                    CheckPoints($"{where}'s item \"{item.Item}\"", place.Map, place.Tiles);
            }

            switch (step.Type)
            {
                case QuestStepType.Talk:
                    break;

                case QuestStepType.Bring:
                    if (step.Items.Count == 0)
                        Error($"{where} doesn't say which items to bring");

                    if (!step.Reminders.Any(reminder => reminder.Npc.EqualsI(step.Npc)))
                        Error($"{where} needs a reminder from \"{step.Npc}\", for players who don't have the items yet");

                    if (step.PickOne && (step.Items.Count < 2))
                        Error($"{where} picks one of its items, but has fewer than two");

                    break;

                case QuestStepType.Kill:
                    if (step.Monsters.Count == 0)
                        Error($"{where} doesn't say what to kill");

                    if (step.Monsters
                            .DistinctBy(goal => goal.Name, StringComparer.OrdinalIgnoreCase)
                            .Count()
                        < step.Monsters.Count)
                        Error($"{where} has two goals with the same name");

                    foreach (var goal in step.Monsters)
                    {
                        CheckPositive($"{where}'s amount of \"{goal.Name}\"", goal.Count);

                        if (goal.AnyOf.Count == 0)
                            Error($"{where}'s goal \"{goal.Name}\" doesn't list any monsters");

                        foreach (var monster in goal.AnyOf)
                            if (monster.EqualsI(step.Summon?.Monster))
                                CheckTemplate<MonsterTemplate>(where, "monster", monster);
                            else
                                CheckMonster(where, monster);
                    }

                    if (step.Summon is { } summon)
                    {
                        if (!step.Monsters.Any(goal => goal.AnyOf.ContainsI(summon.Monster)))
                            Error($"{where} summons \"{summon.Monster}\", which isn't one of the monsters to kill");

                        if (summon.Tiles.Count == 0)
                            Error($"{where} summons a monster, but no tile makes it appear");

                        CheckPoints(where, summon.Map, summon.Tiles.Append(summon.At));
                    }

                    break;

                case QuestStepType.Visit:
                    if (step.Map is null || (step.Tiles.Count == 0))
                        Error($"{where} needs a map and at least one tile");
                    else
                        CheckPoints(where, step.Map, step.Tiles);

                    break;

                case QuestStepType.Wait:
                    CheckPositive($"{where}'s waitMinutes", step.WaitMinutes ?? 0);

                    break;

                case QuestStepType.Say:
                    if (step.Phrases.Count == 0)
                        Error($"{where} doesn't list any phrases");

                    foreach (var phrase in step.Phrases)
                        try
                        {
                            _ = new Regex(phrase);
                        } catch (ArgumentException)
                        {
                            Error($"{where} has a phrase that isn't a valid regular expression: {phrase}");
                        }

                    break;

                case QuestStepType.Custom:
                    break;

                default:
                    Error($"{where} needs a type");

                    break;
            }

            return;

            void CheckUnused(bool isSpecified, string property, bool isUsed)
            {
                if (isSpecified && !isUsed)
                    Error($"{where} has \"{property}\", but {step.Type} steps don't use that");
            }
        }

        private bool CheckTemplate<T>(string where, string kind, string key)
        {
            try
            {
                checker.Cache.Get<T>(key);

                return true;
            } catch (FileNotFoundException)
            {
                Error($"{where} uses the {kind} \"{key}\", which doesn't exist");
            } catch (Exception e)
            {
                Error($"{where} uses the {kind} \"{key}\", which can't be loaded. {e.GetBaseException().Message}");
            }

            return false;
        }

        private void Error(string message) => problems.Add(new QuestProblem(quest.TemplateKey, message));

        public void Run()
        {
            if (quest.Requires.MinLevel > quest.Requires.MaxLevel)
                Error("the minimum level is higher than the maximum level");

            if (quest.RepeatAfterMinutes < 0)
                Error("repeatAfterMinutes is negative");

            if (quest.RepeatWaitText is not null && quest.RepeatAfterMinutes is null)
                Error("it has repeatWaitText, but can't be repeated");

            if (quest.Steps.Count(step => step.PickOne) > 1)
                Error("more than one step picks an item, so {Item} wouldn't know which one to name");

            if (quest.Failure?.CooldownMinutes < 0)
                Error("the failure cooldown is negative");

            if (quest.Script is not null && QuestRegistry.FindHookType(quest.Script) is null)
                Error($"the script \"{quest.Script}\" doesn't exist");

            if (quest.Start.Pages.Count == 0)
                Error("the start needs at least one page");

            if (quest.Start.Gold < 0)
                Error("the start costs a negative amount of gold");

            if (quest.Steps.Count == 0)
                Error("it has no steps");

            foreach (var group in quest.Steps
                                       .GroupBy(step => step.Key, StringComparer.OrdinalIgnoreCase)
                                       .Where(group => group.Count() > 1))
                Error($"it has more than one step called \"{group.Key}\"");

            CheckNpc("the start", quest.Start.Npc);

            if (quest.Start.Dialog is not null
                && CheckTemplate<DialogTemplate>("the start", "dialog", quest.Start.Dialog)
                && checker.Cache.Get<DialogTemplate>(quest.Start.Dialog).Type is not (ChaosDialogType.Menu or ChaosDialogType.DialogMenu))
                Error($"the start uses the dialog \"{quest.Start.Dialog}\", which isn't a menu");

            CheckConversation("the start", quest.Start.Pages, quest.Start.Choices);
            CheckRewards("the quest", quest.Rewards);

            foreach (var note in quest.Notes)
            {
                if (string.IsNullOrWhiteSpace(note.Text))
                    Error("a note has no text");

                if (note.Npc is not null)
                    CheckTemplate<MerchantTemplate>("a note", "npc", note.Npc);

                foreach (var item in note.Items)
                    CheckTemplate<ItemTemplate>("a note", "item", item);
            }

            foreach (var step in quest.Steps)
                CheckStep(step);

            CheckImport();
        }

        private void Warn(string message) => problems.Add(new QuestProblem(quest.TemplateKey, message, false));
    }
}
