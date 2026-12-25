#region
using Chaos.Extensions.Common;
using Chaos.Models.Abstractions;
using Chaos.Models.Menu;
using Chaos.Models.Templates;
using Chaos.Models.World;
using Chaos.Scripting.Abstractions;
using Chaos.Scripting.QuestScripts.Engine;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;
#endregion

namespace Chaos.Services.Factories;

public sealed class DialogFactory(ISimpleCache simpleCache, IScriptProvider scriptProvider, QuestRegistry questRegistry) : IDialogFactory
{
    private readonly QuestRegistry QuestRegistry = questRegistry;
    private readonly IScriptProvider ScriptProvider = scriptProvider;
    private readonly ISimpleCache SimpleCache = simpleCache;

    /// <inheritdoc />
    public Dialog Create(string templateKey, IDialogSourceEntity source, ICollection<string>? extraScriptKeys = null)
    {
        var template = SimpleCache.Get<DialogTemplate>(templateKey);

        //npcs that are part of a quest bring it up in the first dialog they show, or in the dialog the quest asks for
        if (source is Merchant merchant
            && QuestRegistry.InvolvesNpc(merchant.Template.TemplateKey)
            && (templateKey.EqualsI(QuestRegistry.GetFirstDialogKey(merchant.Template)) || QuestRegistry.IsOfferDialog(templateKey)))
            extraScriptKeys = [.. extraScriptKeys ?? [], ScriptBase.GetScriptKey(typeof(QuestNpcScript))];

        var dialog = new Dialog(
            template,
            source,
            ScriptProvider,
            this,
            extraScriptKeys);

        return dialog;
    }
}