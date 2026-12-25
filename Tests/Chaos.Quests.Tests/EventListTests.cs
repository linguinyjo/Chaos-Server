#region
using System.Text.Json;
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The list of events in the player's book, which marks an event as completed by the legend mark with the same id
/// </summary>
[NotInParallel]
public sealed class EventListTests
{
    //the dugons are ranks rather than quests, and easing the suffering is one of the two endings of Porte Forest
    private static readonly string[] LeftOut = ["dugon", "easedTheSuffering"];

    [Test]
    public void QuestsWithALegendMark_ShouldBeInTheEventList()
    {
        using var world = new QuestWorld();

        using var events = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(QuestWorld.RepositoryRoot, "Data", "Configuration", "MetaData", "Events.json")));

        var ids = events.RootElement
                        .EnumerateArray()
                        .Select(entry => entry.GetProperty("id").GetString())
                        .ToList();

        ids.Should().OnlyHaveUniqueItems().And.Contain("pathAdvancement").And.NotContain(LeftOut);

        world.Get<QuestRegistry>()
             .Quests
             .SelectMany(
                 quest => quest.Data
                               .Steps
                               .SelectMany(step => step.Choices.Select(choice => choice.Rewards).Append(step.Rewards))
                               .Append(quest.Data.Rewards))
             .Select(rewards => rewards?.LegendMark?.Key)
             .OfType<string>()
             .Except(LeftOut)
             .Should()
             .BeSubsetOf(ids);
    }
}
