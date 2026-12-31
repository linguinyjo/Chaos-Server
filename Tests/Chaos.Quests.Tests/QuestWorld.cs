#region
using Chaos.Collections;
using Chaos.Common.Synchronization;
using Chaos.Extensions.Common;
using Chaos.DarkAges.Definitions;
using Chaos.Extensions;
using Chaos.Extensions.DependencyInjection;
using Chaos.Geometry;
using Chaos.Messaging;
using Chaos.Messaging.Options;
using Chaos.Models.Data;
using Chaos.Models.Abstractions;
using Chaos.Models.Menu;
using Chaos.Models.Templates;
using Chaos.Models.World;
using Chaos.Networking.Abstractions;
using Chaos.Scripting.Abstractions;
using Chaos.Scripting.FunctionalScripts.Abstractions;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Other.Abstractions;
using Chaos.Services.Servers.Options;
using Chaos.Services.Storage;
using Chaos.Services.Storage.Abstractions;
using Chaos.Storage.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Chaos.NLog.Logging.Extensions;
using Moq;
using NLog;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The server's real services and game data, without any networking or saving
/// </summary>
public sealed class QuestWorld : IDisposable
{
    private readonly ServiceProvider Provider;

    /// <param name="questDirectory">
    ///     Where to load quests from. Defaults to the quests of the game
    /// </param>
    public QuestWorld(string? questDirectory = null)
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(Path.Combine(RepositoryRoot, "Chaos", "appsettings.json"))
                                                      .AddInMemoryCollection(
                                                          new Dictionary<string, string?>
                                                          {
                                                              ["Options:ChaosOptions:StagingDirectory"] = RepositoryRoot
                                                          })
                                                      //the tests check the game at its normal rates, whatever the server uses
                                                      .AddInMemoryCollection(
                                                          new Dictionary<string, string?>
                                                          {
                                                              ["Options:WorldOptions:ExperienceRate"] = "1",
                                                              ["Options:WorldOptions:GoldRate"] = "1",
                                                              ["Options:WorldOptions:DropRate"] = "1"
                                                          })
                                                      .Build();

        if (questDirectory is not null)
            configuration["Options:QuestOptions:Directory"] = questDirectory;

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(new CancellationTokenSource());
        services.AddLogging();
        services.AddChaosOptions();
        services.AddJsonSerializerOptions();
        services.AddCommandInterceptor<Aisling, AislingCommandInterceptorOptions>(ConfigKeys.Options.Key);
        services.AddChannelService(ConfigKeys.Options.Key);
        services.AddServerAuthentication();
        services.AddCryptography();
        services.AddPacketSerializer();
        services.AddPathfinding();
        services.AddStorage();
        services.AddScripting();
        services.AddFunctionalScriptRegistry();
        services.AddWorldFactories();
#if !SCRIPTED_QUESTS
        services.AddQuests();
#endif
        services.AddTypeMapper();
        services.AddSingleton<IStockService, IHostedService, Chaos.Services.Other.StockService>();

        services.AddSingleton<IShardGenerator, ExpiringMapInstanceCache>(p
            => (ExpiringMapInstanceCache)p.GetRequiredService<ISimpleCache<MapInstance>>());
        services.AddWorldServer();

        Provider = services.BuildServiceProvider();
        AppContext.Provider = Provider;
        _ = Get<IOptions<WorldOptions>>().Value;
        _ = Get<IScriptRegistry>();
#if !SCRIPTED_QUESTS

