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


SCRIPTS = REPO / "Chaos" / "Scripting" / "QuestScripts"


def words(name: str) -> str:
    return re.sub(r"(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ", name).strip()


def scripted_quests(imported, items, monsters, npcs, maps):
    """Reads each quest folder under Chaos/Scripting/QuestScripts. These quests are code, so this is what can be
    found in it: the stages (the status enum), rewards, level and class checks, item and monster keys, how long
    before it can be done again, and which NPCs, monsters, items and map tiles use its scripts."""
    lower = {kind: {k.lower(): k for k in table} for kind, table in
             (("item", items), ("monster", monsters), ("npc", npcs), ("map", maps))}

    # every template and map file, read once, to find what uses each script key
    users = []

    for path in list((CONFIG / "Templates").rglob("*.json")) + list((CONFIG / "MapInstances").rglob("*.json")):
        text = path.read_text(encoding="utf-8-sig", errors="replace")
        users.append((path, text.lower()))

    def who_uses(keys):
        found = {"npcs": set(), "monsters": set(), "items": set(), "maps": set()}

        for path, text in users:
            if not any(f'"{k.lower()}"' in text for k in keys):
                continue

            parts = path.relative_to(CONFIG).parts

            if parts[0] == "MapInstances":
                map_id = parts[-2]

                if map_id.lower() in lower["map"]:
                    found["maps"].add(lower["map"][map_id.lower()])
            elif parts[1] == "Merchants":
                key = (load_json(path) or {}).get("templateKey", path.stem)
                found["npcs"].add(lower["npc"].get(key.lower(), key))
            elif parts[1] == "Dialogs":
                # dialogs sit in a folder named after their NPC, such as Dialogs/mileth/riona
                for folder in reversed(parts[2:-1]):
                    if folder.lower() in lower["npc"]:
                        found["npcs"].add(lower["npc"][folder.lower()])
                        break
            elif parts[1] == "Monsters":
                key = (load_json(path) or {}).get("templateKey", path.stem)
                found["monsters"].add(lower["monster"].get(key.lower(), key))
            elif parts[1] == "Items":
                key = (load_json(path) or {}).get("templateKey", path.stem)
                found["items"].add(lower["item"].get(key.lower(), key))

        return {k: sorted(v) for k, v in found.items()}

    quests = {}

    if not SCRIPTS.exists():
        return quests

    folders = [d for d in SCRIPTS.rglob("*") if d.is_dir() and d.name != "Engine"
               and any(f.suffix == ".cs" for f in d.iterdir())]

    for folder in sorted(folders):
        files = sorted(f for f in folder.glob("*.cs"))
        code = "\n".join(f.read_text(encoding="utf-8-sig", errors="replace") for f in files)
        enums = re.findall(r"enum\s+(\w+)\s*\{([^}]*)\}", code)

        # quests already moved to the quest engine keep their old enum only to carry players' progress over
        if enums and all(name in imported for name, _ in enums):
            continue

        # quests switched off, such as the Goblin alliance, can't be played
        if re.search(r"\bIsEnabled\s*=\s*false\b", code):
            continue

        # one list of stages per status enum; a quest can have more than one, such as Terror's
        stages = []

        for name, body in enums:
            members = [words(m) for m in re.findall(r"^\s*(\w+)", body, re.M) if m not in ("None", "NotStarted")]

            if members:
                stages.append({"name": words(re.sub(r"(Quest)?(Status|Stage)$", "", name)), "stages": members})

        literals = set(re.findall(r'"([A-Za-z][\w]*)"', code))
        pick = lambda kind: sorted({lower[kind][l.lower()] for l in literals if l.lower() in lower[kind]})
        classes = sorted(set(re.findall(r"BaseClass\.(\w+)", code)))
        levels = [int(n) for op, n in re.findall(r"Level\s*(>=|>)\s*(\d+)", code)]
        levels = [n + 1 if op == ">" else n for (op, _), n in zip(re.findall(r"Level\s*(>=|>)\s*(\d+)", code), levels)]
        max_levels = [int(n) - (1 if op == "<" else 0) for op, n in re.findall(r"Level\s*(<=|<)\s*(\d+)", code)]
        waits = [(int(n), unit) for unit, n in re.findall(r"TimeSpan\.From(Seconds|Minutes|Hours|Days)\((\d+)\)", code)]
        script_keys = [f.stem[:-len("Script")] for f in files if f.stem.endswith("Script")]
        used = who_uses(script_keys)

        # shared code for other quests isn't a quest itself, and neither is a status enum kept only for old saves
        if (not stages and not any(used.values())) or not script_keys:
            continue

        exp = [int(n) for n in re.findall(r"GiveExperience\((\d+)", code)]
        gold = [int(n) for n in re.findall(r"TryGiveGold\((\d+)", code)]
        marks = re.findall(r"new LegendMark\(\s*\$?\"([^\"]+)\"", code)
        given = re.findall(r"(?:ItemFactory\.Create|CreateItem|GiveItem\w*)\(\s*\"(\w+)\"", code)
        given = sorted({lower["item"].get(k.lower(), k) for k in given})

        rel = folder.relative_to(SCRIPTS)
        key = "script:" + "/".join(rel.parts)
        main = next((f.stem[:-len("QuestScript")] for f in files if f.stem.lower() == folder.name.lower() + "questscript"), folder.name)
        title = words(main).replace(" Of ", " of ").replace(" A ", " a ").replace(" To ", " to ").replace(" The ", " the ")

        quests[key] = {
            "templateKey": key,
            "title": title[0].upper() + title[1:],
            "scripted": True,
            "folder": "/".join(rel.parts[:-1]),
            "source": ["Chaos/Scripting/QuestScripts/" + "/".join(f.relative_to(SCRIPTS).parts) for f in files],
            "requires": {k: v for k, v in {
                "minLevel": min(levels) if levels else None,
                "maxLevel": max(max_levels) if max_levels else None,
                "classes": classes or None}.items() if v},
            "stages": stages,
            "rewards": {k: v for k, v in {
                "experience": exp,
                "gold": gold,
                "items": {k: 1 for k in given} or None,
                "legendMarks": marks}.items() if v},
            "waits": [f"{n} {unit.lower()[:-1] if n == 1 else unit.lower()}" for n, unit in waits],
            "mentions": {"items": pick("item"), "monsters": pick("monster"), "maps": pick("map")},
            "usedBy": used
        }

    return quests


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
    # GM tools aren't part of the game players see
    spells = {k: s for k, s in templates("Spells").items() if s["_folder"] != "gm"}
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

        # the server finds a loot table by its file name, not by the "key" written inside it
        if isinstance(data, dict):
            loot[path.stem.lower()] = data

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

    # quests still written as scripts: what can be read from the code, and who uses it
    imported = {q.get("importProgress", {}).get("enum") for q in
                (load_json(p) for p in (CONFIG / "Quests").rglob("*.json")) if isinstance(q, dict)}
    out_quests.update(scripted_quests(imported, out_items, out_monsters, out_merchants, maps))

    data = {
        "quests": out_quests,
        "items": out_items,
        "skills": out_skills,
        "spells": out_spells,
        "monsters": out_monsters,
        "npcs": out_merchants,
        "maps": maps,
        # written by hand: what each class is for
        "classInfo": load_json(Path(__file__).resolve().parent / "classes.json") or {}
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
