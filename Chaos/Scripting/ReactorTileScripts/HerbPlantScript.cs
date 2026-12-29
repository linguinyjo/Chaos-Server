#region
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Herbalism;
using Chaos.Scripting.ReactorTileScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
#endregion

namespace Chaos.Scripting.ReactorTileScripts;

/// <summary>
///     A plant that remedies can be made from. Only players who know Herbal Lore notice it
/// </summary>
public sealed class HerbPlantScript : ConfigurableReactorTileScriptBase
{
    private readonly IDialogFactory DialogFactory;

    #region ScriptVars
    protected string PlantKey { get; init; } = null!;
    #endregion

    public HerbPlant Plant { get; }

    /// <inheritdoc />
    public HerbPlantScript(ReactorTile subject, IDialogFactory dialogFactory)
        : base(subject)
    {
        DialogFactory = dialogFactory;
        Plant = HerbPlant.Get(PlantKey);
    }

    /// <inheritdoc />
    public override void OnWalkedOn(Creature source)
    {
        if (source is not Aisling aisling || !HerbalismRules.KnowsHerbalLore(aisling))
            return;

        //just a message, so nobody has to close a window over and over
        if (!HerbalismRules.HasRegrown(aisling))
        {
            aisling.SendOrangeBarMessage("This plant needs time to grow back.");

            return;
        }

        DialogFactory.Create("herbalism_plant", aisling)
                     .Display(aisling);
    }
}
