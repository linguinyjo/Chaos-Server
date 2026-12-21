"""
Builds the game data browser: a page you open in your browser to look up classes, skills, spells, items, monsters,
NPCs and quests, and see how they connect (who sells an item, what drops it, where a monster spawns, who teaches a spell).

It only reads the server's own files, and writes the page next to the map viewer in Tools/MapViewer/out, so maps link
straight into the map viewer. Run it again after changing data, then refresh the page.

    python Tools/MapViewer/build_game_data.py
"""

import json
import re
import shutil
from collections import defaultdict
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
CONFIG = REPO / "Data" / "Configuration"
OUT = Path(__file__).resolve().parent / "out"
PAGE = Path(__file__).resolve().parent / "page"


def load_json(path: Path):
    try:
        return json.loads(path.read_text(encoding="utf-8-sig"))
    except ValueError:
        print(f"  skipped {path.relative_to(REPO)}: not valid JSON")
        return None


def templates(folder: str) -> dict[str, dict]:
    """Every template in a folder by key, remembering the sub-folder it's filed under"""
    result = {}
    root = CONFIG / "Templates" / folder

    for path in sorted(root.rglob("*.json")):
        data = load_json(path)

        if not isinstance(data, dict) or "templateKey" not in data:
            continue

        data["_folder"] = "/".join(path.relative_to(root).parts[:-1])
        result[data["templateKey"]] = data

    return result


def lower_keys(d: dict) -> dict:
    """Template keys are matched without caring about case, as the server does"""
    return {k.lower(): k for k in d}


def class_name(text) -> str:
    return str(text).strip().lower() if text else ""


def compact(d):
    """Drops empty values, so the page only shows what's set"""
    if isinstance(d, dict):
        return {k: compact(v) for k, v in d.items() if v not in (None, "", [], {}) and not k.startswith("_")}

    if isinstance(d, list):
        return [compact(v) for v in d]

    return d


