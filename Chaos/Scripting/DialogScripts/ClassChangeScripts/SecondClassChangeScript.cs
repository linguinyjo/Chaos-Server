using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.DialogScripts.ClassChangeScripts;

public class SecondClassChangeScript : ConfigurableDialogScriptBase
{
    private readonly QuestService QuestService;
    private readonly ISimpleCache SimpleCache;

    /// <inheritdoc />
    public SecondClassChangeScript(Dialog subject, ISimpleCache simpleCache, QuestService questService)
        : base(subject)
    {
        SimpleCache = simpleCache;
        QuestService = questService;
    }

    #region ScriptVars

    protected byte Class { get; init; }

    #endregion

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        if (!ClassAdvancement.CanAdvanceTo(source, (BaseClass)Class))
            Subject.Reply(source, "You are not ready to walk this path.", "close");
    }

    public override void OnDisplayed(Aisling source)
    {
        //a warrior who set out to become a Gladiator can still change their mind
        QuestService.Abandon(source, "pathOfTheGladiator");
        ClassAdvancement.Perform(source, (BaseClass)Class);
    }

    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        var targetMap = SimpleCache.Get<MapInstance>("milethVillage");
        var destination = new Location("milethVillage", 94, 12);
        source.TraverseMap(targetMap, destination);
    }
}