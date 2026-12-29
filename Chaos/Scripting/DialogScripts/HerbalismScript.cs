#region
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.Herbalism;
using Chaos.Services.Factories.Abstractions;
#endregion

namespace Chaos.Scripting.DialogScripts;

/// <summary>
///     The window at a plant that remedies can be made from
/// </summary>
public sealed class HerbalismScript(Dialog subject, IItemFactory itemFactory) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        //they may have walked away with the window still open
        if (HerbalismRules.GetPlant(source) is not { } plant
            || !HerbalismRules.KnowsHerbalLore(source)
            || !HerbalismRules.HasRegrown(source))
        {
            Subject.Close(source);

            return;
        }

        var ingredient = itemFactory.CreateFaux(plant.Ingredient).DisplayName;
        var problem = GetProblem(source, plant, ingredient);

        if (Subject.Template.TemplateKey.Equals("herbalism_plant", StringComparison.OrdinalIgnoreCase))
        {
            Subject.InjectTextParameters(problem is null ? plant.Description : $"{plant.Description} {problem}");

            if (problem is null)
                Subject.AddOption($"Use 1 {ingredient}", "herbalism_make");

            Subject.AddOption("Leave it", "close");

            return;
        }

        if (problem is not null)
        {
            Subject.InjectTextParameters(problem);

            return;
        }

        var remedy = HerbalismRules.TryMakeRemedy(source, plant, itemFactory);

        Subject.InjectTextParameters(
            remedy is null ? $"The plant falls apart in your hands. The {ingredient} is wasted." : $"You made {remedy.DisplayName}.");
    }

    private static string? GetProblem(Aisling source, HerbPlant plant, string ingredient)
    {
        if (!HerbalismRules.WearsGlove(source))
            return "You need to wear a Cloth Glove to touch it.";

        return source.Inventory.HasCountByTemplateKey(plant.Ingredient, 1) ? null : $"You need 1 {ingredient} to make anything out of it.";
    }
}
