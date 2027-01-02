#region
using System.Text.Json;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     How long monsters take to come back, per area. Bosses and terrors have their own times
/// </summary>
public sealed class RespawnTests
{
    private static readonly JsonDocumentOptions Options = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    [Test]
    [Arguments("pietDungeon", 240)]
    [Arguments("karlopos", 360)]
    [Arguments("milethCrypt", 240)]
    [Arguments("eastWoodlands", 360)]
    [Arguments("pravatCaves", 360)]
    [Arguments("shinewoodForest", 360)]
    [Arguments("dubhaimCastle", 180)]
    public void Monsters_ShouldComeBackInTime(string area, int seconds)
    {
        var folder = Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MapInstances", area);
        string[] bosses = ["ew13GoblinChief", "hearthGrimlockQueen", "gardenTerror", "cryptTerror"];
        var checkedSpawns = 0;

        foreach (var path in Directory.GetFiles(folder, "monsters.json", SearchOption.AllDirectories))
        {
            //the garden has its own pace
            if (path.Contains("enchantedGarden"))
                continue;

            using var document = JsonDocument.Parse(File.ReadAllText(path), Options);

            foreach (var spawn in document.RootElement.EnumerateArray())
            {
                var key = spawn.GetProperty("monsterTemplateKey").GetString()!;

                if (bosses.Contains(key))
                    continue;

                //the first two floors of the crypt are faster, for new players
                var expected = key.StartsWith("crypt1") || key.StartsWith("crypt2") ? 180 : seconds;
                spawn.GetProperty("intervalSecs").GetInt32().Should().Be(expected, path);
                spawn.GetProperty("intervalVariancePct").GetInt32().Should().Be(15, path);
                checkedSpawns++;
            }
        }

        checkedSpawns.Should().BeGreaterThan(9);
    }
}
