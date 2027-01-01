#region

using Chaos.Common.Utilities;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Geometry;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.EffectScripts.DisciplineEffects;
using Chaos.Scripting.FunctionalScripts.Abstractions;

#endregion

namespace Chaos.Scripting.Components.AbilityComponents;

public struct DamageAbilityComponent : IComponent
{
    //+50% damage at level 100 for every skill and spell, the same as heals get
    private const decimal ABILITY_BONUS_PER_LEVEL = 0.005m;

    //each point of the damage stat raises weapon damage by this much
    private const decimal WEAPON_BONUS_PER_STAT = 0.005m;

    //assails get twice the weapon bonus, because accuracy means players can't put everything into strength
    private const decimal ASSAIL_WEAPON_BONUS_PER_STAT = 0.01m;

    //the same for magic attack. Monsters get less, so that only players gain from it
    private const decimal PLAYER_MAGIC_BONUS_PER_STAT = 0.01m;
    private const decimal MONSTER_MAGIC_BONUS_PER_STAT = 0.005m;

    /// <inheritdoc />
    public void Execute(ActivationContext context, ComponentVars vars)
    {
        var options = vars.GetOptions<IDamageComponentOptions>();
        var targets = vars.GetTargets<Creature>();
        var sourceScript = vars.GetSourceScript();

        var abilityDamageMultiplier = CalculateAbilityDamageMultiplier(
            context.SourceAisling,
            options.AbilityTemplateKey,
            options.IsSpell);

        var isAssail = context.SourceAisling is { } aisling
                       && options.AbilityTemplateKey is { } templateKey
                       && IsAssail(aisling, templateKey, options.IsSpell);

        foreach (var target in targets)
        {
            var baseDamage = CalculateDamage(context.Source, target, options, abilityDamageMultiplier, isAssail);

            if (baseDamage <= 0) continue;

            if (Dodges(target, options)) continue;

            var isAsleep = target.IsAsleep(out var sleepEffect);
            if (isAsleep) baseDamage *= 2;

            vars.SetBaseDamage(target, baseDamage);

            if (baseDamage <= 0)
                continue;

            var finalDamage = options.ApplyDamageScript.ApplyDamage(
                context.Source,
                target,
                sourceScript,
                baseDamage,
                options.Element);

            vars.SetFinalDamage(target, finalDamage);

            // TODO this probably belongs in its own functional script but i am too lazy to write one for now
            ApplyDurabilityLoss(target);
            if (sleepEffect != null) target.Effects.Dispel(sleepEffect);
        }
    }

    /// <summary>
    /// Calculates the total damage for an attack
    /// </summary>
    private static int CalculateDamage(
        Creature source,
        Creature target,
        IDamageComponentOptions components,
        decimal abilityDamageMultiplier,
        bool isAssail)
    {
        var finalDamage = components.BaseDamage ?? 0;
        finalDamage = CalculateHpDamage(source, finalDamage, components);
        finalDamage = ApplyStatDamage(source, finalDamage, components);
        finalDamage = ApplyWeaponDamage(source, finalDamage, components, isAssail);
        finalDamage = ApplyAbilityMultiplier(finalDamage, abilityDamageMultiplier);
        finalDamage = ApplyDamageModifier(source, finalDamage);
        finalDamage = ApplyDirectionalDamage(source, target, components, finalDamage);
        finalDamage = ApplyDamageReduction(target, finalDamage);
        finalDamage = ApplyDisciplines(source, finalDamage, isAssail);

        return finalDamage;
    }

    /// <summary>
    /// Calculates base damage including percentage HP damage
    /// </summary>
    private static int CalculateHpDamage(Creature source, int currentDamage, IDamageComponentOptions components)
    {
        if (!components.PctHpDamage.HasValue) return currentDamage;
        if (components.PctHpDamage.HasValue)
        {
            currentDamage += (int)(
                source.StatSheet.CurrentHp * ((decimal)components.PctHpDamage / 100m)
            );
        }

        return currentDamage;
    }

