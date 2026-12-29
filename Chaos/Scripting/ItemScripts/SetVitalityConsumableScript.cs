using Chaos.DarkAges.Definitions;
using Chaos.Models.Panel;
using Chaos.Models.World;
using Chaos.Scripting.ItemScripts.Abstractions;

namespace Chaos.Scripting.ItemScripts;

public class SetVitalityConsumable : ConfigurableItemScriptBase
{
    /// <inheritdoc />
    public SetVitalityConsumable(Item subject)
        : base(subject) { }

    /// <inheritdoc />
    public override void OnUse(Aisling source)
    {
        if (CooldownKey is not null)
        {
            if (source.Trackers.TimedEvents.HasActiveEvent(CooldownKey, out var cooldown))
            {
                source.SendOrangeBarMessage($"You can use this again in {Math.Ceiling(cooldown.Remaining.TotalSeconds)} seconds");

                return;
            }

            source.Trackers.TimedEvents.AddEvent(CooldownKey, TimeSpan.FromSeconds(CooldownSeconds), true);
        }

        if (SetHealthAmount.HasValue)
            if (SetHealthAmount == 0)
                throw new InvalidOperationException("Cannot set health to 0, use a death script instead");
            else
                source.UserStatSheet.SetHp(SetHealthAmount.Value);

        if (SetHealthPercent.HasValue)
            if (SetHealthPercent == 0)
                throw new InvalidOperationException("Cannot set health to 0, use a death script instead");
            else
                source.UserStatSheet.SetHealthPct(SetHealthPercent.Value);

        if (SetManaAmount.HasValue)
            source.UserStatSheet.SetMp(SetManaAmount.Value);

        if (SetManaPercent.HasValue)
            source.UserStatSheet.SetManaPct(SetManaPercent.Value);

        source.Client.SendAttributes(StatUpdateType.Vitality);
        source.Inventory.RemoveQuantity(Subject.Slot, 1);
    }

    #region ScriptVars
    /// <summary>
    ///     Defaults to null, meaning the item can always be used
    ///     <br />
    ///     If specified, items with the same key can only be used once every <see cref="CooldownSeconds" />
    /// </summary>
    protected string? CooldownKey { get; init; }

    protected int CooldownSeconds { get; init; }
    protected int? SetHealthAmount { get; init; }
    protected int? SetHealthPercent { get; init; }
    protected int? SetManaAmount { get; init; }
    protected int? SetManaPercent { get; init; }
    #endregion
}