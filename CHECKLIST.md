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

Cian, in the magic shop in Mileth, enchants the item in the first inventory slot for a scroll and gold. Scrolls don't work from the bag any more.

How it works: the scrolls, prices, chances and the level from which it's announced are in `Templates/Dialogs/mileth/cian/cian_enchant_item.json`. The limits (never fails up to +4, highest level +16) are in `ItemEnchanter.cs`.

| Circle | Levels | Armour | Weapon |
|---|---|---|---|
| 2 | 11-40 | 2,500 | 5,000 |
| 3 | 41-70 | 10,000 (to be confirmed) | 20,000 (to be confirmed) |

Done on the `npc-enchanting` branch:

- [x] Cian shows the price, warns that the item can shatter (without saying the chance), and asks before going ahead
- [x] The chances are unchanged: never fails up to +4, then 66% for weapons and 60% for armour, and a failure destroys the item
- [x] Reaching +10 or higher is announced to everyone online
- [x] Scrolls don't work straight from the bag
- [x] Items at +16 are refused
- [x] Cian's enchant removal keeps the +level. It only removes other enchantments, such as elements, and takes effect straight away
- [x] "About Enchanting" explains how it works
- [x] Automated tests (`EnchantItemTests`)

To do:

- [ ] Owner: confirm the prices for circle 3
- [ ] In-game test
- [ ] Later: scrolls for circle 1 (levels 1-10). Needs two scroll items, two lines in the dialog file, and somewhere to find them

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

Done on the `armor-dyes` branch:

- [x] Make the full table: armour, town, icon, worn sprite
- [x] Tailors dye the armour in the first inventory slot for 50% of its shop price: Brody (Mileth), Huberto (Rucesion), Lowell (Loures), Valdemar (Suomi) and Octavio (Oren)
- [x] Armour can be dyed again for the same price. A dye can't be taken off (owner's decision)
- [x] Oren's versions are a dye, so the stats stay the same
- [x] Show the dye in the item's name, such as "Mileth Culotte"
- [x] Earth Garb has its plain look back (103 / 8)
- [x] Automated tests (`ArmorDyeTests`)

To do:

- [ ] Check in game that the dyes show correctly, for men and women
- [ ] Decide what to do with Kasmanium Armor (only has an Oren dye), Lyrical and Quilas (no dyes)
- [ ] Draw the bow frames for the dyed rogue armours, like the undyed ones

## Accuracy and Hit (design, not built)

- [ ] Accuracy for assails: your level (counted only up to the monster's level) + Dex + 2 × Hit against the monster's level (1.5 per level to 41, 1.75 from 42 to 71, above 71 still to decide)
- [ ] Hit on gear from level 50 up; a little on some level 41 gear is fine (Mythril Earrings +3, Iron Ruby Gauntlet +1 today)

## Suggested order

1. **Enchanting:** built, needs testing in game.
2. **Dyes:** built, needs testing in game.
3. **Classes:** the biggest. One class at a time, starting with Assassin, once the designs are shared.