    /// <summary>
    /// Applies stat-based damage if a damage stat is specified
    /// </summary>
    private static int ApplyStatDamage(Creature source, int currentDamage, IDamageComponentOptions components)
    {
        if (!components.DamageStat.HasValue) return currentDamage;

        var statValue = source.StatSheet.GetEffectiveStat(components.DamageStat.Value);

        return components.DamageStatMultiplier.HasValue
            ? currentDamage + Convert.ToInt32(statValue * components.DamageStatMultiplier.Value)
            : currentDamage + statValue;
    }

    /// <summary>
    /// Applies damage multiplier from the abilities level
    /// </summary>
    private static int ApplyAbilityMultiplier(int currentDamage, decimal abilityDamageMultiplier)
    {
        return abilityDamageMultiplier > 0
            ? Convert.ToInt32(currentDamage * abilityDamageMultiplier)
            : currentDamage;
    }

    /// <summary>
    /// Applies weapon and magic attack damage
    /// </summary>
    private static int ApplyWeaponDamage(
        Creature source,
        int currentDamage,
        IDamageComponentOptions components,
        bool isAssail)
    {
        decimal statMultiplier = 1;
        decimal magicMultiplier = 1;
        if (components.DamageStat != null)
        {
            var stat = source.StatSheet.GetEffectiveStat(components.DamageStat.Value);
            var bonusPerStat = isAssail ? ASSAIL_WEAPON_BONUS_PER_STAT : WEAPON_BONUS_PER_STAT;
            statMultiplier = 1 + (stat * bonusPerStat);
            magicMultiplier = 1 + (stat * (source is Aisling ? PLAYER_MAGIC_BONUS_PER_STAT : MONSTER_MAGIC_BONUS_PER_STAT));
        }

        // Apply physical attack bonus
        if (components.PAtkMultiplier.HasValue)
        {
            var multiplier = 1 + (components.PAtkMultiplier.Value / 100);
            var weaponDamageBonus = Convert.ToInt32(source.StatSheet.EffectivePhysicalAttack * multiplier);

            currentDamage += Convert.ToInt32(weaponDamageBonus * statMultiplier);
        }

        // Apply magic attack if specified
        if (components.UseMatk.HasValue)
        {
            currentDamage += Convert.ToInt32(
                source.StatSheet.EffectiveMagicAttack * magicMultiplier * (components.MatkMultiplier ?? 1));
        }

        // Apply fist bonus for unarmed Aisling. A shield takes a hand too
        if (source is Aisling aisling &&
            components.FistBonus.HasValue &&
            aisling.Equipment[EquipmentSlot.Weapon] == null &&
            !aisling.HasShieldEquipped())
        {
            currentDamage += Convert.ToInt32(components.FistBonus.Value * statMultiplier);
        }

        return currentDamage;
    }

    /// <summary>
    /// Applies damage modifier from Dmg stat
    /// </summary>
    private static int ApplyDamageModifier(Creature source, int currentDamage)
    {
        if (source.StatSheet.DmgMod == 0) return currentDamage;

        var dmgMultiplier = 1 + (source.StatSheet.DmgMod / 100.0);
        return Convert.ToInt32(currentDamage * dmgMultiplier);
    }

    // From behind == 1.5x, or 2x for an Assassin who knows Backstab, and from the side == 1.25x
    private static int ApplyDirectionalDamage(Creature source, Creature target, IDamageComponentOptions components,
        int finalDamage)
    {
        if (components.IsSpell is true) return finalDamage;
        if (source.Direction == target.Direction)
        {
            var knowsBackstab = (source as Aisling)?.SkillBook.ContainsByTemplateKey("backstab") is true;

            return Convert.ToInt32(finalDamage * (knowsBackstab ? 2 : 1.5));
        }

        var (side1, side2) = target.Direction.GetSideDirections();
        if (source.Direction == side1 || source.Direction == side2)
        {
            return Convert.ToInt32(finalDamage * 1.25);
        }

        return finalDamage;
    }

