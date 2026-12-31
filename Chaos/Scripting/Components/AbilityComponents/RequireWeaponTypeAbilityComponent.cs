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
        var category = context.SourceAisling?.Equipment[EquipmentSlot.Weapon]?.Template.Category;

        if (category is not null && Includes(options.ExcludedWeaponCategory, category))
            return false;

        return options.WeaponCategory is null || (category is not null && Includes(options.WeaponCategory, category));
    }

    private static bool Includes(string? categories, string category)
        => categories?.Split(',', StringSplitOptions.TrimEntries)
                     .Contains(category, StringComparer.OrdinalIgnoreCase)
           ?? false;

    public interface IRequireWeaponTypeComponentOptions
    {
        /// <summary>
        ///     The category the weapon must have. Several can be separated by commas
        /// </summary>
        string? WeaponCategory { get; init; }

        /// <summary>
        ///     The categories the weapon can't have, such as ranged weapons for a normal assail. Separated by commas
        /// </summary>
        string? ExcludedWeaponCategory => null;
    }
}