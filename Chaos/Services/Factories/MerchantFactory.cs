#region
using Chaos.Collections;
using Chaos.Geometry.Abstractions;
using Chaos.Models.Templates;
using Chaos.Models.World;
using Chaos.Scripting.Abstractions;
using Chaos.Scripting.QuestScripts.Engine;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Other.Abstractions;
using Chaos.Services.Quests;
using Chaos.Storage.Abstractions;
#endregion

namespace Chaos.Services.Factories;

public sealed class MerchantFactory(
    ILoggerFactory loggerFactory,
    IScriptProvider scriptProvider,
    ISimpleCache simpleCache,
    IItemFactory itemFactory,
    ISkillFactory skillFactory,
    ISpellFactory spellFactory,
    IStockService stockService,
    QuestRegistry questRegistry) : IMerchantFactory
{
    private readonly IItemFactory ItemFactory = itemFactory;
    private readonly ILoggerFactory LoggerFactory = loggerFactory;
    private readonly QuestRegistry QuestRegistry = questRegistry;
    private readonly IScriptProvider ScriptProvider = scriptProvider;
    private readonly ISimpleCache SimpleCache = simpleCache;
    private readonly ISkillFactory SkillFactory = skillFactory;
    private readonly ISpellFactory SpellFactory = spellFactory;
    private readonly IStockService StockService = stockService;

    /// <inheritdoc />
    public Merchant Create(
        string templateKey,
        MapInstance mapInstance,
        IPoint point,
        ICollection<string>? extraScriptKeys = null)
    {
        extraScriptKeys ??= [];
        var template = SimpleCache.Get<MerchantTemplate>(templateKey);

        if (QuestRegistry.IsListeningNpc(template.TemplateKey))
            extraScriptKeys = [.. extraScriptKeys, ScriptBase.GetScriptKey(typeof(QuestListenerScript))];

        var logger = LoggerFactory.CreateLogger<Merchant>();

        var merchant = new Merchant(
            template,
            mapInstance,
            point,
            logger,
            SkillFactory,
            SpellFactory,
            ItemFactory,
            StockService,
            ScriptProvider,
            extraScriptKeys);

        return merchant;
    }
}