    private static int ApplyDamageReduction(Creature target, int finalDamage)
    {
        var dr = target.StatSheet.EffectiveDamageReduction;
        if (dr == 0) return finalDamage;
        return (int)(finalDamage * (1 - dr / 100m));
    }

    /// <summary>
    /// Whether the target avoids a skill or assail because of the Shadow Discipline
    /// </summary>
    private static bool Dodges(Creature target, IDamageComponentOptions options)
    {
        if (options.IsSpell is true
            || !target.Effects.Contains(AvoidanceDisciplineEffect.NAME)
            || !DecimalRandomizer.RollChance(AvoidanceDisciplineEffect.DODGE_CHANCE_PCT / 100m))
            return false;

        (target as Aisling)?.SendOrangeBarMessage("You dodge the attack.");

        return true;
    }

    /// <summary>
    /// Applies the disciplines of Disciples that change damage: stronger assails for the attacker
    /// </summary>
    private static int ApplyDisciplines(
        Creature source,
        int finalDamage,
        bool isAssail)
    {
        if (isAssail && source.Effects.Contains(HundredFistsDisciplineEffect.NAME))
            finalDamage += finalDamage * HundredFistsDisciplineEffect.ASSAIL_BONUS_PCT / 100;

        return finalDamage;
    }

    private static decimal CalculateAbilityDamageMultiplier(Aisling? aisling, string? abilityTemplateKey, bool? isSpell)
    {
        if (aisling == null || abilityTemplateKey == null) return 0;
        var level = GetAbilityLevel(aisling, abilityTemplateKey, isSpell);

        return 1 + level * ABILITY_BONUS_PER_LEVEL;
    }

    private static bool IsAssail(Aisling aisling, string abilityTemplateKey, bool? isSpell)
        => isSpell != true
           && aisling.SkillBook.TryGetObjectByTemplateKey(abilityTemplateKey, out var skill)
           && skill.Template.IsAssail;

    private static byte GetAbilityLevel(Aisling aisling, string abilityTemplateKey, bool? isSpell)
    {
        if (isSpell == true)
        {
            return aisling.SpellBook.TryGetObjectByTemplateKey(abilityTemplateKey, out var spell)
                ? spell.Level
                : (byte)0;
        }

        return aisling.SkillBook.TryGetObjectByTemplateKey(abilityTemplateKey, out var skill)
            ? skill.Level
            : (byte)0;
    }


    private static void ApplyDurabilityLoss(Creature target)
    {
        if (target is not Aisling aisling) return;
        foreach (var item in aisling.Equipment)
        {
            if (item.Template.MaxDurability == null) continue;

            item.CurrentDurability -= 1;
            if (item.CurrentDurability <= 0)
            {
                aisling.Equipment.Remove(item.Slot);
                aisling.SendOrangeBarMessage($"Your {item.Template.Name} has been destroyed");
                continue;
            }

            var currentPercentage = (item.CurrentDurability / (float)item.Template.MaxDurability) * 100;

            if (!(currentPercentage <= 10) || item.HasShownLowDurabilityWarning) continue;
            item.HasShownLowDurabilityWarning = true;
            aisling.SendOrangeBarMessage($"Warning: {item.Template.Name} has less than 10% durability remaining!");
        }
    }

    public interface IDamageComponentOptions
    {
        IApplyDamageScript ApplyDamageScript { get; init; }
        int? BaseDamage { get; init; }
        Stat? DamageStat { get; init; }
        decimal? DamageStatMultiplier { get; init; }
        Element? Element { get; init; }
        decimal? PctHpDamage { get; init; }
        decimal? PAtkMultiplier { get; init; }
        bool? UseMatk { get; init; }

        /// <summary>
        ///     How many times magic attack counts, so stronger spells gain more from it. Defaults to 1
        /// </summary>
        decimal? MatkMultiplier => null;

        int? FistBonus { get; init; }
        string? AbilityTemplateKey { get; init; }
        bool? IsSpell { get; init; }
    }
}