using System.Text.RegularExpressions;
using Chaos.Extensions;
using Chaos.Models.Abstractions;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Scripting.Components.AbilityComponents;
using Chaos.Scripting.Components.Execution;
using Chaos.Scripting.MerchantScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;

namespace Chaos.Scripting.MerchantScripts;

public class ShowDialogScript : ConfigurableMerchantScriptBase, ShowDialogAbilityComponent.IShowDialogComponentOptions
{
    /// <inheritdoc />
    public ShowDialogScript(IDialogFactory dialogFactory, Merchant subject)
        : base(subject)
    {
        DialogFactory = dialogFactory;
        DialogSource = Subject;
    }

    /// <inheritdoc />
    public override void OnClicked(Aisling source)
    {
        if (Greeting is not null)
        {
            if (GreetingHint is not null)
                source.SendOrangeBarMessage(GreetingHint);

            return;
        }

        ShowDialog(source);
    }

    /// <inheritdoc />
    public override void OnPublicMessage(Creature source, string message)
    {
        if (Greeting is null || (source is not Aisling aisling) || !aisling.WithinRange(Subject))
            return;

        if (Regex.IsMatch(message, $@"\b{Regex.Escape(Greeting)}\b", RegexOptions.IgnoreCase))
            ShowDialog(aisling);
    }

    private void ShowDialog(Aisling source)
        => new ComponentExecutor(source, source).WithOptions(this)
                                                .Execute<ShowDialogAbilityComponent>();

    #region ScriptVars
    /// <inheritdoc />
    public string? DialogKey { get; init; }

    /// <summary>
    ///     Defaults to null, meaning the npc talks to anyone who clicks on them
    ///     <br />
    ///     If specified, the npc only talks to players who say this out loud nearby
    /// </summary>
    public string? Greeting { get; init; }

    /// <summary>
    ///     Shown in the orange bar to players who click on an npc that is waiting for a greeting
    /// </summary>
    public string? GreetingHint { get; init; }

    /// <inheritdoc />
    public IDialogFactory DialogFactory { get; init; }

    /// <inheritdoc />
    public IDialogSourceEntity? DialogSource { get; init; }
    #endregion
}