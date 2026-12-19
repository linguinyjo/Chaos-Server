#region
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.QuestScripts.Engine;

/// <summary>
///     Moves a quest conversation on to its next page. Created by <see cref="QuestService" />, not by script key
/// </summary>
public sealed class QuestPageScript(
    Dialog subject,
    QuestService questService,
    QuestTalk talk,
    int pageIndex) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        if (pageIndex < (talk.Pages.Count - 1))
            questService.ShowPage(
                source,
                Subject.DialogSource,
                talk,
                pageIndex + 1);
        else if (optionIndex.HasValue && (optionIndex.Value <= talk.Choices.Count))
            questService.Choose(
                source,
                Subject.DialogSource,
                talk,
                talk.Choices[optionIndex.Value - 1]);
    }
}
