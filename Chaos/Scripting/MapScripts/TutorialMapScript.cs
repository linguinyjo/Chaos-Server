#region
using Chaos.Collections;
using Chaos.DarkAges.Definitions;
using Chaos.Models.World;
using Chaos.Scripting.MapScripts.Abstractions;
using Chaos.Storage.Abstractions;
#endregion

namespace Chaos.Scripting.MapScripts;

/// <summary>
///     The maps of the tutorial. Whoever dies here wakes up where the tutorial starts and keeps everything they carry
/// </summary>
public sealed class TutorialMapScript(MapInstance subject, ISimpleCache simpleCache) : MapScriptBase(subject)
{
    public const string START_MAP = "tutorialMeadow";
    public static readonly Point StartPoint = new(26, 48);

    /// <summary>
    ///     Takes the place of the usual death
    /// </summary>
    public void ReturnToStart(Aisling aisling)
    {
        aisling.StatSheet.SetHealthPct(100);
        aisling.Client.SendAttributes(StatUpdateType.Vitality);

        foreach (var monster in Subject.GetEntities<Monster>())
            monster.ResetAggro(aisling);

        if (Subject.InstanceId == START_MAP)
            aisling.WarpTo(StartPoint);
        else
            aisling.TraverseMap(simpleCache.Get<MapInstance>(START_MAP), StartPoint);

        aisling.SendOrangeBarMessage("Everything goes dark... and you wake up where the dream began.");
    }
}
