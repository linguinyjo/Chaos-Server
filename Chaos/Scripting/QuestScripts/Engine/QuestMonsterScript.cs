#region
using Chaos.Models.World;
using Chaos.Scripting.MonsterScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.QuestScripts.Engine;

/// <summary>
///     Attached automatically to monsters that are part of a quest
/// </summary>
public sealed class QuestMonsterScript(Monster subject, QuestService questService) : MonsterScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDeath() => questService.OnMonsterKilled(Subject);
}
