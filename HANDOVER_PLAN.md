# Chaos-Server handover: review summary and plan

Review date: 2026-12-19. Branch: `merge-in-chaos-latest-v2` at `7c92ea65`, plus uncommitted work.
Status: steps 1 and 2 are done and merged (2026-12-19), except a content checker for anything other than quests and the decisions listed under open questions. Step 3 is done on the `quest-engine` branch, and still needs an in-game check.

Scope: structure, combat/progression code, one quest end to end, uncommitted code changes, and automated checks over all game data. Not a line-by-line review.

## Current state

- **Build:** 0 errors. Server started cleanly on a copy of the data. No client login was tested.
- **Tests:** 2,592 of 2,595 pass.
  - 2 failures in `Chaos.Time.Tests`: the tests predate the game calendar origin moving to 2024.
  - 1 timing test in `Chaos.Common.Tests` (`FifoSemaphoreSlim`), possibly flaky.
- **Upstream:** contains everything in Sichii's `develop` as of the last fetch (latest commit 2025-12-23).
- **Other folders:** `Chaos-website` is a small early site, `Chaos-data` is a partial data copy from March 2025, `Chaos-release` is a build plus data.

| Content | Amount |
|---|---|
| Maps set up | 205 of 2,218 available |
| Maps with monsters | 76 |
| NPCs placed | 82 |
| Warps and other trigger tiles | 1,542 |
| Monsters | 172, only 1 in levels 50-59 |
| Items | 208, very few in the 20s and 30s or above 50 |
| Dialogs | 394 |
| Quest lines | 12 |

## Mapping from video

Pictures alone are unreliable: 577 maps are exact duplicates of another map. The client saves each map it downloads as `maps/lod<MapId>.map`, so it can supply the ID.

1. Copy the client and empty the copy's `maps` folder.
2. Run a small script that logs each new map file and its arrival time.
3. Record while walking around, then match the log to the video.

- **Gives:** map IDs, names, warp coordinates on both sides, NPC positions, readable dialog.
- **Does not give:** drop rates, monster stats, spawn timers, hidden quest conditions, unclicked dialog branches.
- **Recording:** native resolution, coordinates visible, pause on both sides of each warp, click through every dialog. Needs `ffmpeg` installed to extract frames.
- **Untested against the official server.** Start with a 5-10 minute recording of one town.

## Known problems

- **Quest cost:** each quest has its own C# classes, with some dialog text in code.
- **Broken content:** fixed, apart from the open questions below. Correction to the first review: Alexios *bought* (not sold) 12 belts and 8 necklaces that don't exist, and that stopped the Undine armour shop from loading. All 205 maps now load.
- **Content lookup is by filename**, not by the key inside the file. 18 mismatched keys were fixed; keep the two identical.
- **Fixed bugs:** Claw Fist's double bonus, `Puinsein` and `Poison` overwriting each other. Spare a Stick and Generals of Darkness rewards now go to the bank if they would put the player over the weight limit. They were not being lost before, because handing in the quest items always freed enough slots.
- **No tests** for quests, combat or content.
- **vorlof.com:** lists monsters, drops, vendors and quests. No map IDs on the few pages checked. `robots.txt` blocks AI crawlers including Claude's, so ask the owner before collecting data in bulk.
- **Official content:** check the game's terms on recording and reuse, especially before running publicly.
- **Playtesting and balance** stay with the project owner.

## Advanced classes: current state

Classes: Champion/Gladiator, Assassin/Archer, Elementalist/Enchanter, Bishop/Bard, Druid/Disciple.

- **Fixed:** choosing a class now sets the class that abilities, trainers and gear check. The offer appears at level 50 or above, base classes cap at 50, and worn gear goes to the bank. Stats and level reset to 1 and up to 10 unspent points carry over.
- **No quest:** it is only a conversation.
- **Archer** has no dialog. Assassin can be picked but has no abilities yet.
- **Abilities:** Elementalist 21, Champion 12, Gladiator 11, Bard 10, Enchanter 10, Bishop 8, Disciple 7, Druid 2, Assassin 0, Archer 0. Only one is learned after level 71.

## Rogue bows

