#region
using System.Text;
using Chaos.Models.Templates;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Every monster has an element, except in the tutorial, and players can wear one early on
/// </summary>
[NotInParallel]
public sealed class ElementTests
{
    //the training dummy isn't a real monster
    private static readonly string[] WithoutElement = ["gopher", "whiteFloppy", "brownFloppy", "trainingDummy"];

    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    public void EveryMonster_ShouldHaveAnElement_ExceptInTheTutorial()
    {
        var monsters = World.Get<ISimpleCache<MonsterTemplate>>();
        monsters.ForceLoad();
        monsters.Count().Should().BeGreaterThan(200);

        monsters.Where(monster => !monster.ScriptKeys.Any(key => key.Contains("element", StringComparison.OrdinalIgnoreCase)))
                .Select(monster => monster.TemplateKey)
                .Should()
                .BeEquivalentTo(WithoutElement);
    }

    [Test]
    [Arguments("Belt", 4)]
    [Arguments("Necklace", 6)]
    public void ElementalJewelry_ShouldBeWearableEarly(string kind, int level)
    {
        foreach (var element in (string[])["earth", "sea", "fire", "wind"])
        {
            var item = World.Get<ISimpleCache>().Get<ItemTemplate>($"{element}{kind}");
            item.Level.Should().Be(level);
            item.Description.Should().Contain($"Level: {level}\n");
        }
    }
}
