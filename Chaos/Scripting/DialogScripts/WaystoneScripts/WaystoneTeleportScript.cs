using Chaos.Collections;
using Chaos.Models.Data;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.SpellScripts.WaystoneScripts;
using Chaos.Storage.Abstractions;

namespace Chaos.Scripting.DialogScripts.WaystoneScripts;

public class WaystoneTeleportScript : ConfigurableDialogScriptBase
{
    private readonly ISimpleCache SimpleCache;

    /// <summary>
    ///     An item that is used up when the player chooses where to go
    /// </summary>
    protected string? RequiredItem { get; init; }

    /// <inheritdoc />
    public WaystoneTeleportScript(Dialog subject, ISimpleCache simpleCache)
        : base(subject)
    {
        SimpleCache = simpleCache;
    }

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        foreach (var waystone in WaystoneData.GetStudied(source))
            Subject.AddOption(WaystoneData.GetWaystoneInfo(waystone).Name, "");
    }

    /// <inheritdoc />
    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
        var studied = WaystoneData.GetStudied(source);

        if (optionIndex is not { } index || (index < 1) || (index > studied.Count))
            return;

        Subject.Close(source);

        if (RequiredItem is not null && !source.Inventory.RemoveQuantityByTemplateKey(RequiredItem, 1))
            return;

        var destination = WaystoneData.GetWaystoneInfo(studied[index - 1]).Location;
        var targetMap = SimpleCache.Get<MapInstance>(destination.Map);
        IEnumerable<Aisling> party = source.Group is null ? [source] : source.Group;

        var travellers = party.Where(aisling => aisling.MapInstance == source.MapInstance)
                              .Where(aisling => CanEnter(aisling, targetMap))
                              .ToList();

        _ = TeleportAsync(travellers, targetMap, destination);
    }

    /// <summary>
    ///     The same level limits as the doors of the area
    /// </summary>
    private static bool CanEnter(Aisling aisling, MapInstance targetMap)
    {
        var isSameArea = (aisling.MapInstance.MinimumLevel == targetMap.MinimumLevel)
                         && (aisling.MapInstance.MaximumLevel == targetMap.MaximumLevel);

        if (!isSameArea && (aisling.StatSheet.Level < (targetMap.MinimumLevel ?? 0)))
        {
            aisling.SendOrangeBarMessage($"You must be at least level {targetMap.MinimumLevel} to enter this area.");

            return false;
        }

        if (!isSameArea && (aisling.StatSheet.Level > (targetMap.MaximumLevel ?? int.MaxValue)))
        {
            aisling.SendOrangeBarMessage($"You must be at most level {targetMap.MaximumLevel} to enter this area.");

            return false;
        }

        return true;
    }

    private static async Task TeleportAsync(List<Aisling> travellers, MapInstance targetMap, Location destination)
    {
        var animation = new Animation
        {
            AnimationSpeed = 150,
            TargetAnimation = 78
        };
        var locations = travellers.Select(aisling => aisling.GetCurrentLocation()).ToList();

        foreach (var aisling in travellers)
        {
            aisling.Client.SendSound(47, false);

            foreach (var location in locations)
                aisling.Client.SendAnimation(animation.GetPointAnimation(location));
        }

        await Task.Delay(2000);

        foreach (var aisling in travellers)
            aisling.TraverseMap(targetMap, destination);
    }
}