def main():
    items = templates("Items")
    skills = templates("Skills")
    spells = templates("Spells")
    monsters = templates("Monsters")
    merchants = templates("Merchants")

    item_keys, skill_keys, spell_keys, monster_keys, merchant_keys = map(
        lower_keys, (items, skills, spells, monsters, merchants))

    def find(keys, key):
        return keys.get(str(key).lower()) if key else None

    # loot tables
    loot = {}

    for path in sorted((CONFIG / "LootTables").rglob("*.json")):
        data = load_json(path)

        if isinstance(data, dict) and "key" in data:
            loot[data["key"].lower()] = data

    # where things are: every map instance's NPCs and spawns
    maps = {}
    npc_places = defaultdict(list)
    spawn_places = defaultdict(list)

    for instance_path in sorted((CONFIG / "MapInstances").rglob("instance.json")):
        folder = instance_path.parent
        instance = load_json(instance_path)

        if not isinstance(instance, dict):
            continue

        map_id = instance.get("instanceId", folder.name)
        maps[map_id] = {"id": map_id, "name": instance.get("name", map_id), "area": folder.parent.name}

        for npc in load_json(folder / "merchants.json") or [] if (folder / "merchants.json").exists() else []:
            key = find(merchant_keys, npc.get("merchantTemplateKey"))

            if key:
                npc_places[key].append({"map": map_id, "at": npc.get("spawnPoint", "")})

        for spawn in load_json(folder / "monsters.json") or [] if (folder / "monsters.json").exists() else []:
            key = find(monster_keys, spawn.get("monsterTemplateKey"))

            if key:
                spawn_places[key].append({
                    "map": map_id,
                    "max": spawn.get("maxAmount"),
                    "perSpawn": spawn.get("maxPerSpawn"),
                    "everySecs": spawn.get("intervalSecs"),
                    "extraLoot": spawn.get("extraLootTableKeys", [])
                })

    # links between things
    sold_by = defaultdict(list)
    bought_by = defaultdict(list)
    taught_by = defaultdict(list)
    dropped_by = defaultdict(list)

    out_merchants = {}

    for key, m in merchants.items():
        sells = []

        for sale in m.get("itemsForSale", []):
            item = find(item_keys, sale.get("itemTemplateKey"))
            sells.append({"item": item or sale.get("itemTemplateKey"), "known": bool(item), "stock": sale.get("stock")})

            if item:
                sold_by[item].append(key)

        buys = []

        for raw in m.get("itemsToBuy", []):
            item = find(item_keys, raw)
            buys.append({"item": item or raw, "known": bool(item)})

            if item:
                bought_by[item].append(key)

        teaches = []

        for raw in m.get("skillsToTeach", []):
            skill = find(skill_keys, raw)
            teaches.append({"kind": "skill", "key": skill or raw, "known": bool(skill)})

            if skill:
                taught_by["skill:" + skill].append(key)

        for raw in m.get("spellsToTeach", []):
            spell = find(spell_keys, raw)
            teaches.append({"kind": "spell", "key": spell or raw, "known": bool(spell)})

            if spell:
                taught_by["spell:" + spell].append(key)

        out_merchants[key] = {
            "key": key,
            "name": m.get("name", key),
            "folder": m["_folder"],
            "sells": sells,
            "buys": buys,
            "teaches": teaches,
            "places": npc_places.get(key, [])
        }

    def drops_of(table_key):
        table = loot.get(str(table_key).lower())

        if not table:
            return []

        result = []

        for drop in table.get("lootDrops", []):
            item = find(item_keys, drop.get("itemTemplateKey"))
            result.append({"item": item or drop.get("itemTemplateKey"), "known": bool(item),
                           "chance": drop.get("dropChance"), "table": table["key"]})

        return result

    out_monsters = {}

    for key, m in monsters.items():
        drops = [d for table in m.get("lootTableKeys", []) for d in drops_of(table)]
        places = spawn_places.get(key, [])

        # loot that only drops where a spawn adds an extra table, listed once with every map it drops on
        extra = {}

        for place in places:
            for table in place["extraLoot"]:
                for d in drops_of(table):
                    entry = extra.setdefault((d["item"], d["table"]), {**d, "onlyOn": []})

                    if place["map"] not in entry["onlyOn"]:
                        entry["onlyOn"].append(place["map"])

        drops += extra.values()

        for d in drops:
            if d["known"]:
                dropped_by[d["item"]].append({"monster": key, "chance": d["chance"], "onlyOn": d.get("onlyOn", [])})

        stats = m.get("statSheet", {})
        out_monsters[key] = {
            "key": key,
            "name": m.get("name", key),
            "folder": m["_folder"],
            "level": stats.get("level", 0),
            "stats": stats,
            "exp": m.get("expReward"),
            "gold": [m.get("minGoldDrop"), m.get("maxGoldDrop")] if m.get("maxGoldDrop") else None,
            "aggroRange": m.get("aggroRange"),
            "timings": {k: m.get(k) for k in ("assailIntervalMs", "skillIntervalMs", "spellIntervalMs", "moveIntervalMs",
                                              "wanderIntervalMs")},
            "skills": [find(skill_keys, s) or s for s in m.get("skillTemplateKeys", [])],
            "spells": [find(spell_keys, s) or s for s in m.get("spellTemplateKeys", [])],
            "lootTables": m.get("lootTableKeys", []),
            "drops": drops,
            "places": places,
            "scripts": m.get("scriptKeys", []),
            "sprite": m.get("sprite")
        }

    def ability(kind, key, a):
        req = a.get("learningRequirements") or {}

        return {
            "kind": kind,
            "key": key,
            "name": a.get("name", key),
            "folder": a["_folder"],
            "class": class_name(a.get("class")),
            "level": a.get("level", 0),
            "description": a.get("description", ""),
            "isAssail": a.get("isAssail", False),
            "levelsUp": a.get("levelsUp", False),
            "cooldownMs": a.get("cooldownMs"),
            "castLines": a.get("castLines"),
            "spellType": a.get("spellType"),
            "category": a.get("spellCategory"),
            "requirements": compact({
                "gold": req.get("requiredGold"),
                "stats": req.get("requiredStats"),
                "items": req.get("itemRequirements"),
                "skills": req.get("prerequisiteSkills"),
                "spells": req.get("prerequisiteSpells")
            }),
            "scripts": compact(a.get("scriptVars", {})),
            "taughtBy": taught_by.get(f"{kind}:{key}", [])
        }

    out_skills = {k: ability("skill", k, s) for k, s in skills.items()}
    out_spells = {k: ability("spell", k, s) for k, s in spells.items()}

    out_items = {}

    for key, i in items.items():
        out_items[key] = {
            "key": key,
            "name": i.get("name", key),
            "folder": i["_folder"],
            "category": i.get("category", ""),
            "slot": i.get("equipmentType", ""),
            "class": class_name(i.get("class")),
            "level": i.get("level"),
            "circle": i.get("levelCircle"),
            "gender": i.get("gender"),
            "modifiers": i.get("modifiers", {}),
            "buyCost": i.get("buyCost"),
            "sellValue": i.get("sellValue"),
            "weight": i.get("weight"),
            "durability": i.get("maxDurability"),
            "maxStacks": i.get("maxStacks"),
            "enchantable": i.get("isModifiable", False),
            "dyeable": i.get("isDyable", False),
            "flags": [f for f in ("noTrade", "accountBound", "notMonk") if i.get(f)],
            "description": i.get("description", ""),
            "scripts": i.get("scriptKeys", []),
            "soldBy": sold_by.get(key, []),
            "boughtBy": bought_by.get(key, []),
            "droppedBy": dropped_by.get(key, [])
        }

    # quests, as written; the page links their NPCs, monsters, items and maps
    out_quests = {}

    for path in sorted((CONFIG / "Quests").rglob("*.json")):
        quest = load_json(path)

        if not isinstance(quest, dict) or "templateKey" not in quest:
            continue

        quest["folder"] = "/".join(path.relative_to(CONFIG / "Quests").parts[:-1])
        quest.pop("importProgress", None)
        out_quests[quest["templateKey"]] = quest

    data = {
        "quests": out_quests,
        "items": out_items,
        "skills": out_skills,
        "spells": out_spells,
        "monsters": out_monsters,
        "npcs": out_merchants,
        "maps": maps
    }

    OUT.mkdir(exist_ok=True)
    (OUT / "game-data.js").write_text("window.GAME = " + json.dumps(data, separators=(",", ":")) + ";\n",
                                      encoding="utf-8")

    for name in ("data.html", "data.css", "data.js"):
        shutil.copyfile(PAGE / name, OUT / name)

    print(f"Built {len(out_items)} items, {len(out_skills)} skills, {len(out_spells)} spells, "
          f"{len(out_monsters)} monsters, {len(out_merchants)} NPCs and {len(out_quests)} quests into {OUT / 'data.html'}")


if __name__ == "__main__":
    main()
