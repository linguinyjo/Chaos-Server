using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Legend;
using Chaos.Models.World;
using Chaos.Time;

namespace Chaos.Scripting.DialogScripts.ClassChangeScripts;

/// <summary>
///     Turns a player who mastered their base class into one of its advanced classes
/// </summary>
public static class ClassAdvancement
{
    private const byte SOUND = 42;

    private static Animation Animation { get; } = new()
    {
        AnimationSpeed = 100,
        TargetAnimation = 50
    };

    /// <summary>
    ///     Whether or not a player is ready for the given advanced class
    /// </summary>
    public static bool CanAdvanceTo(Aisling source, BaseClass advancedClass)
        => source.CanAdvanceClass
           && (advancedClass != source.UserStatSheet.BaseClass)
           && (Aisling.GetRootClass(advancedClass) == source.UserStatSheet.BaseClass);

    public static void Perform(Aisling source, BaseClass advancedClass)
    {
        var statsToCarryOver = Math.Min(source.UserStatSheet.UnspentPoints, 10);
        source.BankAllEquipment();
        source.UserStatSheet.PerformClassAdvancement(advancedClass, statsToCarryOver);
        source.Client.SendUserId();
        source.Refresh(true);

        var legendMark = new LegendMark(
            $"Dedicated to the path of the {advancedClass}",
            "pathAdvancement",
            MarkIcon.Victory,
            MarkColor.Blue,
            1,
            GameTime.Now);
        source.Legend.AddUnique(legendMark);
        source.Animate(Animation);
        source.Client.SendSound(SOUND, false);
    }
}
