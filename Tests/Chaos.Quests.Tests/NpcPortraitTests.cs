#region
using System.Text.Json;
using Chaos.Models.Templates;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The painted portraits next to what an npc says
/// </summary>
[NotInParallel]
public sealed class NpcPortraitTests
{
    //the pictures in npcbase.dat of the client
    private static readonly string[] Pictures =
    [
        "bank", "black", "boy", "buls", "ed", "ed1", "girl", "girl2", "helper", "hof", "ia", "inn", "kan", "kan2", "knight", "knight1",
        "lady", "mage", "man1", "metus", "murkhan", "nori", "rho", "rose", "rose1", "rose2", "saser", "saser1", "seaus", "seba", "seoj",
        "setoa", "shaman", "spskill", "west1", "white"
    ];

    private static List<(string Name, string Image)> Portraits()
    {
        var path = Path.Combine(
            Environment.GetEnvironmentVariable("CHAOS_REPOSITORY")!,
            "Data/Configuration/MetaData/MundaneIllustrations.json");

        using var json = JsonDocument.Parse(File.ReadAllText(path));

        return json.RootElement
                   .EnumerateArray()
                   .Select(portrait => (portrait.GetProperty("name").GetString()!, portrait.GetProperty("imageName").GetString()!))
                   .ToList();
    }

    [Test]
    public void EveryPortrait_ShouldExistInTheClient()
    {
        var portraits = Portraits();

        portraits.Select(portrait => portrait.Name).Should().OnlyHaveUniqueItems();
        portraits.Select(portrait => portrait.Image).Should().BeSubsetOf(Pictures.Select(picture => $"{picture}.spf"));
    }

    [Test]
    public void TheInnkeepers_ShouldHaveAPortrait()
    {
        //the client leaves the portrait empty for sprite 520, instead of falling back to the sprite
        using var world = new QuestWorld();
        var merchants = world.Get<ISimpleCache<MerchantTemplate>>();
        merchants.ForceLoad();

        var innkeepers = merchants.Where(merchant => merchant.Sprite is 22 or 520).Select(merchant => merchant.Name).ToList();
        innkeepers.Should().Contain("Eeva").And.Contain("Dorina");

        Portraits().Where(portrait => portrait.Image == "inn.spf").Select(portrait => portrait.Name).Should().BeEquivalentTo(innkeepers);
    }
}
