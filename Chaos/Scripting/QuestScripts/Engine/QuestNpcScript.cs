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

        var talks = questService.GetTalks(source, merchant.Template.TemplateKey);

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
            Subject.AddOption(talk.Quest.Data.Title, "close");
            TalksByOption[Subject.Options[^1]] = talk;
        }
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (optionIndex.HasValue
            && Subject.Options.ElementAtOrDefault(optionIndex.Value - 1) is { } option
            && TalksByOption.TryGetValue(option, out var talk))
            questService.ShowPage(source, Subject.DialogSource, talk);
    }
}
