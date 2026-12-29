#region
using System.Text.Json;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     A map without a track sends the client track 0, which does not exist, and the music starts over on the way out
/// </summary>
public sealed class MapMusicTests
{
    [Test]
    public void EveryMap_ShouldHaveMusic()
    {
        var folder = Path.Combine(Environment.GetEnvironmentVariable("CHAOS_REPOSITORY")!, "Data/Configuration/MapInstances");
        var files = Directory.GetFiles(folder, "instance.json", SearchOption.AllDirectories);
        files.Should().NotBeEmpty();

        var silent = files.Where(
                              file =>
                              {
                                  using var json = JsonDocument.Parse(File.ReadAllText(file));

                                  return !json.RootElement.TryGetProperty("music", out var music) || (music.GetInt32() == 0);
                              })
                          .Select(file => Path.GetFileName(Path.GetDirectoryName(file)));

        silent.Should().BeEmpty();
    }
}
