#region
using Chaos.Services.Quests;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Tests that mistakes in quest files are found, by making one mistake at a time in a quest that is otherwise fine
/// </summary>
[NotInParallel]
public sealed class QuestCheckerTests
{
    private const string QUEST = """
                                 {
                                   "templateKey": "KEY",
                                   "title": "Test",
                                   "requires": { "minLevel": 5, "maxLevel": 10 },
                                   "start": {
                                     "npc": "thibault", "pages": ["Hello"],
                                     "choices": [{ "text": "Yes", "outcome": "Continue" }, { "text": "No", "outcome": "Stop" }]
                                   },
                                   "steps": [
                                     {
                                       "key": "bring", "type": "Bring", "npc": "edric",
                                       "items": [{ "item": "goblinArmor", "count": 5, "droppedBy": ["ew6GoblinSoldier"] }],
                                       "reminders": [{ "npc": "edric", "text": "Bring it" }],
                                       "pages": ["Thanks"]
                                     },
                                     { "key": "visit", "type": "Visit", "map": "pravatHearth", "tiles": ["(14, 10)"] }
                                   ],
                                   "rewards": { "items": { "goblinArmor": 1 } }
                                 }
                                 """;

    //what to replace, what to replace it with, and what the checker should say about it
    private static readonly (string Old, string New, string Expected)[] Mistakes =
    [
        ("\"goblinArmor\", \"count\"", "\"goblinArmour\", \"count\"", "uses the item \"goblinArmour\", which doesn't exist"),
        ("{ \"goblinArmor\": 1 }", "{ \"nothing\": 1 }", "the reward of the quest uses the item \"nothing\""),
        ("{ \"goblinArmor\": 1 }", "{ \"goblinArmor\": 0 }", "must be at least 1"),
        ("ew6GoblinSoldier", "goblin", "uses the monster \"goblin\", which doesn't exist"),
        ("\"npc\": \"thibault\"", "\"npc\": \"tibault\"", "uses the npc \"tibault\", which doesn't exist"),
        ("\"map\": \"pravatHearth\"", "\"map\": \"hearth\"", "uses the map \"hearth\", which doesn't exist"),
        ("(14, 10)", "(140, 10)", "which is outside the map"),
        ("(14, 10)", "(0, 0)", "which is a wall"),
        ("\"key\": \"visit\"", "\"key\": \"bring\"", "more than one step called \"bring\""),
        ("\"key\": \"visit\"", "\"key\": \"completed\"", "can't be called \"completed\""),
        ("\"maxLevel\": 10", "\"maxLevel\": 4", "minimum level is higher"),
        ("\"outcome\": \"Continue\"", "\"outcome\": \"Stop\"", "none of them has the outcome Continue"),
        ("\"outcome\": \"Stop\"", "\"outcome\": \"Fail\"", "has no \"failure\""),
        ("\"title\"", "\"titel\"", "can't be read"),
        ("\"droppedBy\"", "\"dropedBy\"", "can't be read"),
        ("\"reminders\": [{ \"npc\": \"edric\", \"text\": \"Bring it\" }],", "", "needs a reminder from \"edric\""),
        ("\"type\": \"Visit\"", "\"type\": \"Kill\"", "doesn't say what to kill"),
        ("\"type\": \"Visit\"", "\"type\": \"Talk\"", "Talk steps don't use that"),
        ("\"tiles\": [\"(14, 10)\"]", "\"tiles\": [\"(14, 10)\"], \"items\": [{ \"item\": \"nothing\" }]", "uses the item \"nothing\""),
        (
            "\"type\": \"Visit\", \"map\": \"pravatHearth\", \"tiles\": [\"(14, 10)\"]",
            "\"type\": \"Kill\", \"monsters\": [{ \"name\": \"Goblin\", \"anyOf\": [\"ew6GoblinSoldier\"] }], "
            + "\"summon\": { \"monster\": \"crypt9Mimic\", \"map\": \"pravatHearth\", \"at\": \"(14, 10)\", \"tiles\": [\"(14, 10)\"] }",
            "which isn't one of the monsters to kill"),
        ("\"type\": \"Visit\"", "\"type\": \"Vist\"", "can't be read"),
        ("\"minLevel\": 5", "\"completedQuests\": [\"other\"]", "requires quests that don't exist"),
        ("\"minLevel\": 5", "\"completedQuests\": [\"KEY\"]", "requires quests that don't exist"),
        ("\"title\"", "\"script\": \"Missing\", \"title\"", "the script \"Missing\" doesn't exist"),
        ("\"templateKey\": \"KEY\"", "\"templateKey\": \"another\"", "must match the file name"),
        ("\"steps\": [", "\"steps\": null, \"title\": \"x\", \"importProgress\": null, \"rewards\": {} } [", "can't be read")
    ];

    [Test]
    public void EveryMistake_ShouldBeReported_AndDisableOnlyThatQuest()
    {
        var directory = Directory.CreateTempSubdirectory("quests");

        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "fine.json"), QUEST.Replace("KEY", "fine"));

            foreach ((var index, (var old, var @new, _)) in Mistakes.Index())
            {
                QUEST.Should()
                     .Contain(old);

                File.WriteAllText(
                    Path.Combine(directory.FullName, $"mistake{index}.json"),
                    QUEST.Replace(old, @new)
                         .Replace("KEY", $"mistake{index}"));
            }

            using var world = new QuestWorld(directory.FullName);
            var registry = world.Get<QuestRegistry>();

            foreach ((var index, (_, _, var expected)) in Mistakes.Index())
                registry.Problems
                        .Where(problem => problem.IsError && (problem.Quest == $"mistake{index}"))
                        .Select(problem => problem.Message)
                        .Should()
                        .Contain(message => message.Contains(expected), $"of mistake {index}, which should say: {expected}");

            registry.Quests
                    .Select(quest => quest.Key)
                    .Should()
                    .Equal("fine");
        } finally
        {
            directory.Delete(true);
        }
    }
}
