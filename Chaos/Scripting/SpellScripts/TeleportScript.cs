using Chaos.DarkAges.Definitions;
using Chaos.Definitions;
using Chaos.Models.Abstractions;
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.SpellScripts.Abstractions;
using Chaos.Scripting.SpellScripts.WaystoneScripts;
using Chaos.Services.Factories.Abstractions;

namespace Chaos.Scripting.SpellScripts;

public class TeleportScript : ConfigurableSpellScriptBase,
    GenericAbilityComponent<Creature>.IAbilityComponentOptions,
    ShowDialogAbilityComponent.IShowDialogComponentOptions
{
    /// <inheritdoc />
    public TeleportScript(Spell subject, IDialogFactory dialogFactory, IItemFactory itemFactory)
        : base(subject)
    {
        DialogFactory = dialogFactory;
        ItemFactory = itemFactory;
    }

    private readonly IItemFactory ItemFactory;

    public int? ExclusionRange { get; init; }
    public TargetFilter Filter { get; init; }
    public bool MustHaveTargets { get; init; }
    public int Range { get; init; }
    public AoeShape Shape { get; init; }
    public bool SingleTarget { get; init; }
    public byte? Sound { get; init; }
    public ushort? AnimationSpeed { get; init; }
    public BodyAnimation BodyAnimation { get; init; }
    public bool? ScaleBodyAnimationSpeedByAttackSpeed { get; init; }
    public bool AnimatePoints { get; init; }
    public Animation? Animation { get; init; }
    public int? ManaCost { get; init; }
    public decimal PctManaCost { get; init; }
    public bool ShouldNotBreakHide { get; init; }
    public bool CanResist { get; init; }


    public IDialogFactory DialogFactory { get; init; }
    public string? DialogKey { get; init; }

    /// <summary>
    ///     An item the caster must carry. It's used up when they choose where to go
    /// </summary>
    public string? RequiredItem { get; init; }
    public IDialogSourceEntity? DialogSource { get; init; }

    public override void OnUse(SpellContext context)
    {
        if (context.SourceAisling is { } caster && (WaystoneData.GetStudied(caster).Count == 0))
        {
            caster.SendActiveMessage("You haven't studied any waystones yet.");

            return;
        }

        if (RequiredItem is not null && context.SourceAisling?.Inventory.HasCountByTemplateKey(RequiredItem, 1) is false)
        {
            context.SourceAisling.SendActiveMessage($"You need a {ItemFactory.CreateFaux(RequiredItem).DisplayName}.");

            return;
        }

        new ComponentExecutor(context).WithOptions(this)
            .ExecuteAndCheck<GenericAbilityComponent<Creature>>()
            ?.Execute<ShowDialogAbilityComponent>();
    }
}