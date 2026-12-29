using Chaos.Geometry;
using Chaos.Models.World;
using Chaos.Schemas.Templates;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.QuestScripts.DragonScaleSword;

/// <summary>
///     Stepping on the dragon's eye in Shinewood Forest 8 wakes the dragon that guards the Dragon Scale Sword
/// </summary>
public sealed class DragonScaleSwordQuestHook(IMonsterFactory monsterFactory) : QuestHook
{
    private const string DRAGON = "sw8Dragon";

    //just below the dragon's head, outside the ring of the eye
    private static readonly Point WakesAt = new(11, 26);

    /// <inheritdoc />
    public override void OnStepCompleted(Aisling player, QuestStepSchema step)
    {
        if (step.Key != "stepOnTheEye")
            return;

        var map = player.MapInstance;

        //one dragon at a time, so a group stepping on the eye together fights one dragon
        if (map.GetEntities<Monster>()
               .Any(monster => monster.Template.TemplateKey.Equals(DRAGON, StringComparison.OrdinalIgnoreCase)))
            return;

        var dragon = monsterFactory.Create(DRAGON, map, WakesAt);
        map.AddEntity(dragon, WakesAt);
        dragon.Script.OnSpawn();
    }
}
