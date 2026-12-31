#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.ItemScripts.Abstractions;
#endregion

namespace Chaos.Scripting.ItemScripts;

public class EquipmentScript(Item subject) : ConfigurableItemScriptBase(subject)
{
    public override void OnUse(Aisling source)
    {
        var template = Subject.Template;
        if (!source.IsAlive)
        {
            source.SendOrangeBarMessage("You can't do that");

            return;
        }

        if (template.EquipmentType is null or EquipmentType.NotEquipment)
        {
            source.SendOrangeBarMessage("You can't equip that");

            return;
        }

        if (template.NotMonk && source.HasClass(BaseClass.Monk))
        {
            source.SendOrangeBarMessage("Your class is forbidden from wearing such things");

            return;
        }

        //gender check
        if (template.Gender.HasValue && !template.Gender.Value.HasFlag(source.Gender))
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you");

            return;
        }

        if (template.Class.HasValue && !source.HasClass(template.Class.Value))
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you");

            return;
        }

        if (template.AdvClass.HasValue && (template.AdvClass.Value != source.UserStatSheet.AdvClass))
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you");

            return;
        }

        if (template.Level > source.UserStatSheet.Level)
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you, but you could grow into it");

            return;
        }

        if (template.RequiresMaster && !source.UserStatSheet.Master)
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you, but you could grow into it");

            return;
        }

        if (template.AbilityLevel > source.UserStatSheet.AbilityLevel)
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you, but you could grow into it");

            return;
        }

        if (StatRequired.HasValue
            && StatAmountRequired.HasValue
            && (source.StatSheet.GetBaseStat(StatRequired.Value) < StatAmountRequired.Value))
        {
            source.SendOrangeBarMessage($"{Subject.DisplayName} does not seem to fit you, but you could grow into it");

            return;
        }

        if (!KnowsHowToUse(source, out var missingSkill))
        {
            source.SendOrangeBarMessage($"You must learn {missingSkill} to use that");

            return;
        }

        if (Enum.TryParse<WeaponCategory>(template.Category, true, out var category) 
            && category == WeaponCategory.TwoHanded 
            && source.HasShieldEquipped())
        {
            source.SendOrangeBarMessage("You cannot equip a two-handed weapon while a shield is equipped!");
            return;
        }
        
        if (template.EquipmentType == EquipmentType.Shield && source.HasTwoHandedWeaponEquipped())
        {
            source.SendOrangeBarMessage("You cannot equip a two-handed weapon when a shield is equipped!");
            return;
        }

        source.Equip(template.EquipmentType.Value, Subject);
    }

    /// <summary>
    ///     Bows need Archery, staves need Staff Mastery and musical instruments need Instrumental
    /// </summary>
    private bool KnowsHowToUse(Aisling source, out string missingSkill)
    {
        (missingSkill, string[] keys) = Subject.Template.Category?.ToLowerInvariant() switch
        {
            "bow"   => ("Archery", ["archery"]),
            "staff" => ("Staff Mastery", ["staff_mastery_priest", "staff_mastery_wizard", "staff_mastery_druid"]),
            "harp"  => ("Instrumental", ["instrumental"]),
            _       => (string.Empty, Array.Empty<string>())
        };

        return keys.Length == 0 || keys.Any(source.SkillBook.ContainsByTemplateKey);
    }

    #region ScriptVars
    protected int? StatAmountRequired { get; init; }
    protected Stat? StatRequired { get; init; }
    #endregion
}
