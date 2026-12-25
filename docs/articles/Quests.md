# Quests

A quest is a single file in `Data/Configuration/Quests`. It holds who can start the quest, what has to be done, what is said
along the way, and the rewards. The server connects it to the npcs, monsters and map tiles by itself, so their own files
don't need to mention the quest.

Quests are read when the server starts, so restart the server after changing one.

All properties are described
in [QuestSchema](https://github.com/linguinyjo/Chaos-Server/blob/master/Chaos.Schemas/Templates/QuestSchema.cs). For a
complete example, see `generalsOfDarkness.json`.

## Example

```json
{
  "templateKey": "ratProblem",
  "title": "Rat Problem",
  "requires": { "minLevel": 5, "maxLevel": 15 },
  "start": {
    "npc": "edric",
    "pages": ["Rats have got into our supplies.", "Will you help?"],
    "choices": [
      { "text": "Yes", "outcome": "Continue", "pages": ["Bring me 5 tails."] },
      { "text": "No", "outcome": "Stop" }
    ]
  },
  "steps": [
    {
      "key": "bringTails",
      "type": "Bring",
      "npc": "edric",
      "items": [{ "item": "ratTail", "count": 5, "droppedBy": ["rat"] }],
      "reminders": [{ "npc": "edric", "text": "I need 5 rat tails." }],
      "pages": ["Well done!"]
    }
  ],
  "rewards": { "experience": 500, "gold": 100 }
}
```

## Steps

Steps are done in order. The player moves to the next one as soon as a step is completed.

| Type     | What the player does                                         | Uses                                  |
|----------|--------------------------------------------------------------|---------------------------------------|
| `Talk`   | Talks to an npc                                              | `npc`, `pages`                        |
| `Bring`  | Brings items to an npc, who takes them                       | `npc`, `pages`, `items`, `reminders`  |
| `Kill`   | Kills a number of monsters                                   | `monsters`, `message`, `summon`       |
| `Visit`  | Walks onto a tile, optionally starting a conversation        | `map`, `tiles`, `message` or `pages`  |
| `Wait`   | Comes back to an npc later                                   | `npc`, `pages`, `waitMinutes`         |
| `Say`    | Says something out loud near an npc                          | `npc`, `pages`, `phrases`             |
| `Custom` | Anything else, completed by code (see [below](#custom-code)) |                                       |

A `Visit` step can have `items` too. The player then has to carry them there, and they are taken. They can drop from
monsters just like those of a `Bring` step.

If the monster of a `Kill` step isn't normally there, use `summon` to make it appear when a player at that step walks onto
certain tiles. Walking onto them again brings it back if it is gone. See `pathOfTheChampion.json`.

`Kill` and `Visit` steps can also have their own `sound` and `animation`.

Any step can also have `reminders`, which are what npcs say while the step isn't finished, and `rewards` of its own.

## Conversations

Each entry in `pages` is one dialog window. The step is completed, items are taken and rewards are given when the **last**
page is shown. A player who closes the window before that can simply start the conversation again.

When that page completes a step and the same npc already has the next step to talk about, such as asking for the items
the quest was just started for, the conversation carries straight on to it.

If there are `choices`, they are shown on the last page. The `outcome` of each choice is one of:

- `Continue`: the quest moves on
- `Stop`: nothing changes, the player can come back
- `Fail`: the player has to wait before trying this step again
- `Restart`: the player has to wait, and then start the whole quest again

If the npc should offer the quest as an answer in a menu further on in a conversation, put the key of that menu in the
`dialog` of `start`.

If the npc normally shows a menu, the quest's title is added to it as an option. Otherwise the npc starts talking about the
quest straight away.

## Failing

`failure` sets how long players have to wait after failing, and what npcs say. It is needed if any choice uses `Fail` or
`Restart`, or if any step has a `timeLimitMinutes`. Running out of time restarts the quest. Use `stepWaitText` if npcs should
say something else to players who only have to retry a step.

## Kills and groups

A kill belongs to whoever did the most damage, like experience and loot. It counts for every member of their group on the same
map, unless the step has `"sharedWithGroup": false`. Quest items from `droppedBy` go straight into the bag of each player that still needs them, with a
message such as "Goblin Armor: 12/50".

A step with a `weapon` counts kills differently: only for the player who lands the killing blow, and only if they hit that
monster with nothing but that weapon. Others can still help. See `pathOfTheGladiator.json`.

## Items that can be lost

Players drop what they carry when they die. If the quest can't go on without an item it gave them, add `replaceItem` to a
reminder: that npc then gives another one to players who no longer have it.

## Mistakes

When the server starts, every quest is checked. A quest with a mistake, such as a misspelled item, an npc that doesn't exist
or a tile outside the map, is disabled and reported in the log. Other quests are not affected. The same check is part of
`Chaos.Quests.Tests`, so it can be run without starting the server.

## Changing a quest players have already started

Progress is saved under the quest's `templateKey` and the `key` of the step, so don't rename those. Adding steps is safe.
Players whose step no longer exists have to start the quest again.

When replacing an older scripted quest, use `importProgress` to say which step matches each value of its old enum. Keep the
enum in the code, because characters that have it saved can't be loaded without it.

## Custom code

For the rare quest that needs something special, derive a class from `QuestHook` and put its name, without `QuestHook` at the
end, in the quest's `script` property. It can add a requirement, and is told when the quest is started and when a step or the quest is completed. To complete
a `Custom` step, call `QuestService.CompleteStep`.
