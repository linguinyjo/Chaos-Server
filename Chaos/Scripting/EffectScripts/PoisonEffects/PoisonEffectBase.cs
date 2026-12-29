using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Abstractions;
using Chaos.Scripting.EffectScripts.Abstractions;
using Chaos.Scripting.EffectScripts.monkEffects;
using Chaos.Time;
using Chaos.Time.Abstractions;

namespace Chaos.Scripting.EffectScripts.PoisonEffects;

/// <summary>
///     Poison takes health every second, but never kills, and stops natural health regeneration (see
///     <see cref="Creature.IsPoisoned" />). The poison of a player takes their Int + Dex and a part of their attack or
///     magic attack every second, whichever variant it is: stronger variants last longer. The poison of a monster takes a
///     part of the target's maximum health. They all have the same icon, so a target can only have one of them at a time
/// </summary>
public abstract class PoisonEffectBase : ContinuousAnimationEffectBase
{
    private const string DAMAGE_KEY = "poisonDamage";

    //+50% at level 100, the same as every other skill and spell
    private const decimal ABILITY_BONUS_PER_LEVEL = 0.005m;

    //how much of the attack or magic attack, whichever is higher, is added to every second
    private const decimal ATTACK_SHARE = 0.25m;

    //how much of the target's maximum health the poison of a monster takes every second
    private const decimal MONSTER_DAMAGE_PCT = 0.03m;

    /// <inheritdoc />
    protected override Animation Animation { get; } = new()
    {
        AnimationSpeed = 100,
        TargetAnimation = 247
    };

    /// <inheritdoc />
    protected override IIntervalTimer AnimationInterval { get; } = new IntervalTimer(TimeSpan.FromMilliseconds(1500));

    /// <inheritdoc />
    protected override IIntervalTimer Interval { get; } = new IntervalTimer(TimeSpan.FromMilliseconds(1000));

    /// <inheritdoc />
    public override byte Icon => 35;

    /// <inheritdoc />
    public override bool ShouldApply(Creature source, Creature target)
    {
        if (!target.Effects.Contains(ScorpionStanceEffect.NAME))
            return base.ShouldApply(source, target);

        (source as Aisling)?.SendActiveMessage("Target is immune to poison.");

        return false;
    }

    /// <inheritdoc />
    public override void PrepareSnapshot(Creature source)
    {
        if (source is not Aisling)
            return;

        var sheet = source.StatSheet;
        var attack = Math.Max(sheet.EffectivePhysicalAttack, sheet.EffectiveMagicAttack);
        var damage = sheet.EffectiveInt + sheet.EffectiveDex + attack * ATTACK_SHARE;
        SetVar(DAMAGE_KEY, Convert.ToInt32(damage * (1 + GetAbilityLevel() * ABILITY_BONUS_PER_LEVEL)));
    }

    private int GetAbilityLevel()
    {
        var script = SourceScript;

        //a trap is as strong as the spell that laid it
        if (script is SubjectiveScriptBase<ReactorTile> trap)
            script = trap.Subject.SourceScript;

        return script switch
        {
            SubjectiveScriptBase<Spell> spell => spell.Subject.Level,
            SubjectiveScriptBase<Skill> skill => skill.Subject.Level,
            _                                 => 0
        };
    }

    /// <inheritdoc />
    protected override void OnIntervalElapsed()
    {
        if (AislingSubject?.IsAdmin == true)
            return;

        var damage = SnapshotVars.Get<int>(DAMAGE_KEY);

        if (damage <= 0)
            damage = Math.Max(1, (int)(Subject.StatSheet.EffectiveMaximumHp * MONSTER_DAMAGE_PCT));

        if (Subject.StatSheet.CurrentHp <= damage)
            return;

        if (Subject.StatSheet.TrySubtractHp(damage))
            AislingSubject?.Client.SendAttributes(StatUpdateType.Vitality);
    }
}
