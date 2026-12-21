"""
Builds the map viewer: a page you open in your browser that shows every map from above, with walls, water, doors,
NPCs, warps, monster spawns and triggers, and how the maps connect.

It only reads the server's own files, and writes the page to Tools/MapViewer/out. Run it again after changing maps,
NPCs, warps or spawns, then refresh the page.

    python Tools/MapViewer/build_map_viewer.py
"""

import json
import re
import shutil
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
CONFIG = REPO / "Data" / "Configuration"
OUT = Path(__file__).resolve().parent / "out"
PAGE = Path(__file__).resolve().parent / "page"

# a tile is a wall when either foreground's flags have all of these bits, as in Chaos/Models/Map/Tile.cs
WALL_FLAGS = 15


def load_json(path: Path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def read_ids(name: str) -> set[int]:
    """Reads a list of tile ids from CHAOS_CONSTANTS.cs, so the viewer always matches the server"""
    source = (REPO / "Chaos" / "Definitions" / "CHAOS_CONSTANTS.cs").read_text(encoding="utf-8")
    match = re.search(name + r"\s*=\s*new ushort\[\]\s*\{(.*?)\}", source, re.S)

    if not match:
        sys.exit(f"Couldn't find {name} in CHAOS_CONSTANTS.cs")

    body = re.sub(r"//.*", "", match.group(1))
    return {int(n) for n in re.findall(r"\d+", body)}


def parse_point(text: str):
    match = re.match(r"^\s*\(?\s*(\d+)\s*,\s*(\d+)\s*\)?\s*$", text)
    return (int(match.group(1)), int(match.group(2))) if match else None


def parse_destination(text: str):
    """'milethTavern:(13, 4)' -> ('milethTavern', 13, 4)"""
    match = re.match(r"^\s*(\w+)\s*:\s*\(\s*(\d+)\s*,\s*(\d+)\s*\)\s*$", text)
    return (match.group(1), int(match.group(2)), int(match.group(3))) if match else None


def templates(folder: str) -> dict[str, dict]:
    result = {}

    for path in (CONFIG / "Templates" / folder).rglob("*.json"):
        try:
            data = load_json(path)
        except ValueError:
            continue

        if isinstance(data, dict) and "templateKey" in data:
            result[data["templateKey"]] = data

    return result


def tile_grid(template_key: str, width: int, height: int, sotp: bytes, water: set[int], doors: set[int]):
    """One character per tile: # wall, ~ water, D door, . floor, ' ' nothing. Mirrors how the server reads lod files"""
    path = CONFIG / "MapData" / f"lod{template_key}.map"

    if not path.exists():
        return None

    data = path.read_bytes()
    rows = []
    index = 0

    def is_wall(foreground: int) -> bool:
        return 0 < foreground <= len(sotp) and (sotp[foreground - 1] & WALL_FLAGS) == WALL_FLAGS

    for _ in range(height):
        row = []

        for _ in range(width):
            if index + 6 > len(data):
                row.append(" ")
                continue

            background = data[index] | (data[index + 1] << 8)
            left = data[index + 2] | (data[index + 3] << 8)
            right = data[index + 4] | (data[index + 5] << 8)
            index += 6

            if left in doors:
                row.append("D")
            elif is_wall(left) or is_wall(right):
                row.append("#")
            elif (background - 1) in water:
                row.append("~")
            elif background == 0:
                row.append(" ")
            else:
                row.append(".")

        rows.append("".join(row))

    return rows


def main():
    sotp = (REPO / "Chaos" / "Resources" / "sotp.dat").read_bytes()
    water = read_ids("WATER_TILE_IDS")
    doors = read_ids("DOOR_TILE_IDS")
    merchants = templates("Merchants")
    monsters = templates("Monsters")

    # start the map data afresh, but keep out/art: MapRenderer's game pictures take minutes to make
    if (OUT / "maps").exists():
        shutil.rmtree(OUT / "maps")

    (OUT / "maps").mkdir(parents=True)

    index = []
    problems = []

    for instance_path in sorted((CONFIG / "MapInstances").glob("*/*/instance.json")):
        folder = instance_path.parent
        instance = load_json(instance_path)
        map_id = instance["instanceId"]
        template_key = str(instance["templateKey"])
        map_template_path = CONFIG / "Templates" / "Maps" / f"{template_key}.json"

        if not map_template_path.exists():
            problems.append(f"{map_id}: no map template {template_key}")
            continue

        map_template = load_json(map_template_path)
        width, height = map_template["width"], map_template["height"]
        grid = tile_grid(template_key, width, height, sotp, water, doors)

        if grid is None:
            problems.append(f"{map_id}: no lod{template_key}.map")
            continue

        def read_list(name: str):
            path = folder / name
            return load_json(path) if path.exists() else []

        npcs = []

        for merchant in read_list("merchants.json"):
            point = parse_point(merchant.get("spawnPoint", ""))
            key = merchant.get("merchantTemplateKey", "")

            if point:
                npcs.append({
                    "x": point[0],
                    "y": point[1],
                    "key": key,
                    "name": merchants.get(key, {}).get("name", key),
                    "direction": merchant.get("direction", ""),
                })

        spawns = []

        for spawn in read_list("monsters.json"):
            area = spawn.get("spawnArea") or {}
            key = spawn.get("monsterTemplateKey", "")
            template = monsters.get(key, {})
            spawns.append({
                "x": area.get("Left", 0),
                "y": area.get("Top", 0),
                "w": area.get("Width", width),
                "h": area.get("Height", height),
                "key": key,
                "name": template.get("name", key),
                "level": template.get("statSheet", {}).get("level", template.get("level")),
                "max": spawn.get("maxAmount"),
            })

        warps = []
        triggers = []

        for reactor in read_list("reactors.json"):
            point = parse_point(reactor.get("source", ""))

            if not point:
                continue

            destination = None

            for vars in (reactor.get("scriptVars") or {}).values():
                if isinstance(vars, dict) and isinstance(vars.get("destination"), str):
                    destination = parse_destination(vars["destination"])

            scripts = reactor.get("scriptKeys", [])

            if destination:
                warps.append({"x": point[0], "y": point[1], "to": destination[0], "tx": destination[1], "ty": destination[2]})
            else:
                triggers.append({"x": point[0], "y": point[1], "scripts": scripts})

        data = {
            "id": map_id,
            "name": instance.get("name", map_id),
            "area": folder.parent.name,
            "templateKey": template_key,
            "width": width,
            "height": height,
            "grid": grid,
            "npcs": npcs,
            "spawns": spawns,
            "warps": warps,
            "triggers": triggers,
        }

        # a script per map, so the page works when opened straight from disk and only loads the maps you look at
        (OUT / "maps" / f"{map_id}.js").write_text(
            "MapViewer.loaded(" + json.dumps(data, separators=(",", ":")) + ");\n", encoding="utf-8")

        index.append({
            "id": map_id,
            "name": data["name"],
            "area": data["area"],
            "templateKey": template_key,
            "width": width,
            "height": height,
            "npcs": len(npcs),
            "spawns": len(spawns),
            "warps": sorted({w["to"] for w in warps}),
            "worldMap": any("showWorldMap" in t["scripts"] for t in triggers),
        })

    world_nodes = []

    for path in sorted((CONFIG / "WorldMapsNodes").glob("*.json")):
        node = load_json(path)
        destination = parse_destination(node.get("destination", ""))

        if destination:
            world_nodes.append({"key": node.get("nodeKey"), "text": node.get("text"), "to": destination[0],
                                "tx": destination[1], "ty": destination[2]})

    (OUT / "index.js").write_text(
        "MapViewer.index(" + json.dumps({"maps": index, "worldNodes": world_nodes}, separators=(",", ":")) + ");\n",
        encoding="utf-8")

    for file in PAGE.iterdir():
        shutil.copy(file, OUT / file.name)

    print(f"Built {len(index)} maps into {OUT / 'index.html'}")

    for problem in problems:
        print("Skipped", problem)


if __name__ == "__main__":
    main()
