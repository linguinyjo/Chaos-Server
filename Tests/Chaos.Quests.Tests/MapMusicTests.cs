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

    /// <summary>
    ///     As heard in the original game: the music changes on the way down from a study to its cellar, and stays the same in
    ///     Cthonic Remains
    /// </summary>
    [Test]
    [Arguments("roadToHouseMacabre", 4)]
    [Arguments("houseMacabreYard1", 4)]
    [Arguments("macabreStudy4-1", 4)]
    [Arguments("macabreCellar4-3", 3)]
    [Arguments("cthonicRemains1", 3)]
    public void HouseMacabreAndCthonicRemains_ShouldHaveTheirOwnMusic(string map, int track)
    {
        var folder = Path.Combine(Environment.GetEnvironmentVariable("CHAOS_REPOSITORY")!, "Data/Configuration/MapInstances");
        var file = Path.Combine(Directory.GetDirectories(folder, map, SearchOption.AllDirectories).Single(), "instance.json");
        using var json = JsonDocument.Parse(File.ReadAllText(file));
        json.RootElement.GetProperty("music").GetInt32().Should().Be(track);
    }
}