        Get<Chaos.Services.Quests.QuestLoader>()
            .Load();
#endif
    }

    public static string RepositoryRoot { get; } = FindRepositoryRoot();

    //forming a group is logged, and collections can't be logged without this
    static QuestWorld()
        => LogManager.Setup()
                     .SetupSerialization(builder => builder.RegisterCollectionTransformations((Group group) => new
                     {
                         group.Id
                     }));

    private static string FindRepositoryRoot()
    {
        //the build output can be outside of the repository
        var overridden = Environment.GetEnvironmentVariable("CHAOS_REPOSITORY");

        if (!string.IsNullOrEmpty(overridden))
            return overridden;

        for (var directory = new DirectoryInfo(System.AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Chaos.slnx")))
                return directory.FullName;

        throw new DirectoryNotFoundException("Run the tests from within the repository, or set CHAOS_REPOSITORY");
    }

    /// <inheritdoc />
    /// <remarks>
    ///     This only stops the maps that were loaded. Parts of the server keep using the services of the first world that was
    ///     created, because they expect there to be only one, so the services themselves have to stay available
    /// </remarks>
    public void Dispose()
        => Get<CancellationTokenSource>()
            .Cancel();

    public T Get<T>() where T: notnull => Provider.GetRequiredService<T>();

    /// <summary>
    ///     Creates an empty map that doesn't update by itself
    /// </summary>
    public MapInstance CreateMap()
        => ActivatorUtilities.CreateInstance<MapInstance>(
            Provider,
            Get<ISimpleCache>()
                .Get<MapTemplate>("3056"),
            "Test",
            $"test{Guid.NewGuid():N}",
            Array.Empty<string>());

    public TestPlayer CreatePlayer(MapInstance map, int level = 30, BaseClass baseClass = BaseClass.Warrior)
        => new(this, map, level, baseClass);

    public Aisling CreateAisling(MapInstance map, string name) => ActivatorUtilities.CreateInstance<Aisling>(Provider, name, map, new Point(10, 10));

    public Group CreateGroup(TestPlayer first, TestPlayer second)
    {
        var group = ActivatorUtilities.CreateInstance<Group>(Provider, first.Aisling, second.Aisling);
        first.Aisling.Group = group;
        second.Aisling.Group = group;

        return group;
    }

    public Merchant CreateNpc(MapInstance map, string key)
        => Get<IMerchantFactory>()
            .Create(key, map, new Point(11, 10));
}

/// <summary>
///     A player that writes down everything they see
/// </summary>
public sealed class TestPlayer
{
    private readonly QuestWorld World;
    public Aisling Aisling { get; }

    /// <summary>
    ///     Every dialog window that was shown
    /// </summary>
    public List<string> Dialogs { get; } = [];

    /// <summary>
    ///     Every message and sound that was received
    /// </summary>
    public List<string> Events { get; } = [];
    public List<ushort> Animations { get; } = [];

    public string LastDialog => Dialogs[^1];

    public TestPlayer(
        QuestWorld world,
        MapInstance map,
        int level,
        BaseClass baseClass)
    {
        World = world;
        Aisling = world.CreateAisling(map, $"Tester{Random.Shared.Next()}");
        Aisling.UserStatSheet.SetLevel(level);
        Aisling.UserStatSheet.SetBaseClass(baseClass);

        var client = new Mock<IChaosWorldClient>();
        byte? music = null;

        //moving to another map waits for this, as it would for a real connection
        client.Setup(c => c.ReceiveSync)
              .Returns(new FifoSemaphoreSlim(1, 1));

        client.Setup(c => c.SendDisplayDialog(It.IsAny<Dialog>()))
              .Callback<Dialog>(dialog => Dialogs.Add(Describe(dialog)));

        client.Setup(c => c.SendServerMessage(It.IsAny<ServerMessageType>(), It.IsAny<string>()))
              .Callback<ServerMessageType, string>((_, message) => Events.Add(message));

        client.Setup(c => c.SendAnimation(It.IsAny<Animation>()))
              .Callback<Animation>(animation => Animations.Add(animation.TargetAnimation));

        client.Setup(c => c.SendSound(It.IsAny<byte>(), It.IsAny<bool>()))
              .Callback<byte, bool>(
                  (sound, isMusic) =>
                  {
                      Events.Add($"[sound {sound}]");

                      if (isMusic)
                          music = sound;
                  });

        client.Setup(c => c.CurrentMusic)
              .Returns(() => music);

        Aisling.Client = client.Object;
        map.SimpleAdd(Aisling);
    }

    private static string Describe(Dialog dialog)
        => dialog.Type == ChaosDialogType.CloseDialog
            ? "[closed]"
            : $"{dialog.DialogSource.Name}: {dialog.Text}{string.Concat(dialog.Options.Select(option => $" <{option.OptionText}>"))}";

    public void Click(Merchant npc) => ((IDialogSourceEntity)npc).Activate(Aisling);

    public int Count(string itemKey) => Aisling.Inventory.CountOfByTemplateKey(itemKey);

    /// <summary>
    ///     Takes items from the bag, as if they were dropped
    /// </summary>
    public void Drop(string itemKey, int count) => Aisling.Inventory.RemoveQuantityByTemplateKey(itemKey, count);

    public void Give(string itemKey, int count = 1)
    {
        var item = World.Get<IItemFactory>()
                        .Create(itemKey);
        item.Count = count;
        Aisling.Inventory.TryAddToNextSlot(item);
    }

    /// <summary>
    ///     Does all of the damage to a monster on the player's map, and kills it
    /// </summary>
    public void Kill(string monsterKey, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            var map = Aisling.MapInstance;

            var monster = World.Get<IMonsterFactory>()
                               .Create(monsterKey, map, new Point(12, 10));

            monster.Items.Clear();
            map.SimpleAdd(monster);
            monster.Script.OnAttacked(Aisling, 100);
            monster.Script.OnDeath();
        }
    }

    public void Next()
        => Aisling.ActiveDialog
                  .Get()!
                  .Next(Aisling);

    public void Next(int times)
    {
        for (var i = 0; i < times; i++)
            Next();
    }

    public void Pick(string option)
    {
        var dialog = Aisling.ActiveDialog.Get()!;
        dialog.Next(Aisling, (byte)(dialog.GetOptionIndex(option)!.Value + 1));
    }

    /// <summary>
    ///     Moving to another map happens in the background. This waits for the player to arrive on a map, up to 3 seconds
    /// </summary>
    public void WaitForMap(string mapKey)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);

        while (!Aisling.MapInstance.LoadedFromInstanceId.EqualsI(mapKey) && (DateTime.UtcNow < deadline))
            Thread.Sleep(10);
    }

    public void WalkOn(string mapKey, int x, int y)
    {
        var map = World.Get<ISimpleCache>()
                       .Get<MapInstance>(mapKey);

        foreach (var reactor in map.GetDistinctReactorsAtPoint(new Point(x, y))
                                   .ToList())
            reactor.OnWalkedOn(Aisling);
    }
}
