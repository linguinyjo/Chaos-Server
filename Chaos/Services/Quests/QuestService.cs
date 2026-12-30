#region
using System.Globalization;
using Chaos.Collections;
using Chaos.Common.Utilities;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.Abstractions;
using Chaos.Models.Data;
using Chaos.Models.Legend;
using Chaos.Models.Menu;
using Chaos.Models.Templates;
using Chaos.Models.World;
using Chaos.NLog.Logging.Definitions;
using Chaos.NLog.Logging.Extensions;
using Chaos.Schemas.Templates;
using Chaos.Scripting.DialogScripts;
using Chaos.Scripting.QuestScripts.Engine;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using Chaos.Time;
using Chaos.Utilities;
#endregion

namespace Chaos.Services.Quests;

/// <summary>
///     Runs the quests: keeps track of how far players are, decides what npcs say to them, and gives them their rewards
/// </summary>
/// <remarks>
///     Progress is stored in the player's trackers. The current stage of a quest is the key of a step,
///     <see cref="Quest.NOT_STARTED" /> or <see cref="Quest.COMPLETED" />
/// </remarks>
public sealed class QuestService(
    QuestRegistry registry,
    IDialogFactory dialogFactory,
    IItemFactory itemFactory,
    ISkillFactory skillFactory,
    ISpellFactory spellFactory,
    IMonsterFactory monsterFactory,
    ISimpleCache cache,
    ILogger<QuestService> logger)
{
    private const string DEADLINE = "deadline";
    private const string PICK = "pick";
    private const string REPEAT_AT = "repeatAt";
    private const string RETRY_AT = "retryAt";
    private const string WAIT_UNTIL = "waitUntil";
    private const string PICKED = "pickAgainAt";
    private const byte STEP_COMPLETED_SOUND = 29;

    private readonly ISimpleCache Cache = cache;
    private readonly IDialogFactory DialogFactory = dialogFactory;
    private readonly IItemFactory ItemFactory = itemFactory;
    private readonly ILogger<QuestService> Logger = logger;
    private readonly IMonsterFactory MonsterFactory = monsterFactory;
    private readonly QuestRegistry Registry = registry;
    private readonly ISkillFactory SkillFactory = skillFactory;
    private readonly ISpellFactory SpellFactory = spellFactory;

    #region Progress
    private static string StageKey(Quest quest) => $"quest.{quest.Key}";
    private static string TimeKey(Quest quest, string name) => $"quest.{quest.Key}.{name}";
    private static string KillKey(Quest quest, QuestStepSchema step, QuestMonsterSchema goal) => $"quest.{quest.Key}.{step.Key}.{goal.Name}";

    /// <summary>
    ///     How far a player is in a quest
    /// </summary>
    public string GetStage(Aisling player, Quest quest)
    {
        if (player.Trackers.Tags.TryGetValue(StageKey(quest), out var stage))
        {
            if (stage.EqualsI(Quest.COMPLETED) || stage.EqualsI(Quest.NOT_STARTED) || quest.GetStep(stage) is not null)
                return stage;

            Logger.LogWarning(
                "Aisling {@AislingName} is at step {@Step} of quest {@Quest}, which no longer exists. They have to start again",
                player.Name,
                stage,
                quest.Key);

            SetStage(player, quest, Quest.NOT_STARTED);

            return Quest.NOT_STARTED;
        }

        //carry over progress from the scripted version of this quest
        if (quest.ImportEnum is not null
            && player.Trackers.Enums.TryGetValue(quest.ImportEnum, out var oldStage)
            && quest.Data.ImportProgress!.Stages.TryGetValue(oldStage.ToString(), out var importedStage))
        {
            SetStage(player, quest, importedStage);

            return importedStage;
        }

        return Quest.NOT_STARTED;
    }

    /// <summary>
    ///     How far a player is in the quest with the given key, for scripts that depend on it. A quest that doesn't exist counts
    ///     as not started
    /// </summary>
    public string GetStage(Aisling player, string questKey)
        => Registry.TryGetQuest(questKey, out var quest) ? GetStage(player, quest) : Quest.NOT_STARTED;

    /// <summary>
    ///     Whether or not a player is at the given step of the quest with the given key
    /// </summary>
    public bool IsAtStep(Aisling player, string questKey, string stepKey) => GetStage(player, questKey).EqualsI(stepKey);

    private static void SetStage(Aisling player, Quest quest, string stage)
    {
        //the item picked for a step is kept until that step is over, so that what the npc said stays true
        if (quest.GetStep(stage) is not { PickOne: true })
            player.Trackers.Tags.TryRemove(TimeKey(quest, PICK), out _);

        foreach (var name in (string[])[DEADLINE, REPEAT_AT, RETRY_AT, WAIT_UNTIL])
            player.Trackers.Tags.TryRemove(TimeKey(quest, name), out _);

        foreach (var step in quest.Data.Steps)
            foreach (var goal in step.Monsters)
                player.Trackers.Counters.Remove(KillKey(quest, step, goal), out _);

        player.Trackers.Tags[StageKey(quest)] = stage;

        if (quest.GetStep(stage) is not { } newStep)
            return;

        if (newStep.TimeLimitMinutes.HasValue)
            SetTime(
                player,
                quest,
                DEADLINE,
                newStep.TimeLimitMinutes.Value);

        if (newStep.WaitMinutes.HasValue)
            SetTime(
                player,
                quest,
                WAIT_UNTIL,
                newStep.WaitMinutes.Value);
    }

    private static DateTime? GetTime(Aisling player, Quest quest, string name)
        => player.Trackers.Tags.TryGetValue(TimeKey(quest, name), out var value)
            ? DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            : null;

    private static void SetTime(
        Aisling player,
        Quest quest,
        string name,
        int minutesFromNow)
        => player.Trackers.Tags[TimeKey(quest, name)] = DateTime.UtcNow
                                                                .AddMinutes(minutesFromNow)
                                                                .ToString("O", CultureInfo.InvariantCulture);

    private static bool IsOutOfTime(Aisling player, Quest quest) => GetTime(player, quest, DEADLINE) <= DateTime.UtcNow;

    private static bool IsCoolingDown(Aisling player, Quest quest) => GetTime(player, quest, RETRY_AT) > DateTime.UtcNow;

    private bool CanStart(Aisling player, Quest quest)
    {
        var stage = GetStage(player, quest);

        if (quest.GetStep(stage) is not null)
            return false;

        if (stage.EqualsI(Quest.COMPLETED)
            && (quest.Data.RepeatAfterMinutes is null || (GetTime(player, quest, REPEAT_AT) > DateTime.UtcNow)))
            return false;

        var requires = quest.Data.Requires;
        var level = player.UserStatSheet.Level;

        return (level >= (requires.MinLevel ?? 0))
               && (level <= (requires.MaxLevel ?? int.MaxValue))
               && ((requires.Classes.Count == 0) || requires.Classes.Any(@class => IsOfClass(player, @class)))
               && requires.CompletedQuests.All(key => HasCompleted(player, key))
               && (quest.Hook?.CanStart(player) ?? true);
    }

    /// <summary>
    ///     Whether or not a player is of a class, for a quest. HasClass counts everyone as a Peasant, because anyone can use
    ///     Peasant gear, but a Peasant quest is for players who haven't chosen a path yet
    /// </summary>
    private static bool IsOfClass(Aisling player, BaseClass @class)
        => @class == BaseClass.Peasant ? player.UserStatSheet.BaseClass == BaseClass.Peasant : player.HasClass(@class);

    /// <summary>
    ///     Whether or not a player has completed a quest
    /// </summary>
    public bool HasCompleted(Aisling player, string questKey)
        => Registry.TryGetQuest(questKey, out var quest)
           && GetStage(player, quest)
               .EqualsI(Quest.COMPLETED);

    /// <summary>
    ///     Starts a quest, if the player meets its requirements
    /// </summary>
    public bool Start(Aisling player, Quest quest)
    {
        if (!CanStart(player, quest) || IsCoolingDown(player, quest))
            return false;

        if ((quest.Data.Start.Gold > 0) && !player.TryTakeGold(quest.Data.Start.Gold))
        {
            player.SendOrangeBarMessage($"You need {quest.Data.Start.Gold} gold");

            return false;
        }

        SetStage(player, quest, quest.Data.Steps[0].Key);

        if (quest.Data.Start.Message is not null)
            player.SendOrangeBarMessage(Fill(player, quest, quest.Data.Start.Message));

        quest.Hook?.OnStarted(player);

        return true;
    }

    /// <summary>
    ///     Gives up a quest the player is in the middle of. Progress is lost, and so are the items the quest would have taken
    /// </summary>
    /// <returns>
    ///     Whether or not the player was in the middle of the quest
    /// </returns>
    public bool Abandon(Aisling player, string questKey)
    {
        if (!Registry.TryGetQuest(questKey, out var quest) || quest.GetStep(GetStage(player, quest)) is null)
            return false;

        SetStage(player, quest, Quest.NOT_STARTED);

        var itemKeys = quest.Data.Steps
                            .SelectMany(step => step.Items.Select(item => item.Item).Concat(step.Rewards?.TakeItems ?? []))
                            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var itemKey in itemKeys)
        {
            player.Equipment.RemoveByTemplateKey(itemKey);

            if (player.Inventory.CountOfByTemplateKey(itemKey) is > 0 and var count)
                player.Inventory.RemoveQuantityByTemplateKey(itemKey, count);

            if (player.Bank.FirstOrDefault(item => item.Template.TemplateKey.EqualsI(itemKey)) is { } banked)
                player.Bank.TryWithdraw(banked.DisplayName, banked.Count, out _);
        }

        return true;
    }

    /// <summary>
    ///     Completes a step, if that is the step the player is at. Takes the items the step asked for, gives the rewards, and
    ///     moves the player to the next step or completes the quest
    /// </summary>
    /// <returns>
    ///     Whether or not the step was completed
    /// </returns>
    public bool CompleteStep(Aisling player, string questKey, string stepKey)
        => Registry.TryGetQuest(questKey, out var quest) && CompleteStep(player, quest, stepKey);

    /// <inheritdoc cref="CompleteStep(Aisling, string, string)" />
    public bool CompleteStep(Aisling player, Quest quest, string stepKey)
    {
        if (quest.GetStep(stepKey) is not { } step
            || !GetStage(player, quest)
                .EqualsI(step.Key)
            || IsOutOfTime(player, quest)
            || IsCoolingDown(player, quest)
            || !HasItems(player, quest, step))
            return false;

        var broughtItems = GetRequiredItems(player, quest, step).ToList();

        foreach (var item in broughtItems)
            player.Inventory.RemoveQuantityByTemplateKey(item.Item, item.Count);

        //what the message says may depend on the item that was picked, which is forgotten once the step is over
        var message = step.Message is null ? null : Fill(player, quest, step.Message);
        var nextStage = quest.GetNextStage(step.Key);
        SetStage(player, quest, nextStage);

        foreach (var item in broughtItems)
            GiveRewards(player, item.Rewards);

        GiveRewards(player, step.Rewards);

        if (message is not null)
            player.SendOrangeBarMessage(message);

        quest.Hook?.OnStepCompleted(player, step);

        if (nextStage == Quest.COMPLETED)
            Complete(player, quest);

        return true;
    }

    private void Complete(Aisling player, Quest quest)
    {
        if (quest.Data.RepeatAfterMinutes.HasValue)
            SetTime(
                player,
                quest,
                REPEAT_AT,
                quest.Data.RepeatAfterMinutes.Value);

        GiveRewards(player, quest.Data.Rewards);

        //the big swirl is reserved for quests that leave a legend mark
        if (quest.GivesLegendMark && !quest.Data.NoCompletionAnimation)
            player.SendMajorQuestCompletedAnimation();
        else
            player.SendQuestCompletedSound();

        quest.Hook?.OnCompleted(player);

        Logger.WithTopics(Topics.Entities.Aisling, Topics.Entities.Quest)
              .WithProperty(player)
              .LogInformation("Aisling {@AislingName} completed quest {@Quest}", player.Name, quest.Key);
    }

    private static bool HasItems(Aisling player, Quest quest, QuestStepSchema step)
        => GetRequiredItems(player, quest, step)
            .All(item => player.Inventory.HasCountByTemplateKey(item.Item, item.Count));

    /// <summary>
    ///     What a player has to bring for a step: all of its items, or the one that was picked for them
    /// </summary>
    private static IEnumerable<QuestItemSchema> GetRequiredItems(Aisling player, Quest quest, QuestStepSchema step)
    {
        if (!step.PickOne)
            return step.Items;

        var picked = GetPick(player, quest);

        return step.Items.Where(item => item.Item.EqualsI(picked));
    }

    /// <summary>
    ///     The item picked for the quest's PickOne step. It is picked the first time it is needed, which may be while the npc
    ///     is still offering the quest
    /// </summary>
    private static string? GetPick(Aisling player, Quest quest)
    {
        if (quest.Data.Steps.FirstOrDefault(step => step.PickOne) is not { } step || (step.Items.Count == 0))
            return null;

        if (player.Trackers.Tags.TryGetValue(TimeKey(quest, PICK), out var picked) && step.Items.Any(item => item.Item.EqualsI(picked)))
            return picked;

        picked = step.Items[Random.Shared.Next(step.Items.Count)].Item;
        player.Trackers.Tags[TimeKey(quest, PICK)] = picked;

        return picked;
    }

    /// <summary>
    ///     Puts the name of the picked item in place of {Item}
    /// </summary>
    private string Fill(Aisling player, Quest quest, string text)
    {
        if (!text.Contains("{Item}", StringComparison.OrdinalIgnoreCase) || GetPick(player, quest) is not { } picked)
            return text;

        return text.Replace("{Item}", Cache.Get<ItemTemplate>(picked).Name, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     How much experience a reward gives at a level, see <see cref="QuestRewardsSchema.ExperienceByLevel" />
    /// </summary>
    public static long GetExperience(QuestRewardsSchema rewards, int level)
    {
        (var fromLevel, var from) = (1, rewards.Experience);

        foreach ((var toLevel, var to) in rewards.ExperienceByLevel)
        {
            if (level < toLevel)
                return Math.Max(rewards.Experience, from + (to - from) * (level - fromLevel) / (toLevel - fromLevel));

            (fromLevel, from) = (toLevel, to);
        }

        return Math.Max(rewards.Experience, from);
    }

    private void GiveRewards(Aisling player, QuestRewardsSchema? rewards)
    {
        if (rewards is null)
            return;

        //taken first, so a reward can replace a quest item with another of the same kind
        foreach (var itemKey in rewards.TakeItems)
        {
            player.Equipment.RemoveByTemplateKey(itemKey);

            var count = player.Inventory.CountOfByTemplateKey(itemKey);

            if (count > 0)
                player.Inventory.RemoveQuantityByTemplateKey(itemKey, count);
        }

        foreach ((var itemKey, var count) in rewards.Items)
        {
            var item = ItemFactory.Create(itemKey);

            //an item made for the other gender is left out, so a reward can list a man's and a woman's version
            if (item.Template.Gender is { } gender && !gender.HasFlag(player.Gender))
                continue;

            item.Count = count;
            player.GiveItemOrSendToBank(item);
        }

        if ((rewards.Gold > 0) && !player.TryGiveGold(rewards.Gold))
        {
            player.Bank.AddGold((uint)rewards.Gold);
            player.SendOrangeBarMessage($"{rewards.Gold} gold was sent to your bank");
        }

        foreach (var skillKey in rewards.Skills.Where(key => !player.SkillBook.ContainsByTemplateKey(key)))
            if (ComplexActionHelper.LearnSkill(player, SkillFactory.Create(skillKey)) != ComplexActionHelper.LearnSkillResult.Success)
                LogNoRoom("skill", skillKey);

        foreach (var spellKey in rewards.Spells.Where(key => !player.SpellBook.ContainsByTemplateKey(key)))
        {
            var spell = SpellFactory.Create(spellKey);

            if (ComplexActionHelper.LearnSpell(player, spell, spell.Template.SpellCategory) != ComplexActionHelper.LearnSpellResult.Success)
                LogNoRoom("spell", spellKey);
        }

        if (rewards.LegendMark is { } mark)
        {
            var legendMark = new LegendMark(
                mark.Text,
                mark.Key,
                mark.Icon,
                mark.Color,
                1,
                GameTime.Now);

            if (mark.Accumulate)
                player.Legend.AddOrAccumulate(legendMark);
            else
                player.Legend.AddUnique(legendMark);
        }

        var experience = GetExperience(rewards, player.UserStatSheet.Level);

        if (experience > 0)
            player.GiveExperience(experience);

        if (rewards.Teleport is { } teleport)
            player.TraverseMap(Cache.Get<MapInstance>(teleport.Map), new Point(teleport.X, teleport.Y));

        return;

        void LogNoRoom(string kind, string key)
        {
            player.SendOrangeBarMessage($"You have no room to learn a new {kind}");

            Logger.LogWarning(
                "Aisling {@AislingName} had no room for the {@Kind} {@Key} they earned from a quest",
                player.Name,
                kind,
                key);
        }
    }
    #endregion

    #region Conversations
    /// <summary>
    ///     Everything an npc currently has to say to a player about quests
    /// </summary>
    public List<QuestTalk> GetTalks(Aisling player, string npcKey)
        => Registry.Quests
                   .Select(quest => GetTalk(player, quest, npcKey))
                   .OfType<QuestTalk>()
                   .Where(talk => talk.Quest.Data.Start.Dialog is null || !IsOffer(talk))
                   .ToList();

    /// <summary>
    ///     The quests an npc offers in a certain dialog, rather than in the first one they show
    /// </summary>
    public List<QuestTalk> GetOffers(Aisling player, string npcKey, string dialogKey)
        => Registry.Quests
                   .Where(quest => dialogKey.EqualsI(quest.Data.Start.Dialog))
                   .Select(quest => GetTalk(player, quest, npcKey))
                   .OfType<QuestTalk>()
                   .Where(IsOffer)
                   .ToList();

    private static bool IsOffer(QuestTalk talk) => talk.Quest.GetStep(talk.Stage) is null;

    private QuestTalk? GetTalk(Aisling player, Quest quest, string npcKey)
    {
        var stage = GetStage(player, quest);
        var start = quest.Data.Start;
        var offersQuest = start.Npc.EqualsI(npcKey);

        if (quest.GetStep(stage) is not { } step)
        {
            if (offersQuest
                && quest.Data.RepeatWaitText is not null
                && stage.EqualsI(Quest.COMPLETED)
                && (GetTime(player, quest, REPEAT_AT) > DateTime.UtcNow))
                return Say(quest.Data.RepeatWaitText);

            if (!offersQuest || !CanStart(player, quest))
                return null;

            return IsCoolingDown(player, quest)
                ? Say(quest.Data.Failure!.WaitText)
                : new QuestTalk(
                    quest,
                    stage,
                    start.Pages,
                    start.Choices,
                    QuestChoiceOutcome.Continue);
        }

        var isStepNpc = npcKey.EqualsI(step.Npc);

        var reminder = step.Reminders.FirstOrDefault(reminder => reminder.Npc.EqualsI(npcKey));

        if (offersQuest || isStepNpc || reminder is not null)
        {
            if (IsOutOfTime(player, quest))
                return Say(quest.Data.Failure!.Text, QuestChoiceOutcome.Restart);

            if (IsCoolingDown(player, quest))
                return Say(quest.Data.Failure!.StepWaitText ?? quest.Data.Failure.WaitText);
        }

        var isGoalMet = step.Type switch
        {
            QuestStepType.Talk  => true,
            QuestStepType.Bring => HasItems(player, quest, step),
            QuestStepType.Wait  => !(GetTime(player, quest, WAIT_UNTIL) > DateTime.UtcNow),
            _                   => false
        };

        if (isStepNpc && isGoalMet)
            return ForStep(quest, step);

        return reminder is null
            ? null
            : Say(reminder.Text) with
            {
                ReplaceItem = reminder.ReplaceItem
            };

        QuestTalk Say(string text, QuestChoiceOutcome outcome = QuestChoiceOutcome.Stop)
            => new(
                quest,
                stage,
                [text],
                [],
                outcome);
    }

    private static QuestTalk ForStep(Quest quest, QuestStepSchema step)
        => new(
            quest,
            step.Key,
            step.Pages,
            step.Choices,
            QuestChoiceOutcome.Continue);

    /// <summary>
    ///     Shows a page of a conversation. If it is the last page, the outcome of the conversation takes effect
    /// </summary>
    public void ShowPage(
        Aisling player,
        IDialogSourceEntity source,
        QuestTalk talk,
        int pageIndex = 0)
    {
        var isLastPage = pageIndex == (talk.Pages.Count - 1);
        var hasChoices = isLastPage && (talk.Choices.Count > 0);

        //filled in before the outcome takes effect, which may forget the item that was picked
        var text = Fill(player, talk.Quest, talk.Pages[pageIndex]);

        if (isLastPage && !hasChoices && !TryApplyOutcome(player, source, talk))
            return;

        //the same npc may have the next part to say straight away, such as asking for what the quest was just started for
        var then = isLastPage
                   && !hasChoices
                   && (talk.Outcome == QuestChoiceOutcome.Continue)
                   && source is Merchant merchant
                   && GetTalk(player, talk.Quest, merchant.Template.TemplateKey) is { Outcome: QuestChoiceOutcome.Continue } next
                   && !next.Stage.EqualsI(talk.Stage)
            ? next
            : null;

        var dialog = new Dialog(
            source,
            DialogFactory,
            hasChoices ? ChaosDialogType.Menu : ChaosDialogType.Normal,
            text)
        {
            NextDialogKey = "close"
        };

        if (hasChoices)
            dialog.AddOptions(talk.Choices.Select(choice => (choice.Text, "close")));

        if (!isLastPage || hasChoices)
            ((CompositeDialogScript)dialog.Script).Add(
                new QuestPageScript(
                    dialog,
                    this,
                    talk,
                    pageIndex));
        else if (then is not null)
            ((CompositeDialogScript)dialog.Script).Add(
                new QuestPageScript(
                    dialog,
                    this,
                    then,
                    -1));

        dialog.Display(player);
    }

    /// <summary>
    ///     Continues a conversation after the player picked one of the choices
    /// </summary>
    public void Choose(
        Aisling player,
        IDialogSourceEntity source,
        QuestTalk talk,
        QuestChoiceSchema choice)
    {
        var reply = talk with
        {
            Pages = choice.Pages,
            Choices = [],
            Outcome = choice.Outcome,
            Chosen = choice
        };

        //without a reply the dialog just closes
        if (reply.Pages.Count == 0)
            TryApplyOutcome(player, source, reply);
        else
            ShowPage(player, source, reply);
    }

    private bool TryApplyOutcome(Aisling player, IDialogSourceEntity source, QuestTalk talk)
    {
        var quest = talk.Quest;

        if (talk.Outcome == QuestChoiceOutcome.Stop)
        {
            if (talk.ReplaceItem is not null
                && GetStage(player, quest)
                    .EqualsI(talk.Stage))
                ReplaceLostItem(player, talk.ReplaceItem);

            return true;
        }

        //something else may have changed the quest while this conversation was open
        if (GetStage(player, quest)
            .EqualsI(talk.Stage))
            switch (talk.Outcome)
            {
                case QuestChoiceOutcome.Continue:
                    var isStart = quest.GetStep(talk.Stage) is null;
                    var cost = isStart ? 0 : talk.Chosen?.Gold ?? 0;

                    //a choice that costs gold, such as paying an npc for something, does nothing if the player can't pay
                    if ((cost > 0) && (player.Gold < cost))
                    {
                        player.SendOrangeBarMessage($"You need {cost} gold");
                        player.ActiveDialog.Get()?.Close(player);

                        return true;
                    }

                    var succeeded = isStart ? Start(player, quest) : CompleteStep(player, quest, talk.Stage);

                    if (succeeded)
                    {
                        if (!isStart && talk.Chosen is { } chosen)
                        {
                            if (cost > 0)
                                player.TryTakeGold(cost);

                            GiveRewards(player, chosen.Rewards);
                        }

                        return true;
                    }

                    break;

                case QuestChoiceOutcome.Fail:
                    SetTime(
                        player,
                        quest,
                        RETRY_AT,
                        quest.Data.Failure!.CooldownMinutes);

                    return true;

                case QuestChoiceOutcome.Restart:
                    SetStage(player, quest, Quest.NOT_STARTED);

                    SetTime(
                        player,
                        quest,
                        RETRY_AT,
                        quest.Data.Failure!.CooldownMinutes);

                    return true;
            }

        //for example, the player dropped the items they were asked to bring. say what the npc would say now instead
        if (source is Merchant merchant
            && GetTalk(player, quest, merchant.Template.TemplateKey) is { Outcome: QuestChoiceOutcome.Stop } current)
            ShowPage(player, source, current);
        else
            player.ActiveDialog
                  .Get()
                  ?.Close(player);

        return false;
    }

    /// <summary>
    ///     Gives a player another one of a quest item, unless they still have it in their bag, in their hands or in their bank
    /// </summary>
    private void ReplaceLostItem(Aisling player, string itemKey)
    {
        if (player.Inventory.ContainsByTemplateKey(itemKey)
            || player.Equipment.ContainsByTemplateKey(itemKey)
            || player.Bank.Any(item => item.Template.TemplateKey.EqualsI(itemKey)))
            return;

        var item = ItemFactory.Create(itemKey);
        player.SendOrangeBarMessage($"You were given another {item.DisplayName}");
        player.GiveItemOrSendToBank(item);
    }
    #endregion

    #region Events
    private IEnumerable<(Quest Quest, QuestStepSchema Step)> GetActiveSteps(Aisling player, params QuestStepType[] types)
        => Registry.Quests
                   .Select(quest => (quest, step: quest.GetStep(GetStage(player, quest))))
                   .Where(active => active.step is not null
                                    && types.Contains(active.step.Type)
                                    && !IsOutOfTime(player, active.quest)
                                    && !IsCoolingDown(player, active.quest))
                   .Select(active => (active.quest, active.step!))
                   .ToList();

    /// <summary>
    ///     Called when a monster that is part of a quest dies
    /// </summary>
    /// <remarks>
    ///     The kill belongs to whoever did the most damage, just like experience and loot. Their group shares it, as long as
    ///     they are on the same map
    /// </remarks>
    public void OnMonsterKilled(Monster monster)
    {
        var map = monster.MapInstance;

        var killer = monster.Contribution
                            .OrderByDescending(kvp => kvp.Value)
                            .Select(kvp => map.TryGetEntity<Aisling>(kvp.Key, out var aisling) ? aisling : null)
                            .FirstOrDefault(aisling => aisling is not null);

        if (killer is null)
            return;

        foreach (var player in killer.Group?.ToArray() ?? [killer])
            if (ReferenceEquals(player.MapInstance, map))
                OnMonsterKilled(player, monster.Template.TemplateKey, ReferenceEquals(player, killer));
    }

    private void OnMonsterKilled(Aisling player, string monsterKey, bool isKiller)
    {
        foreach ((var quest, var step) in GetActiveSteps(player, QuestStepType.Bring, QuestStepType.Visit))
            foreach (var item in GetRequiredItems(player, quest, step).Where(item => item.DroppedBy.ContainsI(monsterKey)))
                TryGiveQuestItem(player, item);

        foreach ((var quest, var step) in GetActiveSteps(player, QuestStepType.Kill))
        {
            //these count for whoever lands the killing blow, see OnMonsterSlain
            if (step.Weapon is not null)
                continue;

            if (step.SharedWithGroup || isKiller)
                CountKill(player, quest, step, monsterKey);
        }
    }

    /// <summary>
    ///     Called when a monster that is part of a quest dies, for quests that ask for a certain weapon
    /// </summary>
    /// <param name="slayer">
    ///     The player who landed the killing blow
    /// </param>
    /// <param name="monster">
    ///     The monster that died
    /// </param>
    /// <param name="weaponsUsed">
    ///     The template keys of every weapon that player hit the monster with
    /// </param>
    public void OnMonsterSlain(Aisling slayer, Monster monster, IReadOnlySet<string> weaponsUsed)
    {
        if (!ReferenceEquals(slayer.MapInstance, monster.MapInstance))
            return;

        var monsterKey = monster.Template.TemplateKey;

        foreach ((var quest, var step) in GetActiveSteps(slayer, QuestStepType.Kill))
        {
            if (step.Weapon is null || !step.Monsters.Any(goal => goal.AnyOf.ContainsI(monsterKey)))
                continue;

            if (weaponsUsed.All(weapon => weapon.EqualsI(step.Weapon)))
                CountKill(slayer, quest, step, monsterKey);
            else
                slayer.SendOrangeBarMessage($"That didn't count. Use only the {Cache.Get<ItemTemplate>(step.Weapon).Name}");
        }
    }

    private void CountKill(Aisling player, Quest quest, QuestStepSchema step, string monsterKey)
    {
        foreach (var goal in step.Monsters)
        {
            var key = KillKey(quest, step, goal);

            if (!goal.AnyOf.ContainsI(monsterKey) || player.Trackers.Counters.CounterGreaterThanOrEqualTo(key, goal.Count))
                continue;

            var kills = player.Trackers.Counters.AddOrIncrement(key);
            player.SendOrangeBarMessage($"{goal.Name}: {kills}/{goal.Count}");
        }

        if (step.Monsters.All(goal => player.Trackers.Counters.CounterGreaterThanOrEqualTo(KillKey(quest, step, goal), goal.Count)))
            CompleteWithMessage(player, quest, step);
    }

    /// <summary>
    ///     Gives a player one of the items they have to bring, if they still need more and the drop chance allows it
    /// </summary>
    private bool TryGiveQuestItem(Aisling player, QuestItemSchema item)
    {
        if (player.Inventory.HasCountByTemplateKey(item.Item, item.Count) || !IntegerRandomizer.RollChance(item.DropChancePct))
            return false;

        var drop = ItemFactory.Create(item.Item);
        var name = drop.DisplayName;
        var added = player.Inventory.TryAddToNextSlot(drop);

        player.SendOrangeBarMessage(
            added ? $"{name}: {player.Inventory.CountOfByTemplateKey(item.Item)}/{item.Count}" : $"You have no room for {name}");

        return added;
    }

    /// <summary>
    ///     Called when a player says something near an npc that is part of a quest
    /// </summary>
    public void OnSpoken(Aisling player, Merchant npc, string message)
    {
        foreach ((var quest, var step) in GetActiveSteps(player, QuestStepType.Say))
            if (npc.Template.TemplateKey.EqualsI(step.Npc) && quest.MatchesPhrase(step, message))
            {
                ShowPage(player, npc, ForStep(quest, step));

                return;
            }
    }

    /// <summary>
    ///     Called when a player walks onto a tile that is part of a quest
    /// </summary>
    public void OnWalkedOn(Aisling player, string mapInstanceId, Point point)
    {
        foreach ((var quest, var step) in GetActiveSteps(player, QuestStepType.Bring, QuestStepType.Visit))
            foreach (var item in GetRequiredItems(player, quest, step)
                         .Where(item => item.FoundOn is { } place && mapInstanceId.EqualsI(place.Map) && place.Tiles.Contains(point)))
            {
                //some things, such as a flower, only grow back after a while
                var cooldown = item.FoundOn!.CooldownMinutes;
                var pickKey = $"{PICKED}.{item.Item}";

                if (cooldown.HasValue && (GetTime(player, quest, pickKey) > DateTime.UtcNow))
                {
                    player.SendOrangeBarMessage("Nothing here is ready to pick yet");

                    continue;
                }

                if (TryGiveQuestItem(player, item) && cooldown.HasValue)
                    SetTime(player, quest, pickKey, cooldown.Value);
            }

        foreach ((var quest, var step) in GetActiveSteps(player, QuestStepType.Visit))
        {
            if (!mapInstanceId.EqualsI(step.Map!) || !step.Tiles.Contains(point) || !HasItems(player, quest, step))
                continue;

            if (step.Pages.Count == 0)
                CompleteWithMessage(player, quest, step);
            else
                ShowPage(player, player, ForStep(quest, step));
        }

        //after the visits, because getting here may be what the monster was waiting for
        foreach ((_, var step) in GetActiveSteps(player, QuestStepType.Kill))
            if (step.Summon is { } summon && mapInstanceId.EqualsI(summon.Map) && summon.Tiles.Contains(point))
                Summon(player, summon);
    }

    private void Summon(Aisling player, QuestSummonSchema summon)
    {
        var map = player.MapInstance;

        //one at a time, so players who come together fight the same one
        if (map.GetEntities<Monster>()
               .Any(monster => monster.Template.TemplateKey.EqualsI(summon.Monster)))
            return;

        var monster = MonsterFactory.Create(summon.Monster, map, summon.At);
        map.AddEntity(monster, summon.At);
        monster.Script.OnSpawn();

        if (summon.Message is not null)
            player.SendOrangeBarMessage(summon.Message);
    }

    private void CompleteWithMessage(Aisling player, Quest quest, QuestStepSchema step)
    {
        if (!CompleteStep(player, quest, step.Key))
            return;

        player.Client.SendSound(step.Sound ?? STEP_COMPLETED_SOUND, false);

        if (step.Animation.HasValue)
            player.Animate(
                new Animation
                {
                    AnimationSpeed = 150,
                    TargetAnimation = step.Animation.Value
                });
    }
    #endregion
}

/// <summary>
///     Something an npc has to say about a quest
/// </summary>
/// <param name="Quest">
///     The quest it is about
/// </param>
/// <param name="Stage">
///     The stage the player was at when the conversation started
/// </param>
/// <param name="Pages">
///     What is said, one entry per dialog window
/// </param>
/// <param name="Choices">
///     What the player can answer to the last page
/// </param>
/// <param name="Outcome">
///     If there are no choices, what happens when the last page is shown
/// </param>
public sealed record QuestTalk(
    Quest Quest,
    string Stage,
    IReadOnlyList<string> Pages,
    IReadOnlyList<QuestChoiceSchema> Choices,
    QuestChoiceOutcome Outcome)
{
    /// <summary>
    ///     The choice the player picked, while its reply is shown
    /// </summary>
    public QuestChoiceSchema? Chosen { get; init; }

    /// <summary>
    ///     An item the npc gives again if the player lost it
    /// </summary>
    public string? ReplaceItem { get; init; }
}
