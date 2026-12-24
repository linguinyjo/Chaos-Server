using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;

namespace Chaos.Scripting.DialogScripts.Tagor;

/// <summary>
///     Darragh, who takes players in and out of the fenced area with the training dummies
/// </summary>
public class TrainingDummiesScript : DialogScriptBase
{
    /// <inheritdoc />
    public TrainingDummiesScript(Dialog subject)
        : base(subject) { }

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        var isInside = WarriorTrainingRoom.IsInsideFence(source);
        var pass = WarriorTrainingRoom.GetPass(source);

        switch (Subject.Template.TemplateKey.ToLowerInvariant())
        {
            case "darragh_initial":
                if (isInside)
                    Subject.AddOption("Let me out", "darragh_leave");
                else if (pass is not null)
                    Subject.AddOption($"Let me in ({Math.Ceiling(pass.Remaining.TotalMinutes)} minutes left)", "darragh_enter");
                else
                    foreach (var offer in WarriorTrainingRoom.Offers)
                        Subject.AddOption($"{offer.Name} for {offer.Price:N0} gold", offer.DialogKey);

                Subject.AddOption("Nevermind", "close");

                break;
            case var key when WarriorTrainingRoom.Offers.FirstOrDefault(offer => offer.DialogKey == key) is { } offer:
                //never charge someone who still has time left
                if (pass is null && !WarriorTrainingRoom.TryBuyPass(source, offer))
                {
                    Subject.Reply(source, "You don't have enough gold for that.");

                    return;
                }

                Enter(source);

                break;
            case "darragh_enter":
                if (pass is null)
                {
                    Subject.Reply(source, "Your time is up. You'll have to pay again.");

                    return;
                }

                Enter(source);

                break;
            case "darragh_leave":
                Subject.Close(source);

                if (isInside)
                    source.WarpTo(WarriorTrainingRoom.OutsidePoint);

                break;
        }
    }

    private void Enter(Aisling source)
    {
        Subject.Close(source);

        if (!WarriorTrainingRoom.IsInsideFence(source))
            source.WarpTo(WarriorTrainingRoom.InsidePoint);

        source.SendOrangeBarMessage("Talk to Darragh when you want to leave.");
    }
}
