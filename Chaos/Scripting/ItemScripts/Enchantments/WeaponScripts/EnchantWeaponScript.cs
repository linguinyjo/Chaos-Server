using Chaos.DarkAges.Definitions;
using Chaos.MetaData.ItemMetaData;
using Chaos.Models.Panel;
using Chaos.Models.Templates;
using Chaos.Scripting.ItemScripts.Abstractions;

namespace Chaos.Scripting.ItemScripts.Enchantments.WeaponScripts;

public abstract class EnchantWeaponScriptBase : ItemScriptBase, IEnchantmentScript
{
    private static readonly Dictionary<LevelCircle, int> BaseAttackBonus = new()
    {
        { LevelCircle.One, 3 }, // Levels 1-10
        { LevelCircle.Two, 6 }, // Levels 11-40
        { LevelCircle.Three, 12 }, // Levels 41-70
        { LevelCircle.Four, 16 }, // Levels 71-98
        { LevelCircle.Five, 16 }, // Levels 99+
        { LevelCircle.Six, 20 }, // Master
        { LevelCircle.Seven, 30 } // Advanced Class
    };

    protected EnchantWeaponScriptBase(Item subject) : base(subject)
    {
        Initialize(subject);
    }

    protected abstract int EnchantLevel { get; }

    public static IEnumerable<ItemMetaNode> Mutate(ItemMetaNode node, ItemTemplate template)
    {
        if (node.Name.StartsWith("+")) yield break;
        if (template.Modifiers != null)
            yield return node with
            {
            };
    }

    private void Initialize(Item subject)
    {
        ApplyEnchantment(subject);
    }

    protected void ApplyEnchantment(Item subject)
    {
        UpdateEnchantLevel();
        var bonus = CalculateAttackBonus(subject);

        //staves and other magic weapons get magic attack instead
        if (subject.Template.Modifiers?.MagicAttack > 0)
            subject.Modifiers.MagicAttack += bonus;
        else
            subject.Modifiers.PhysicalAttack += bonus;
    }

    protected void UpdateEnchantLevel()
    {
        Subject.Prefix = $"+{EnchantLevel}";
    }

    protected int CalculateAttackBonus(Item subject)
    {
        var baseBonus = BaseAttackBonus.GetValueOrDefault(subject.LevelCircle, 4);
        if (EnchantLevel > 9)
        {
            baseBonus *= 2;
        }

        return baseBonus;
    }
}

public class EnchantWeapon1Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon1Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 1;
}

public class EnchantWeapon2Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon2Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 2;
}

public class EnchantWeapon3Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon3Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 3;
}

public class EnchantWeapon4Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon4Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 4;
}

public class EnchantWeapon5Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon5Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 5;
}

public class EnchantWeapon6Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon6Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 6;
}

public class EnchantWeapon7Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon7Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 7;
}

public class EnchantWeapon8Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon8Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 8;
}

public class EnchantWeapon9Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon9Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 9;
}

public class EnchantWeapon10Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon10Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 10;
}

public class EnchantWeapon11Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon11Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 11;
}

public class EnchantWeapon12Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon12Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 12;
}

public class EnchantWeapon13Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon13Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 13;
}

public class EnchantWeapon14Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon14Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 14;
}

public class EnchantWeapon15Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon15Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 15;
}

public class EnchantWeapon16Script : EnchantWeaponScriptBase
{
    /// <inheritdoc />
    public EnchantWeapon16Script(Item subject)
        : base(subject)
    {
    }

    protected override int EnchantLevel => 16;
}