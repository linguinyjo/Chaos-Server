using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.MonsterScripts.Abstractions;

namespace Chaos.Scripting.MonsterScripts;

/// <summary>
///     Shows the monster's true form once it picks a target or is attacked. Until then it looks like its template's sprite
/// </summary>
public class ShapeshiftScript : ConfigurableMonsterScriptBase
{
    /// <inheritdoc />
    public ShapeshiftScript(Monster subject)
        : base(subject) { }

    /// <inheritdoc />
    public override void OnAttacked(Creature source, int damage, int? aggroOverride)
    {
        if (!source.Equals(Subject))
            Shift();
    }

    /// <inheritdoc />
    public override void Update(TimeSpan delta)
    {
        if (Subject.Target is not null)
            Shift();
    }

    private void Shift()
    {
        if (Subject.Sprite == TrueSprite)
            return;

        //the client only takes a new look for a creature it doesn't know yet
        Subject.Hide();
        Subject.Sprite = TrueSprite;
        Subject.Display();
    }

    #region ScriptVars
    public ushort TrueSprite { get; init; }
    #endregion
}
