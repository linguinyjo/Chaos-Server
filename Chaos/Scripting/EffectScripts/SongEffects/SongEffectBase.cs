#region
using Chaos.Definitions;
using Chaos.Extensions.Common;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.EffectScripts.Abstractions;
#endregion

namespace Chaos.Scripting.EffectScripts.SongEffects;

/// <summary>
///     A song buff. The newest song of a type replaces the one the player already has, including the same song, which starts
///     again from its full duration
/// </summary>
public abstract class SongEffectBase : EffectBase
{
    /// <inheritdoc />
    protected override TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>
    ///     A player can have one song of each type
    /// </summary>
    public abstract SongType SongType { get; }

    /// <inheritdoc />
    public override bool ShouldApply(Creature source, Creature target)
    {
        var songs = target.Effects
                          .Where(effect => effect is SongEffectBase song && (song.SongType == SongType))
                          .ToList();

        //something that isn't a song can still be in the way, such as Spirit of Wolf for Song of Wind
        var conflictingEffect = target.Effects
                                      .Except(songs)
                                      .FirstOrDefault(effect => effect.Name.EqualsI(Name) || (effect.Icon == Icon));

        if (conflictingEffect is not null)
        {
            (source as Aisling)?.SendActiveMessage($"Target is already affected by {conflictingEffect.Name}.");

            return false;
        }

        foreach (var song in songs)
            target.Effects.Terminate(song.Name);

        return true;
    }
}
