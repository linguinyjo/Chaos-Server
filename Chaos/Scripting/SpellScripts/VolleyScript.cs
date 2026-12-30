#region
using Chaos.Models.Data;
using Chaos.Models.Panel;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Abstractions;
using Chaos.Scripting.Components.Execution;
#endregion

namespace Chaos.Scripting.SpellScripts;

/// <summary>
///     Rains arrows on a cluster of enemies. Each of them is hit between 0 and 15 times
/// </summary>
public sealed class VolleyScript(Spell subject) : DamageScript(subject)
{
    public const int MAX_HITS = 15;

    /// <inheritdoc />
    public override void OnUse(SpellContext context)
        => new ComponentExecutor(context).WithOptions(this)
                                         .ExecuteAndCheck<GenericAbilityComponent<Creature>>()
                                         ?.Execute<AbilityLevellingAbilityComponent>()
                                         .Execute<VolleyComponent>();

    private struct VolleyComponent : IComponent
    {
        /// <inheritdoc />
        public void Execute(ActivationContext context, ComponentVars vars)
        {
            var targets = vars.GetTargets<Creature>();
            var arrow = new DamageAbilityComponent();

            foreach (var target in targets)
            {
                vars.SetTargets([target]);

                for (var hits = Random.Shared.Next(MAX_HITS + 1); (hits > 0) && target.IsAlive; hits--)
                    arrow.Execute(context, vars);
            }

            vars.SetTargets(targets);
        }
    }
}
