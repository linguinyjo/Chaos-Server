using Chaos.Collections;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Tagor;
using Chaos.Scripting.MapScripts.Abstractions;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.MapScripts;

/// <summary>
///     Puts players without a pass back outside of the fence, whether their time ran out or they jumped over it
/// </summary>
public class WarriorTrainingRoomScript : MapScriptBase
{
    private readonly IIntervalTimer CheckTimer = new IntervalTimer(TimeSpan.FromSeconds(1), false);

    /// <inheritdoc />
    public WarriorTrainingRoomScript(MapInstance subject)
        : base(subject) { }

    /// <inheritdoc />
    public override void Update(TimeSpan delta)
    {
        CheckTimer.Update(delta);

        if (!CheckTimer.IntervalElapsed)
            return;

        foreach (var aisling in Subject.GetEntities<Aisling>()
                                       .ToList())
        {
            if (aisling.IsAdmin || !WarriorTrainingRoom.IsInsideFence(aisling) || WarriorTrainingRoom.GetPass(aisling) is not null)
                continue;

            aisling.WarpTo(WarriorTrainingRoom.OutsidePoint);
            aisling.SendOrangeBarMessage("You have no time left with the training dummies.");
        }
    }
}
