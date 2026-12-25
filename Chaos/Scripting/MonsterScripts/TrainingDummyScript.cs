using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.DialogScripts.Tagor;
using Chaos.Scripting.MonsterScripts.Abstractions;

namespace Chaos.Scripting.MonsterScripts;

/// <summary>
///     Never moves, fights back or dies, and can only be targeted from inside of the fence
/// </summary>
public class TrainingDummyScript : MonsterScriptBase
{
    /// <inheritdoc />
    public TrainingDummyScript(Monster subject)
        : base(subject) { }

    /// <inheritdoc />
    public override bool CanBeTargetedBy(Creature source) => source is not Aisling || WarriorTrainingRoom.IsInsideFence(source);

    /// <inheritdoc />
    public override bool CanMove() => false;

    /// <inheritdoc />
    public override bool CanTurn() => false;

    /// <inheritdoc />
    public override void OnDeath() => Subject.StatSheet.SetHealthPct(100);
}
