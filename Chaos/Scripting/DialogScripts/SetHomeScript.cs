using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Scripting.SpellScripts;

namespace Chaos.Scripting.DialogScripts;

/// <summary>
///     Makes the place where the player is standing their home, which is where <see cref="DachaidhScript" /> sends them
/// </summary>
public class SetHomeScript(Dialog subject) : DialogScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
        => source.Trackers.Tags[DachaidhScript.HOME_TAG] = Location.From(source).ToString();
}
