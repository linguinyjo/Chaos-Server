#region
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.QuestScripts.Engine;

/// <summary>
///     Placed automatically on tiles that are part of a quest
/// </summary>
public sealed class QuestTileScript(ReactorTile subject, QuestService questService) : ReactorTileScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnWalkedOn(Creature source)
    {
        if (source is Aisling aisling)
            questService.OnWalkedOn(aisling, Map.LoadedFromInstanceId, Point);
    }
}
