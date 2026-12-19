using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.Legend;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.NLog.Logging.Definitions;
using Chaos.NLog.Logging.Extensions;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.DialogScripts.TrainerScripts;
using Chaos.Services.Factories.Abstractions;
using Chaos.Storage.Abstractions;
using Chaos.Time;

namespace Chaos.Scripting.DialogScripts.ClassChangeScripts;

public class SecondClassChangeScript : ConfigurableDialogScriptBase
{
    private const byte SOUND = 42;
    private readonly ISimpleCache SimpleCache;

    /// <inheritdoc />
    public SecondClassChangeScript(Dialog subject, ISimpleCache simpleCache)
        : base(subject)
    {
        SimpleCache = simpleCache;
    }

    #region ScriptVars

    protected byte Class { get; init; }

    #endregion

    private Animation Animation { get; } = new()
    {
        AnimationSpeed = 100,
        TargetAnimation = 50
    };

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        var advancedClass = (BaseClass)Class;

        if (!source.CanAdvanceClass
            || (advancedClass == source.UserStatSheet.BaseClass)
            || (Aisling.GetRootClass(advancedClass) != source.UserStatSheet.BaseClass))
            Subject.Reply(source, "You are not ready to walk this path.", "close");
    }

    public override void OnDisplayed(Aisling source)
    {
        var advancedClass = (BaseClass)Class;
        var statsToCarryOver = Math.Min(source.UserStatSheet.UnspentPoints, 10);
        source.BankAllEquipment();
        source.UserStatSheet.PerformClassAdvancement(advancedClass, statsToCarryOver);
        source.Client.SendUserId();
        source.Refresh(true);
        var legendMark = new LegendMark(
            $"Dedicated to the path of the {advancedClass}",
            "choosingAClass",
            MarkIcon.Victory,
            MarkColor.Blue,
            1,
            GameTime.Now);
        source.Legend.AddUnique(legendMark);
        source.Animate(Animation);
        source.Client.SendSound(SOUND, false);
    }

    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        var targetMap = SimpleCache.Get<MapInstance>("milethVillage");
        var destination = new Location("milethVillage", 94, 12);
        source.TraverseMap(targetMap, destination);
    }
}