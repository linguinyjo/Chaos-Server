#region
using Chaos.Extensions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.Abstractions;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.ReactorTileScripts;
using Chaos.Services.Factories.Abstractions;
#endregion

namespace Chaos.Scripting.Components.AbilityComponents;

public struct LayReactorAbilityComponent : IComponent
{
    /// <inheritdoc />
    public void Execute(ActivationContext context, ComponentVars vars)
    {
        var options = vars.GetOptions<ILayReactorComponentOptions>();
        var sourceScript = vars.GetSourceScript();
        var map = context.TargetMap;

        if (string.IsNullOrEmpty(options.ReactorTileTemplateKey))
            return;

        var points = vars.GetPoints();

        foreach (var point in points)
        {
            var trap = options.ReactorTileFactory.Create(
                options.ReactorTileTemplateKey,
                map,
                point,
                owner: context.Source,
                sourceScript: sourceScript);

            //a tile holds one trap: a new one replaces the one that is there, whichever kind it is and whoever laid it
            if (trap.Script.Is<TrapScript>())
                foreach (var old in map.GetEntitiesAtPoints<ReactorTile>(Point.From(point))
                                       .Where(reactor => reactor.Script.Is<TrapScript>())
                                       .ToList())
                    map.RemoveEntity(old);

            map.SimpleAdd(trap);
        }
    }

    public interface ILayReactorComponentOptions
    {
        IReactorTileFactory ReactorTileFactory { get; init; }
        string? ReactorTileTemplateKey { get; init; }
    }
}