using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.QuestScripts.Dugons;

/// <summary>
///     Lets monks enter the training grove of every dugon they have earned
/// </summary>
public class DojoWarpScript : DialogScriptBase
{
    private readonly QuestService QuestService;
    private readonly ISimpleCache SimpleCache;

    /// <inheritdoc />
    public DojoWarpScript(Dialog subject, QuestService questService, ISimpleCache simpleCache)
        : base(subject)
    {
        QuestService = questService;
        SimpleCache = simpleCache;
    }

    private List<Dugon> GetEarnedDugons(Aisling source)
        => Enum.GetValues<Dugon>()
               .Where(dugon => QuestService.HasCompleted(source, $"{dugon}Dugon"))
               .ToList();

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        Subject.AddOption("None", "Close");

        foreach (var dugon in GetEarnedDugons(source))
            Subject.AddOption($"{dugon} Dugon", "");
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        //the first option is "None"
        if (GetEarnedDugons(source)
                .ElementAtOrDefault((optionIndex ?? 0) - 2) is var dugon and not Dugon.None)
        {
            var mapKey = $"{dugon.ToString().ToLowerInvariant()}Grove";
            source.TraverseMap(SimpleCache.Get<MapInstance>(mapKey), new Location(mapKey, 6, 4));
            Subject.Close(source);
        }
    }
}
