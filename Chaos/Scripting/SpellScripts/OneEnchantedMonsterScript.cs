using Chaos.DarkAges.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.SpellScripts.Abstractions;

namespace Chaos.Scripting.SpellScripts;

/// <summary>
///     Added to the seun spells: an Enchanter can only have one monster fighting for them at a time. A cast that isn't allowed costs nothing
/// </summary>
public sealed class OneEnchantedMonsterScript(Spell subject) : SpellScriptBase(subject)
{
    /// <inheritdoc />
    public override bool CanUse(SpellContext context)
    {
        if (context.SourceAisling is not { } aisling)
            return true;

        var hasMonster = aisling.MapInstance
                                .GetEntities<Monster>()
                                .Any(
                                    monster => monster.IsAlive
                                               && monster.Effects.Any(
                                                   effect => monster.EnchantedEffects.ContainsI(effect.Name) && aisling.Equals(effect.Source)));

        if (!hasMonster)
            return true;

        aisling.SendOrangeBarMessage("You already have a monster fighting for you.");

        return false;
    }
}
