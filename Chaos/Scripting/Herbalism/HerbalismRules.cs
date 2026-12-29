#region
using Chaos.Common.Utilities;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions;
using Chaos.Extensions.Geometry;
using Chaos.Models.Legend;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.ReactorTileScripts;
using Chaos.Services.Factories.Abstractions;
using Chaos.Time;
#endregion

namespace Chaos.Scripting.Herbalism;

/// <summary>
///     Making remedies out of plants. Anyone who knows Herbal Lore can do it, whatever their class is now
/// </summary>
public static class HerbalismRules
{
    public const string SKILL_NAME = "Herbal Lore";
    public const string GLOVE = "clothGlove";
    public const string LEGEND_KEY = "herbalist";

    private const int ASSISTANT_BONUS = 15;
    private const decimal BONUS_PER_SKILL_LEVEL = 0.3m;
    private const int MAX_SUCCESS_CHANCE = 95;
    private const int LEGEND_MARK_CHANCE = 25;
    private const byte SUCCESS_SOUND = 29;

    private static readonly TimeSpan RegrowTime = TimeSpan.FromMinutes(5);

    public static bool KnowsHerbalLore(Aisling aisling) => aisling.SkillBook.Contains(SKILL_NAME);

    public static bool WearsGlove(Aisling aisling)
        => IsGlove(aisling.Equipment[EquipmentSlot.LeftGaunt]) || IsGlove(aisling.Equipment[EquipmentSlot.RightGaunt]);

    /// <summary>
    ///     The plant the player is standing at
    /// </summary>
    public static HerbPlant? GetPlant(Aisling aisling)
        => aisling.MapInstance
                  .GetDistinctReactorsAtPoint(aisling)
                  .Select(reactor => reactor.Script.As<HerbPlantScript>())
                  .FirstOrDefault(script => script is not null)
                  ?.Plant;

    public static bool HasRegrown(Aisling aisling) => !aisling.Trackers.TimedEvents.HasActiveEvent(GetRegrowKey(aisling), out _);

    /// <summary>
    ///     Someone from the player's group who stands right next to them
    /// </summary>
    public static bool HasAssistant(Aisling aisling)
        => aisling.Group?.Any(
               member => !member.Equals(aisling)
                         && member.IsAlive
                         && (member.MapInstance == aisling.MapInstance)
                         && (member.ManhattanDistanceFrom(aisling) <= 1))
           == true;

    public static int GetSuccessChance(Aisling aisling, HerbPlant plant)
    {
        var chance = plant.SuccessChance;

        if (aisling.SkillBook.TryGetObject(SKILL_NAME, out var skill))
            chance += (int)(skill.Level * BONUS_PER_SKILL_LEVEL);

        if (HasAssistant(aisling))
            chance += ASSISTANT_BONUS;

        return Math.Min(chance, MAX_SUCCESS_CHANCE);
    }

    /// <summary>
    ///     Uses up the ingredient and the plant, and makes the remedy if the player is lucky. Everything else has to be checked before
    /// </summary>
    /// <returns>
    ///     The remedy, or null if the attempt failed
    /// </returns>
    public static Item? TryMakeRemedy(Aisling aisling, HerbPlant plant, IItemFactory itemFactory)
    {
        aisling.Inventory.RemoveQuantityByTemplateKey(plant.Ingredient, 1);
        aisling.Trackers.TimedEvents.AddEvent(GetRegrowKey(aisling), RegrowTime, true);

        if (!IntegerRandomizer.RollChance(GetSuccessChance(aisling, plant)))
            return null;

        var remedy = itemFactory.Create(plant.Remedy);
        aisling.GiveItemOrSendToBank(remedy);
        aisling.Client.SendSound(SUCCESS_SOUND, false);
        ImproveSkill(aisling);

        if (IntegerRandomizer.RollChance(LEGEND_MARK_CHANCE))
            aisling.Legend.AddOrAccumulate(
                new LegendMark(
                    "Herbalist",
                    LEGEND_KEY,
                    MarkIcon.Monk,
                    MarkColor.White,
                    1,
                    GameTime.Now));

        return remedy;
    }

    /// <summary>
    ///     Plants grow back slowly, so every remedy counts for a whole level
    /// </summary>
    private static void ImproveSkill(Aisling aisling)
    {
        if (!aisling.SkillBook.TryGetObject(SKILL_NAME, out var skill) || (skill.Level >= skill.MaxLevel))
            return;

        aisling.SkillBook.Update(skill.Slot, lSkill => lSkill.Level++);
        aisling.SendOrangeBarMessage($"{SKILL_NAME} has improved");
    }

    //every plant grows back on its own, and for each player on their own
    private static string GetRegrowKey(Aisling aisling) => $"herb.{aisling.MapInstance.LoadedFromInstanceId}.{aisling.X}.{aisling.Y}";

    private static bool IsGlove(Item? item) => item?.Template.TemplateKey.Equals(GLOVE, StringComparison.OrdinalIgnoreCase) == true;
}
