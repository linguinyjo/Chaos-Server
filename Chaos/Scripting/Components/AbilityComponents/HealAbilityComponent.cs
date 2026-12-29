#region

using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.FunctionalScripts.Abstractions;

#endregion

namespace Chaos.Scripting.Components.AbilityComponents;

public struct HealAbilityComponent : IComponent
{
    //+50% healing at spell level 100, the same as damage gets
    private const decimal SPELL_BONUS_PER_LEVEL = 0.005m;

    /// <inheritdoc />
    public void Execute(ActivationContext context, ComponentVars vars)
    {
        var options = vars.GetOptions<IHealComponentOptions>();
        var targets = vars.GetTargets<Creature>();
        var sourceScript = vars.GetSourceScript();

        var abilityMultiplier = CalculateAbilityHealMultiplier(context.SourceAisling, options.AbilityTemplateKey);
        foreach (var target in targets)
        {
            var heal = CalculateHeal(
                context.Source,
                target,
                options.BaseHeal,
                options.PctHpHeal,
                options.HealStat,
                options.HealStatMultiplier,
                options.MagicAttackMultiplier,
                abilityMultiplier);

            if (heal <= 0)
                continue;

            options.ApplyHealScript.ApplyHeal(
                context.Source,
                target,
                sourceScript,
                heal);
        }
    }

    private int CalculateHeal(Creature source,
        Creature target,
        int? baseHeal = null,
        decimal? pctHpHeal = null,
        Stat? healStat = null,
        decimal? healStatMultiplier = null,
        decimal? magicAttackMultiplier = null,
        decimal? abilityMultiplier = null
    )
    {
        var finalHeal = baseHeal ?? 0;
        finalHeal += (int)(
            target.StatSheet.EffectiveMaximumHp * (pctHpHeal ?? 0) / 100m
        );

        finalHeal += (int)(
            target.StatSheet.EffectiveMaximumHp * ((pctHpHeal ?? 0) / 100m)
        );

        if (magicAttackMultiplier.HasValue)
        {
            finalHeal += Convert.ToInt32(source.StatSheet.EffectiveMagicAttack * magicAttackMultiplier.Value);
        }

        if (healStat.HasValue)
        {
            finalHeal += Convert.ToInt32(source.StatSheet.GetEffectiveStat(healStat.Value) * (healStatMultiplier ?? 1));
        }

        // The spell level raises the whole heal, stats and magic attack included, as it does for damage
        return abilityMultiplier is > 0
            ? Convert.ToInt32(finalHeal * abilityMultiplier.Value)
            : finalHeal;
    }

    private static decimal CalculateAbilityHealMultiplier(Aisling? aisling, string? abilityTemplateKey)
    {
        if (aisling == null || abilityTemplateKey == null) return 0;
        var level = aisling.SpellBook.TryGetObjectByTemplateKey(abilityTemplateKey, out var spell)
            ? spell.Level
            : (byte)0;
        return 1 + level * SPELL_BONUS_PER_LEVEL;
    }

    public interface IHealComponentOptions
    {
        IApplyHealScript ApplyHealScript { get; init; }
        int? BaseHeal { get; init; }
        Stat? HealStat { get; init; }
        decimal? HealStatMultiplier { get; init; }
        decimal? MagicAttackMultiplier { get; init; }
        decimal? PctHpHeal { get; init; }
        string? AbilityTemplateKey { get; init; }
    }
}