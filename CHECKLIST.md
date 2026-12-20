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

How it works (checked in the game files on 2026-12-19): a dyed armour is a different picture, not a tint. Each classic armour has four dyed versions, each with its own inventory icon and its own worn sprite.

- **Icons:** 367-486, in sets of four. 367-426 are the men's armours and 427-486 the women's.
- **Worn sprites:** 43-102, in sets of four, with separate pictures for men and women. Newer armours have sets elsewhere, such as Quilas (267) with 278-281 and Bardocle (24) with 127-130.
- **The two are not in the same order.** Example, Culotte (worn 13, icon 108):

| Dye | Icon | Worn |
|---|---|---|
| Grey and fire | 387 | 62 |
| Green | 388 | 59 |
| Red | 389 | 60 |
| Black | 390 | 61 |

- The server already saves an icon and a worn sprite for each item, so dyeing can change those two numbers. No extra item files are needed, and players don't need new client files.
- The full table of armour, town, icon and worn sprite is in `docs/armorDyes.md`. Four towns have dyes: Mileth, Rucesion, Loures and Suomi. Oren has its own separate design for most armours.
- 32 of the 35 armours have all four town dyes. Men's Kasmanium Armor, Lyrical and Quilas don't.
- The colour setting on items (`isDyable`) is something else and isn't needed for this. It is misspelled (the server expects `isDyeable`) and has no effect. Leave it.

To do:

- [x] Make the full table: armour, town, icon, worn sprite
- [x] Decide how it works: pay the NPC in the town to dye the armour in the first inventory slot
- [ ] Decide whether Oren's versions are sold as separate armours (as on da-wizard.com) or given as a dye
- [ ] Decide the price, whether armour can be dyed again, and whether a dye can be removed
- [ ] Change Earth Garb back to its plain look (103 / 8); the server uses the Oren version now
- [ ] Decide what to do with Kasmanium Armor, Lyrical and Quilas, which have no town dyes
- [ ] Choose a dye NPC in each town and build the conversation
- [ ] Show the dye in the item's name, such as "Mileth Culotte"
- [ ] Attack animations: the dyed rogue armours need the bow frames drawn too, like the undyed ones. Check the punch and kick lists for the dyed monk armours
- [ ] Check in game that every dye shows correctly, for men and women
- [ ] Automated tests

## Suggested order

1. **Enchanting:** smallest, most of it exists.
2. **Dyes:** the sprite table is ready. It can reuse the conversation for the item in the first slot.
3. **Classes:** the biggest. One class at a time, starting with Assassin, once the designs are shared.
