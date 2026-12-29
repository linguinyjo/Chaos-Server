#region
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Scripting.SkillScripts.Abstractions;
#endregion

namespace Chaos.Scripting.SkillScripts;

/// <summary>
///     Herbal Lore is used by stepping up to a plant, so using the skill itself only explains that
/// </summary>
public sealed class HerbalLoreScript(Skill subject) : SkillScriptBase(subject)
{
    /// <inheritdoc />
    public override void OnUse(ActivationContext context)
        => context.SourceAisling?.SendActiveMessage("Wear a Cloth Glove and step up to a plant to make a remedy");
}
