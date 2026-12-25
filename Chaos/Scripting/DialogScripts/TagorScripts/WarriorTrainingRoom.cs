using Chaos.Collections.Time;
using Chaos.Geometry.Abstractions;
using Chaos.Models.World;

namespace Chaos.Scripting.DialogScripts.Tagor;

/// <summary>
///     The fenced area with the training dummies in Tagor's Warrior Training Room, and the pass that lets a player into it
/// </summary>
public static class WarriorTrainingRoom
{
    private const string PassTracker = "WarriorTrainingRoomPass";

    //two hours in one go costs more than paying for an hour twice
    public static readonly IReadOnlyList<PassOffer> Offers =
    [
        new("darragh_pay30minutes", "30 minutes", TimeSpan.FromMinutes(30), 25000),
        new("darragh_pay1hour", "1 hour", TimeSpan.FromHours(1), 50000),
        new("darragh_pay2hours", "2 hours", TimeSpan.FromHours(2), 120000)
    ];

    //just inside and just outside of the fence, next to the npc
    public static readonly Point InsidePoint = new(11, 12);
    public static readonly Point OutsidePoint = new(6, 12);

    //the fence has no gate, it goes all the way around these tiles. Column 9 is part of the fence, except for a nook at (9, 18)
    public static bool IsInsideFence(IPoint point) => point is { X: >= 9 and <= 25, Y: >= 10 and <= 25 };

    public static TimedEventCollection.Event? GetPass(Aisling aisling)
    {
        aisling.Trackers.TimedEvents.HasActiveEvent(PassTracker, out var pass);

        return pass;
    }

    public static bool TryBuyPass(Aisling aisling, PassOffer offer)
    {
        if (!aisling.TryTakeGold(offer.Price))
            return false;

        aisling.Trackers.TimedEvents.AddEvent(PassTracker, offer.Duration, true);

        return true;
    }

    public sealed record PassOffer(string DialogKey, string Name, TimeSpan Duration, int Price);
}