- **How attack art works:** each armour sprite has its own frames per animation set in the client's khan archives (`mu###e.epf` for male armour; `b` priest, `c` warrior, `d` monk, `e` rogue, `f` wizard). Bow Shot is frames 8-15 of `e`. If the armour's frames are blank, the attack doesn't show. Check the armour's own `u` file: the `i` files with the same number are different outfits.
- **Tested in game (2026-12-19):** after changing `JumpAttack` to `BowShot`, the bow animates in Quilas (267) only. Sprites 4, 9, 14 and 24 have stab frames but blank bow frames, for both male and female. An earlier note here that they were complete was wrong.
- **An attack needs two things in the client:** the frames, and the armour's number in that attack's row of `skill_e.tbl` in `legend.dat` (`skill_i.tbl` is the same for overcoats, sprite 1000+). Row 14 is Bow Shot (`e` frames 8-15), row 15 Heavy Bow Shot (16-27), row 16 Volley (28-35). Rows 3-5 are the monk attacks (kick, punch, heavy kick).
- **Sprites with bow frames that are also listed for bows:** 267, 278-281, 293, 308-311, 330, 331, 337, 348-352, 369-373. Others (341, 360-362, 364-366, 374, 378, 381, 382, 386) have the frames but are not listed.
- **Adding bows to the classic rogue armours:** draw the missing frames for sprites 4, 9, 14 (male and female) and 24 (male), put them in the `khan` archives, and add 4, 9, 14 and 24 to rows 14-16. All players then need the changed `khan` files and `legend.dat`.
- **Trial passed (2026-12-19):** male Scout Leather (sprite 4) now shoots a bow in a separate client copy, `C:\KRU\Dark Ages Bow Trial`. Changed: `mu004e.epf` in `khanmtz.dat`, `ma004e.epf` in `khanmad.dat` (frames 8-15 of each, based on Quilas) and row 14 of `skill_e.tbl` in `legend.dat`. The scripts are in its `trial-tools` folder, so keep that folder.
- **Other male rogue armours (2026-12-19):** Dwarvish Leather (9), Paluten (14) and Bardocle (24) now have Bow Shot frames in the trial client and are in row 14; tested in game and approved. Scripts: `trial-tools\draw_rogue_m.py` and `install_rogue_m.py`. Row 14 is shared by men and women, so always draw both before listing a sprite.
- **Female rogue armours (2026-12-19):** Cotte (4), Brigandine (9) and Corsette (14) now have Bow Shot frames for the trial client, in `khanwtz.dat`; tested in game and approved. Scripts: `trial-tools\draw_rogue_f.py` and `install_rogue_f.py`. The full set of changed client files is `khanmad.dat`, `khanmtz.dat`, `khanwtz.dat` and `Legend.dat`.
- **Earth Garb (230) fixed in the trial client (2026-12-19):** it had punch frames but was missing from rows 3-5 of `skill_e.tbl`. Adding 230 to those rows made the punch show in game; kicks use the same lists but have not been tested. Script: `trial-tools\earthgarb.py`. The normal client still needs the changed `legend.dat`.
- **Priest song art (2026-12-27):** Play Notes is frames 6-13 of the `b` files plus rows 9 and 10 of `skill_e.tbl`. All 18 priest sprites (5, 10, 15 and their dyed versions 55-58, 75-78, 95-98, 236-238), male and female, now have the frames. Changed: `khanmtz.dat`, `khanwtz.dat`, `Legend.dat` (same set as the bows). Scripts: `trial-tools\draw_priest_song.py` and `install_priest_song.py`; `install-priest-songs.bat` in the trial client swaps the `.new` files in and backs up the old ones. Approved in game by the owner (2026-12-27).
- **Still open:** `rogueAssail` has range 1, so a bow only hits the adjacent tile. Only one bow exists (Wooden Bow, level 11).

## Suggested order

1. Commit the current work.
2. Fix the bugs (including advanced class selection) and broken references, and add a content checker that runs on every change.
3. Build a reusable, data-driven quest system and convert one existing quest to prove it. Done: one file per quest in `Data/Configuration/Quests`, explained in `docs/articles/Quests.md`. Generals of Darkness is converted and matches a recording of the scripted version. Next: build one new quest, then convert the others gradually. The White, Green and Blue Dugon quests are converted too, and the Yellow Dugon (44, Brawlfish) is new. The old ones could not be finished before, because Kyros stopped offering them once started.
   - Later Dugons (55 and up) still have to be designed. Ideas for what the monk says, after "Sabonim, I understand ...": Purple (synthesis) "the unity of body and spirit", Brown (endurance) "the strength of patience", Red (power) "the fire within", Black (harmony) "the endless journey". Suggested for Purple: the Karlopos Kraken. They also need an item and a grove.
4. Run the one-town recording test.
5. Work zone by zone, starting with the level 50-59 gap.

- **Later: a game launcher** that downloads our custom client files, patches in updates and starts the game pointed at our server. Not a task for now (owner, 2026-12-19). Needed before players can see custom art such as the rogue bow frames. Spark (the current launcher, C# source available) could be a starting point; check its licence first.

## Design decisions (from discussion, 2026-12-19)

- Some areas should require a group. Deep East Woodlands and PC (assumed to mean Pravat Caves) should need at least 2 players.
- The Mileth Crypt should be more solo friendly.
- Classes should not all solo equally well.
- Group areas are gated by danger (monster damage, poisons, other spells), not by a hard player-count rule.
- Keep a group experience penalty so soloing doesn't feel terrible, but soften it. Proposed: each player's share goes up by 10 points, i.e. 2: 80%, 3: 70%, 4: 60%, 5: 50%, 6: 40%, 7: 35%, 8: 30%, 9: 20%. Applied 2026-12-19 in `DefaultExperienceFormula.cs`. `MaxGroupSize` is 8, so the 9+ values are unused.
- Progression: base class 1-50, then a quest to pick an advanced class, restart at level 1, then level to 99.
- Players keep their base-class abilities after advancing (a Druid is still partly a Monk).
- The second 1-50 should be much quicker. The extra strength comes from already having all the base class's 1-50 abilities, not from a separate stat bonus.
- First advanced class to build: Assassin. Rogues have been neglected. Rough role agreed (high single-target damage from behind or hiding, fragile), but **do not design it yet**: the owner has Google Docs with design choices to share later.
- Balance simulator: built on the server's own formulas, after the bug fixes in step 2.

## Open questions

- After the reset to 3 in every stat, 100 HP and 50 MP, are the kept abilities usable and strong enough? Check mana costs and stat scaling in the simulator.
- Piet Dungeon 7 leads to `pietDungeon8`, which doesn't exist. Build it, or remove the exit?
- Porte Forest 2-L: removed on 2026-12-19. Its three stray exits at (26-28, 0) left a test character stuck on a black screen. The server does not check that a warp destination is inside the map, so the content checker should.
- Three files exist twice, and only one of each is used: `snowSecret`, `twoHandedAttack` (level 1 test version and level 71 Gladiator version) and `poison`. Which should stay?
- Target hours for 1-50 and 1-99 (owner unsure). Rough current estimate for solo 1-50 without quests: about 6,200 kills.
- Which classes should solo well, and which should rely on groups?
