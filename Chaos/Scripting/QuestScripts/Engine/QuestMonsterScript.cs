#region
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.MonsterScripts.Abstractions;
using Chaos.Services.Quests;
#endregion

namespace Chaos.Scripting.QuestScripts.Engine;

/// <summary>
///     Attached automatically to monsters that are part of a quest
/// </summary>
public sealed class QuestMonsterScript(Monster subject, QuestService questService) : MonsterScriptBase(subject)
{
    //what each player has hit this monster with, for quests that ask for a certain weapon
    private readonly Dictionary<uint, HashSet<string>> WeaponsUsed = [];

    /// <inheritdoc />
    public override void OnAttacked(Creature source, int damage, int? aggroOverride)
    {
        if (source is Aisling aisling)
            AddWeapon(aisling);
    }

    /// <inheritdoc />
    public override void OnDeath()
    {
        questService.OnMonsterKilled(Subject);

        //damage over time kills without attacking, so the weapon held now counts as well
        if (Subject.Trackers.LastDamagedBy is Aisling slayer)
            questService.OnMonsterSlain(slayer, Subject, AddWeapon(slayer));
    }

    private HashSet<string> AddWeapon(Aisling aisling)
    {
        if (!WeaponsUsed.TryGetValue(aisling.Id, out var weapons))
            WeaponsUsed[aisling.Id] = weapons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        //bare hands are something else than the weapon, too
        weapons.Add(aisling.Equipment[EquipmentSlot.Weapon]?.Template.TemplateKey ?? string.Empty);

        return weapons;
    }
}
