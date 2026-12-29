#region
using Chaos.Extensions.Geometry;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.SkillScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.SkillScripts;

/// <summary>
///     Tells a player where they are, and what is in front of them
/// </summary>
public sealed class LookScript(Skill subject, QuestService questService) : SkillScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnUse(ActivationContext context)
    {
        if (context.SourceAisling is not { } aisling)
            return;

        var map = aisling.MapInstance;
        var front = aisling.DirectionalOffset(aisling.Direction);

        var names = map.GetEntitiesAtPoints<Creature>(front)
                       .Where(aisling.CanSee)
                       .Select(creature => creature.Name)
                       .Concat(
                           map.GetEntitiesAtPoints<GroundItem>(front)
                              .Where(aisling.CanSee)
                              .Select(item => item.Item.DisplayName))
                       .ToList();

        var seen = names.Count == 0 ? "nothing" : string.Join(", ", names);
        aisling.SendActiveMessage($"{map.Name}. In front of you: {seen}");

        questService.CompleteStep(aisling, "tutorialBasics", "useLook");
    }
}
