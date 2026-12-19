#region
using Chaos.Extensions.Common;
using Chaos.Schemas.Templates;
using Chaos.Services.Storage.Options;
using Chaos.Storage.Abstractions;
using Microsoft.Extensions.Options;
#endregion

namespace Chaos.Services.Quests;

/// <summary>
///     Reads and checks all quest files. A quest with mistakes is reported and left out, without affecting the others
/// </summary>
public sealed class QuestLoader(
    IOptions<QuestOptions> options,
    IEntityRepository entityRepository,
    QuestChecker checker,
    QuestRegistry registry,
    IServiceProvider provider,
    ILogger<QuestLoader> logger)
{
    private readonly QuestChecker Checker = checker;
    private readonly IEntityRepository EntityRepository = entityRepository;
    private readonly ILogger<QuestLoader> Logger = logger;
    private readonly QuestOptions Options = options.Value;
    private readonly IServiceProvider Provider = provider;
    private readonly QuestRegistry Registry = registry;

    /// <summary>
    ///     Loads all quests. This has to happen once, before any map is loaded
    /// </summary>
    public void Load()
    {
        var quests = ReadFiles();
        Registry.Problems.AddRange(Checker.Check(quests));

        var brokenQuests = Registry.Problems
                                   .Where(problem => problem.IsError)
                                   .Select(problem => problem.Quest)
                                   .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var data in quests.Where(quest => !brokenQuests.Contains(quest.TemplateKey)))
        {
            var hookType = QuestRegistry.FindHookType(data.Script);
            var hook = hookType is null ? null : (QuestHook)ActivatorUtilities.CreateInstance(Provider, hookType);

            Registry.Register(new Quest(data, hook));
        }

        foreach (var problem in Registry.Problems)
            if (problem.IsError)
                Logger.LogError("Quest {@Quest} has been disabled: {@Problem}", problem.Quest, problem.Message);
            else
                Logger.LogWarning("Quest {@Quest}: {@Problem}", problem.Quest, problem.Message);

        Logger.LogInformation("{@Count} quests loaded", Registry.Quests.Count);
    }

    private List<QuestSchema> ReadFiles()
    {
        var quests = new List<QuestSchema>();

        if (!Directory.Exists(Options.Directory))
            return quests;

        var searchOption = Options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (var path in Directory.EnumerateFiles(Options.Directory, Options.FilePattern ?? "*.json", searchOption)
                                      .Order(StringComparer.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileNameWithoutExtension(path);

            try
            {
                var quest = EntityRepository.Load<QuestSchema>(path);

                if (!quest.TemplateKey.EqualsI(fileName))
                    Registry.Problems.Add(new QuestProblem(fileName, $"the templateKey is \"{quest.TemplateKey}\", but it must match the file name"));
                else if (quests.Any(other => other.TemplateKey.EqualsI(fileName)))
                    Registry.Problems.Add(new QuestProblem(fileName, "there is more than one quest file with this name"));
                else
                    quests.Add(quest);
            } catch (Exception e)
            {
                Registry.Problems.Add(new QuestProblem(fileName, $"the file can't be read. {e.GetBaseException().Message}"));
            }
        }

        return quests;
    }
}
