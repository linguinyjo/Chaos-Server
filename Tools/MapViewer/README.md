# Map viewer

A page that shows every map from above, with its coordinates, so you can plan NPC spots, warps and spawns without walking around in game.

To build it, run this from the repository folder:

    python Tools/MapViewer/build_map_viewer.py

For the **Game graphics** option, also draw the maps with the game's own pictures. This needs the Dark Ages client installed, and takes about two minutes the first time. After that it only redraws maps that changed:

    dotnet run --project Tools/MapViewer/MapRenderer -c Release -- "C:\KRU\Dark Ages"

Then open `Tools/MapViewer/out/index.html` in your browser. Run the script again after changing maps, NPCs, warps or spawns, then refresh the page.

- **Plan** shows the map straight from above, and **Game angle** turns it the way the game draws it. With **Game graphics** ticked, the game angle shows the real map pictures under the coordinates and markers.
- **Connections** shows how all the maps link up through warps and the world map. Click a map to open it.
- Hover a tile to see its coordinates and what's on it. Scroll to zoom, and drag to move around.
- Click a warp to follow it to where it lands.
- The search box finds maps, NPCs and monsters.
- A link such as `index.html#milethVillage@50,60` opens that map at that tile.

The viewer only reads the server's files, in `Data/Configuration`, and never changes them. The `out` folder isn't committed, because the scripts make it. The map pictures in particular must stay out of the repository: the art belongs to the game, and the repository is public.

## Game data

`data.html` lists classes, skills, spells, items, monsters and NPCs, and links them up: who sells or buys an item,
which monsters drop it, where a monster spawns, who teaches a skill or spell. Maps open in the map viewer.

    python Tools/MapViewer/build_game_data.py

Run it again after changing any data, then refresh the page.
