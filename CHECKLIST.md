# What to work on next

Written 2026-12-19. Tick things off as they are done. Background and earlier decisions are in `HANDOVER_PLAN.md`.

## 1. Class advancements, with a quest for each class

A base class reaches 50, does a quest to pick an advanced class, starts again at level 1 and goes to 99. Base abilities are kept.

Already there: the Path Temple lets players at the right level pick a class and resets them, but without a quest. Archer can't be picked. All class descriptions are placeholders ("The path of the Druid...").

**Needed first**

- [ ] Owner: share the Google Docs with the class designs
- [ ] Decide whether both classes of a path share most of a quest, or each gets its own
- [ ] Make the class change possible only by completing the quest

**For each class:** design, abilities, description, quest, armour, in-game test

| Base | Class | Abilities now | Design | Abilities | Description | Quest | Armour | Tested |
|---|---|---|---|---|---|---|---|---|
| Rogue | Assassin (first) | 0 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Rogue | Archer | 0 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Warrior | Champion | 12 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Warrior | Gladiator | 11 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Wizard | Elementalist | 21 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Wizard | Enchanter | 10 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Priest | Bishop | 8 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Priest | Bard | 10 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Monk | Druid | 2 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |
| Monk | Disciple | 7 | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] |

"Abilities now" counts the skill and spell files for that class. It doesn't mean they are finished.

## 2. Enchanting at an NPC

Keep the scrolls, but take them to an NPC and pay gold to enchant the item in the first inventory slot.

Already there: using a scroll from the bag enchants the item in the first slot. It always works up to +4. After that it works 66% of the time for weapons and 60% for armour, and a failure destroys the item. The highest level is +16. Scrolls exist for circles 2 and 3.

- [ ] Decide which NPC or NPCs do it
- [ ] Decide the price, and whether it goes up with the circle or the enchant level
- [ ] Decide whether the success chances and losing the item on a failure stay as they are
- [ ] Build the NPC conversation: show the item, price and chance, and ask before going ahead
- [ ] Stop scrolls from working straight from the bag
- [ ] Refuse items that are already at +16 (the scroll is used up for nothing now)
- [ ] Let Dar's enchant removal refresh the item straight away (players have to unequip and re-equip it now)
- [ ] Automated tests and an in-game test

## 3. Armour dyes

Each main town has its own dye for each type of armour. Players take the armour to an NPC in that town and pay to have it dyed.

Already there: items can have a colour, which is saved and shown in their name. Nothing in the game lets players change it. 75 items are marked as dyeable, but the setting is misspelled (`isDyable`, the server expects `isDyeable`), so it is ignored.

- [ ] Owner: copy in the dye table from vorlof.com. The site asks Claude not to read it automatically
- [ ] Decide how it works: pay the NPC to dye the item directly, or buy a dye and use it
- [ ] Decide the price, and whether a dye can be removed
- [ ] List the colour of each town for each type of armour: Mileth, Rucesion, Loures, Piet, Oren, and the others (Abel, Suomi, Tagor, Undine)
- [ ] Fix the misspelled setting, and check which items should be dyeable (it is also on rings and earrings)
- [ ] Choose a dye NPC in each town and build the conversation
- [ ] Check in game that the colours show correctly on every armour, for men and women
- [ ] Automated tests

## Suggested order

1. **Enchanting:** smallest, most of it exists.
2. **Dyes:** once the colour table is in. It can reuse the conversation for the item in the first slot.
3. **Classes:** the biggest. One class at a time, starting with Assassin, once the designs are shared.
