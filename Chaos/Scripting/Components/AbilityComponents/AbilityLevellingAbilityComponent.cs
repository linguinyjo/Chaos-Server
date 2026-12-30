using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;

namespace Chaos.Scripting.Components.AbilityComponents;

public struct AbilityLevellingAbilityComponent : IComponent
{
    /// <inheritdoc />
    public void Execute(ActivationContext context, ComponentVars vars)
    {
        if (vars.GetTargets<Creature>().Count == 0) return;
        var options = vars.GetOptions<IAbilityLevellingComponentOptions>();
        if (options.AbilityTemplateKey == null) return;
        if (options.LevelUpRate == null) return;
        var aisling = context.SourceAisling;
        if (aisling == null) return;
        if (options.IsSpell == true) UpdateSpellCount(aisling, options.AbilityTemplateKey, options.LevelUpRate.Value);
        else UpdateSkillCount(aisling, options.AbilityTemplateKey, options.LevelUpRate.Value);
    }

    private static void UpdateSkillCount(Aisling aisling, string abilityTemplateKey, AbilityLevellingRate levelUpRate)
    {
        if (!aisling.SkillBook.TryGetObjectByTemplateKey(abilityTemplateKey, out var skill) ||
            skill.Level >= skill.MaxLevel) return;
        var currentUses = IncrementCounter(aisling, abilityTemplateKey);
        var requiredUses = SkillLevellingConfig.GetSkillRequiredUses(skill.Level, levelUpRate, skill.Template.IsAssail);
        if (currentUses < requiredUses) return;
        aisling.SkillBook.Update(skill.Slot, lSkill => lSkill.Level = (byte)(lSkill.Level + 1));
        ResetCounter(aisling,abilityTemplateKey);
        aisling.SendOrangeBarMessage($"{skill.Template.Name} has improved");
    }
    
    private static void UpdateSpellCount(Aisling aisling, string abilityTemplateKey, AbilityLevellingRate levelUpRate)
    {
        if (!aisling.SpellBook.TryGetObjectByTemplateKey(abilityTemplateKey, out var spell) ||
            spell.Level >= spell.MaxLevel) return;
        var currentUses = IncrementCounter(aisling, abilityTemplateKey);
        var requiredUses = SkillLevellingConfig.GetSpellRequiredUses(spell.Level, levelUpRate);
        if (currentUses < requiredUses) return;
        aisling.SpellBook.Update(spell.Slot, lSpell => lSpell.Level = (byte)(lSpell.Level + 1));
        ResetCounter(aisling, abilityTemplateKey);
        aisling.SendOrangeBarMessage($"{spell.Template.Name} has improved");
    }

    private static int IncrementCounter(Aisling aisling, string abilityTemplateKey)
    {
        aisling.Trackers.Counters.AddOrIncrement(abilityTemplateKey);
        aisling.Trackers.Counters.TryGetValue(abilityTemplateKey, out var value);
        Console.WriteLine($"Updating {abilityTemplateKey} to {value}");
        return value;
    }
    
    private static void ResetCounter(Aisling aisling, string abilityTemplateKey)
    {
        aisling.Trackers.Counters.Set(abilityTemplateKey, 0);
    }
        
    public interface IAbilityLevellingComponentOptions
    {
        AbilityLevellingRate? LevelUpRate { get; init; }
        string? AbilityTemplateKey { get; init; }
        bool? IsSpell { get; init; }
    }
}

public enum AbilityLevellingRate
{
    VerySlow = 1,
    Slow = 2,
    Medium = 3,
    Fast = 4,
    VeryFast = 5,
}

public static class SkillLevellingConfig
{
    private static readonly Dictionary<AbilityLevellingRate, (int baseUses, int incrementPerLevel)>  SkillRate = new()
    {
        // Very Fast: 15,900 uses from level 0 to 100
        { AbilityLevellingRate.VeryFast, (60, 2) },
        // Fast: 19,900 uses from level 0 to 100
        { AbilityLevellingRate.Fast, (100, 2) },
        // Medium: 34,800 uses from level 0 to 100
        { AbilityLevellingRate.Medium, (150, 4) },
        // Slow: 44,800 uses from level 0 to 100
        { AbilityLevellingRate.Slow, (250, 4) },
        // Very Slow: 49,800 uses from level 0 to 100
        { AbilityLevellingRate.VerySlow, (300, 4) }
    };
    
    private static readonly Dictionary<AbilityLevellingRate, (int baseUses, int incrementPerLevel)> AssailRate = new()
    {
        // Very Fast: 198,000 uses from level 1 to 100, 55 hours at one attack per second
        { AbilityLevellingRate.VeryFast, (1600, 8) },
        // Fast: 297,000 uses from level 1 to 100, 82 hours at one attack per second
        { AbilityLevellingRate.Fast, (2400, 12) },
        // Medium: 380,160 uses from level 1 to 100, 106 hours at one attack per second
        { AbilityLevellingRate.Medium, (3040, 16) },
        // Slow: 455,400 uses from level 1 to 100, 126 hours at one attack per second
        { AbilityLevellingRate.Slow, (3600, 20) },
        // Very Slow: 538,560 uses from level 1 to 100, 150 hours at one attack per second
        { AbilityLevellingRate.VerySlow, (4240, 24) }
    };
    
    private static readonly Dictionary<AbilityLevellingRate, (int baseUses, int incrementPerLevel)>  SpellRate = new()
    {
        // Very Fast: 39,800 uses from level 0 to 100
        { AbilityLevellingRate.VeryFast, (200, 4) },
        // Fast: 59,700 uses from level 0 to 100
        { AbilityLevellingRate.Fast, (300, 6) },
        // Medium: 74,700 uses from level 0 to 100
        { AbilityLevellingRate.Medium, (450, 6) },
        // Slow: 104,600 uses from level 0 to 100
        { AbilityLevellingRate.Slow, (650, 8) },
        // Very Slow: 139,500 uses from level 0 to 100
        { AbilityLevellingRate.VerySlow, (900, 10) }
    };

    public static int GetSkillRequiredUses(
        int currentLevel, 
        AbilityLevellingRate rate,
        bool isAssail
    )
    {
        var (baseUses, incrementPerLevel) = isAssail ? AssailRate[rate] : SkillRate[rate];
        return baseUses + (currentLevel * incrementPerLevel);
    }
    
    public static int GetSpellRequiredUses(
        int currentLevel, 
        AbilityLevellingRate rate
    )
    {
        var (baseUses, incrementPerLevel) = SpellRate[rate];
        return baseUses + (currentLevel * incrementPerLevel);
    }
}
