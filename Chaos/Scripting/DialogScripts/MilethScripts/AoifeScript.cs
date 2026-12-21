using Chaos.DarkAges.Definitions;
using Chaos.Models.Menu;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;

namespace Chaos.Scripting.DialogScripts.MilethScripts;

public class AoifeScript : DialogScriptBase
{
    private readonly IDialogFactory DialogFactory;
    private readonly QuestService QuestService;

    /// <inheritdoc />
    public AoifeScript(Dialog subject, IDialogFactory dialogFactory, QuestService questService)
        : base(subject)
    {
        DialogFactory = dialogFactory;
        QuestService = questService;
    }

    #region ScriptVars

    protected byte Class { get; init; }

    #endregion

    /// <inheritdoc />
    public override void OnDisplaying(Aisling source)
    {
        var isPeasant = source.UserStatSheet.BaseClass is BaseClass.Peasant;
        if (isPeasant)
        {
            HandlePeasantDisplay(source);
            return;
        }

        HandleNonPeasantDisplay();
    }

    private void HandleNonPeasantDisplay()
    {
        Subject.AddOption("I wish to enter the temple", "aoife_go_inside");
    }

    private void HandlePeasantDisplay(Aisling source)
    {
        if (QuestService.HasCompleted(source, "trainingQuest"))
        {
            Subject.AddOption("I am ready to choose my path", "aoife_choose_path");
        }
        else
        {
            Subject.AddOption("I want to choose my path", "aoife_choose_path_help");
        }
    }

    public override void OnDisplayed(Aisling source)
    {
    }

    public override void OnNext(Aisling source, byte? optionIndex = null)
    {
    }
}