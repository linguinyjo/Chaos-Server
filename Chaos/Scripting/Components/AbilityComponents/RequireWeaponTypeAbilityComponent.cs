using Chaos.DarkAges.Definitions;
using Chaos.Common.Utilities;
using Chaos.Models.Data;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;

namespace Chaos.Scripting.Components.AbilityComponents;

public struct RequireWeaponTypeAbilityComponent : IConditionalComponent
{
    /// <inheritdoc />
    public bool Execute(ActivationContext context, ComponentVars vars)
    {
        var options = vars.GetOptions<IRequireWeaponTypeComponentOptions>();
        if (options.WeaponCategory == null) return true;
        var weapon = context.SourceAisling?.Equipment[EquipmentSlot.Weapon];
        return weapon is not null
               && options.WeaponCategory
                         .Split(',', StringSplitOptions.TrimEntries)
                         .Contains(weapon.Template.Category, StringComparer.OrdinalIgnoreCase);
    }

    public interface IRequireWeaponTypeComponentOptions
    {
        /// <summary>
        ///     The category the weapon must have. Several can be separated by commas
        /// </summary>
        string? WeaponCategory { get; init; }
    }
}