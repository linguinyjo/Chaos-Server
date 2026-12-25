#region
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.QuestScripts.Engine;

/// <summary>
///     Attached automatically to the first dialog of npcs that are part of a quest. If that dialog is a menu, quests are
///     added to it as options. Otherwise the npc starts talking about the quest straight away
/// </summary>
public sealed class QuestNpcScript(Dialog subject, QuestService questService) : DialogScriptBase(subject)
{
    private readonly Dictionary<DialogOption, QuestTalk> TalksByOption = [];

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (Subject.DialogSource is not Merchant merchant)
            return;

        var npcKey = merchant.Template.TemplateKey;
        var dialogKey = Subject.Template.TemplateKey;

        var talks = dialogKey.EqualsI(QuestRegistry.GetFirstDialogKey(merchant.Template))
            ? questService.GetTalks(source, npcKey)
            : questService.GetOffers(source, npcKey, dialogKey);

        if (talks.Count == 0)
            return;

        if (Subject.Type is not (ChaosDialogType.Menu or ChaosDialogType.DialogMenu))
        {
            if (talks.Count == 1)
            {
                questService.ShowPage(source, merchant, talks[0]);

                return;
            }

            //let the player pick which quest to talk about, or carry on with what the npc would normally say
            Subject.Type = ChaosDialogType.Menu;

            if (!string.IsNullOrEmpty(Subject.NextDialogKey) && !Subject.NextDialogKey.EqualsI("close"))
                Subject.AddOption("Something else", Subject.NextDialogKey);
        }

        foreach (var talk in talks)
        {
            Subject.AddOption(GetOptionText(talk), "close");
            TalksByOption[Subject.Options[^1]] = talk;
        }
    }

    /// <summary>
    ///     An offer can have its own text, such as "Give 2000 coins". Once started, the quest is named by its title
    /// </summary>
    public static string GetOptionText(QuestTalk talk)
        => (talk.Quest.GetStep(talk.Stage) is null ? talk.Quest.Data.Start.OptionText : null) ?? talk.Quest.Data.Title;

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex.HasValue
            && Subject.Options.ElementAtOrDefault(optionIndex.Value - 1) is { } option
            && TalksByOption.TryGetValue(option, out var talk))
            questService.ShowPage(source, Subject.DialogSource, talk);
    }
}
