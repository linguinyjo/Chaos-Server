#region
using Chaos.Common.Utilities;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions;
using Chaos.Extensions.Common;
using Chaos.Models.Panel;
using Chaos.Scripting.ItemScripts.Enchantments.ArmorScripts;
using Chaos.Scripting.ItemScripts.Enchantments.WeaponScripts;
#endregion

namespace Chaos.Utilities;

/// <summary>
///     The rules for enchanting weapons and armor from +1 to +16
/// </summary>
public static class ItemEnchanter
{
    public const int MAX_LEVEL = 16;

    /// <summary>
    ///     Enchanting up to this level never fails
    /// </summary>
    public const int SAFE_LEVEL = 4;

    //the script for +1 is the first one
    private static readonly Action<Item>[] ArmorEnchants =
    [
        item => item.AddScript<EnchantArmor1Script>(),
        item => item.AddScript<EnchantArmor2Script>(),
        item => item.AddScript<EnchantArmor3Script>(),
        item => item.AddScript<EnchantArmor4Script>(),
        item => item.AddScript<EnchantArmor5Script>(),
        item => item.AddScript<EnchantArmor6Script>(),
        item => item.AddScript<EnchantArmor7Script>(),
        item => item.AddScript<EnchantArmor8Script>(),
        item => item.AddScript<EnchantArmor9Script>(),
        item => item.AddScript<EnchantArmor10Script>(),
        item => item.AddScript<EnchantArmor11Script>(),
        item => item.AddScript<EnchantArmor12Script>(),
        item => item.AddScript<EnchantArmor13Script>(),
        item => item.AddScript<EnchantArmor14Script>(),
        item => item.AddScript<EnchantArmor15Script>(),
        item => item.AddScript<EnchantArmor16Script>(),
    ];

    private static readonly Action<Item>[] WeaponEnchants =
    [
        item => item.AddScript<EnchantWeapon1Script>(),
        item => item.AddScript<EnchantWeapon2Script>(),
        item => item.AddScript<EnchantWeapon3Script>(),
        item => item.AddScript<EnchantWeapon4Script>(),
        item => item.AddScript<EnchantWeapon5Script>(),
        item => item.AddScript<EnchantWeapon6Script>(),
        item => item.AddScript<EnchantWeapon7Script>(),
        item => item.AddScript<EnchantWeapon8Script>(),
        item => item.AddScript<EnchantWeapon9Script>(),
        item => item.AddScript<EnchantWeapon10Script>(),
        item => item.AddScript<EnchantWeapon11Script>(),
        item => item.AddScript<EnchantWeapon12Script>(),
        item => item.AddScript<EnchantWeapon13Script>(),
        item => item.AddScript<EnchantWeapon14Script>(),
        item => item.AddScript<EnchantWeapon15Script>(),
        item => item.AddScript<EnchantWeapon16Script>(),
    ];

    /// <summary>
    ///     Enchants an item to its next level, without any chance to fail
    /// </summary>
    public static void AddLevel(Item item)
    {
        var enchants = GetKind(item) switch
        {
            EnchantKind.Armor  => ArmorEnchants,
            EnchantKind.Weapon => WeaponEnchants,
            _                  => throw new InvalidOperationException($"{item.DisplayName} can't be enchanted")
        };

        enchants[GetLevel(item)](item);
    }

    /// <summary>
    ///     What kind of scroll is needed for an item, or null if it can't be enchanted
    /// </summary>
    public static EnchantKind? GetKind(Item item)
        => item.Template.EquipmentType switch
        {
            EquipmentType.Weapon => EnchantKind.Weapon,
            EquipmentType.Armor or EquipmentType.Gauntlet or EquipmentType.Greaves or EquipmentType.Boots or EquipmentType.Shield =>
                EnchantKind.Armor,
            _ => null
        };

    /// <summary>
    ///     The current level of an item, 0 if it isn't enchanted
    /// </summary>
    public static int GetLevel(Item item) => int.TryParse(item.Prefix?.TrimStart('+'), out var level) ? level : 0;

    /// <summary>
    ///     Whether a script on an item is one of its levels (+1 to +16), and not another enchantment such as an element
    /// </summary>
    public static bool IsLevelScript(string scriptKey) => scriptKey.StartsWithI("enchantArmor") || scriptKey.StartsWithI("enchantWeapon");

    /// <summary>
    ///     Whether an attempt to enchant an item to its next level succeeds
    /// </summary>
    public static bool Roll(Item item, int successChance) => (GetLevel(item) < SAFE_LEVEL) || IntegerRandomizer.RollChance(successChance);
}

public enum EnchantKind
{
    Armor,
    Weapon
}
