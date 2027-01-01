# Armour dyes by town

Each cell is **icon / worn sprite** (`panelSprite` / `displaySprite` in the item files).

The town of each dye comes from the picture names on [da-wizard.com](https://www.da-wizard.com/armor.html) (`_m`, `_r`, `_l`, `_s`, `_o`). Only Oren is named in words on the site; Mileth, Rucesion, Loures and Suomi are read from the letters. The numbers were found by matching those pictures to the icons in the game files, then pairing each icon with its worn sprite by colour and by eye (2026-12-20).

Oren versions are a different design, not a recolour. The site lists them separately, with their own AC. Here they are a dye like the others, so the stats stay the same.

**How it works in the game:** each armour's item file lists its dyes under `dyes`, by town. A tailor dyes the armour in the first inventory slot for 50% of its shop price (`pricePercent` in `generic_dye_armor.json`). Dyed armour can be dyed again by another town, but a dye can't be taken off. Dyed items remember their town, so correcting a sprite in the item file also corrects armour that players already have.

| Town | NPC | Map |
|---|---|---|
| Mileth | Brody | `milethGoodsShop` |
| Rucesion | Huberto | `rucesionGoodsShop` |
| Loures | Lowell | `loures2FloorWeaponStorage` |
| Suomi | Valdemar | `suomiArmorShop` |
| Oren | Octavio | `octaviosArmory` |

To let another NPC dye armour, add `"dyeArmor": { "town": "Mileth" }` to the `scriptVars` of the merchant and an option for `generic_dye_armor` to its dialog.

## Warrior

| Armour | For | Plain | Mileth | Rucesion | Loures | Suomi | Oren |
|---|---|---|---|---|---|---|---|
| Leather Tunic | Men | 97 / 2 | 370 / 66 | 368 / 64 | 369 / 65 | 367 / 63 | 1620 / 246 |
| Jupe | Men | 102 / 7 | 372 / 44 | 373 / 45 | 374 / 46 | 371 / 43 | - |
| Lorica | Men | 107 / 12 | 376 / 84 | 375 / 83 | 377 / 85 | 378 / 86 | 1622 / 248 |
| Kasmanium Armor | Men | 147 / 17 | - | - | - | - | 1621 / 247 |
| Chainmail | Men | 152 / 22 | 755 / 143 | 756 / 144 | 758 / 146 | 757 / 145 | - |
| Leather Bliaut | Women | 116 / 2 | 430 / 66 | 428 / 64 | 429 / 65 | 427 / 63 | 1645 / 246 |
| Cuirass | Women | 121 / 7 | 431 / 43 | 433 / 45 | 432 / 44 | 434 / 46 | - |
| Cotehardie | Women | 126 / 12 | 437 / 85 | 436 / 84 | 438 / 86 | 435 / 83 | - |
| Kasmanium Hauberk | Women | 157 / 17 | 802 / 146 | 799 / 143 | 801 / 145 | 800 / 144 | 1647 / 248 |

## Monk

| Armour | For | Plain | Mileth | Rucesion | Loures | Suomi | Oren |
|---|---|---|---|---|---|---|---|
| Dobok | Men | 98 / 3 | 382 / 82 | 380 / 80 | 381 / 81 | 379 / 79 | 1605 / 231 |
| Culotte | Men | 108 / 13 | 388 / 59 | 390 / 61 | 389 / 60 | 387 / 62 | 1606 / 232 |
| Earth Garb | Men | 103 / 8 | 384 / 100 | 385 / 101 | 386 / 102 | 383 / 99 | 1607 / 230 |
| Earth Bodice | Women | 117 / 3 | 440 / 80 | 442 / 82 | 439 / 79 | 441 / 81 | 1630 / 231 |
| Lotus Bodice | Women | 122 / 8 | 445 / 61 | 443 / 59 | 446 / 62 | 444 / 60 | 1631 / 232 |
| Moon Bodice | Women | 127 / 13 | 449 / 101 | 450 / 102 | 447 / 99 | 448 / 100 | 1632 / 233 |

## Priest

| Armour | For | Plain | Mileth | Rucesion | Loures | Suomi | Oren |
|---|---|---|---|---|---|---|---|
| Cowl | Men | 100 / 5 | 416 / 76 | 418 / 78 | 417 / 77 | 415 / 75 | 1610 / 236 |
| Galuchat Coat | Men | 105 / 10 | 420 / 56 | 421 / 57 | 419 / 55 | 422 / 58 | 1611 / 237 |
| Mantle | Men | 110 / 15 | 423 / 95 | 426 / 98 | 424 / 96 | 425 / 97 | 1612 / 238 |
| Gorget Gown | Women | 119 / 5 | 475 / 75 | 476 / 76 | 477 / 77 | 478 / 78 | 1635 / 236 |
| Mystic Gown | Women | 124 / 10 | 480 / 56 | 479 / 55 | 482 / 58 | 481 / 57 | 1636 / 237 |
| Elle | Women | 129 / 15 | 486 / 98 | 484 / 96 | 485 / 97 | 483 / 95 | 1637 / 238 |

## Rogue

| Armour | For | Plain | Mileth | Rucesion | Loures | Suomi | Oren |
|---|---|---|---|---|---|---|---|
| Bardocle | Men | 154 / 24 | 771 / 127 | 773 / 129 | 772 / 128 | 774 / 130 | 1616 / 242 |
| Scout Leather | Men | 99 / 4 | 392 / 68 | 393 / 69 | 394 / 70 | 391 / 67 | 1615 / 241 |
| Dwarvish Leather | Men | 104 / 9 | 397 / 49 | 396 / 48 | 398 / 50 | 395 / 47 | 1619 / 245 |
| Paluten | Men | 109 / 14 | 400 / 88 | 401 / 89 | 402 / 90 | 399 / 87 | 1618 / 244 |
| Cotte | Women | 118 / 4 | 451 / 67 | 453 / 69 | 452 / 68 | 454 / 70 | 1640 / 241 |
| Brigandine | Women | 123 / 9 | 455 / 47 | 457 / 49 | 456 / 48 | 458 / 50 | 1641 / 242 |
| Corsette | Women | 128 / 14 | 459 / 87 | 461 / 89 | 462 / 90 | 460 / 88 | 1642 / 244 |

## Wizard

| Armour | For | Plain | Mileth | Rucesion | Loures | Suomi | Oren |
|---|---|---|---|---|---|---|---|
| Gardcorp | Men | 101 / 6 | 405 / 73 | 404 / 72 | 406 / 74 | 403 / 71 | 1625 / 251 |
| Journeyman | Men | 106 / 11 | 409 / 53 | 408 / 52 | 410 / 54 | 407 / 51 | 1626 / 252 |
| Lorum | Men | 111 / 16 | 413 / 93 | 412 / 92 | 414 / 94 | 411 / 91 | 1627 / 255 |
| Magi Skirt | Women | 120 / 6 | 464 / 72 | 465 / 74 | 466 / 73 | 463 / 71 | 1650 / 251 |
| Benusta | Women | 125 / 11 | 468 / 52 | 470 / 54 | 467 / 51 | 469 / 53 | 1651 / 252 |
| Stoller | Women | 130 / 16 | 474 / 94 | 471 / 91 | 473 / 93 | 472 / 92 | 1652 / 253 |

## Notes

- **Earth Garb** used to have the Oren look (1607 / 230) on the server. It now has the plain look (103 / 8), and the old one is its Oren dye. Sprite 233 looks the same as 230 but has no punch and kick frames.
- **Kasmanium Armor** (men) has no town dyes on the site, only an Oren version.
- **Lyrical** and **Quilas** are not on the site. They have four other worn colours each (274-277 and 278-281), but no dyed icons were found next to their own.
- **Jupe, Cuirass and Cotehardie** have no Oren version on the site.
- **Journeyman and Benusta:** the site's dyed pictures are drawn slightly differently from the game's icons, so these were matched by closest colour, not exactly.
