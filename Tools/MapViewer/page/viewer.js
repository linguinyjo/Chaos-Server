// Map viewer: draws the server's maps from above. The data comes from index.js and maps/<id>.js,
// which build_map_viewer.py writes from the server's own files.

const MapViewer = (() => {
    const TILE_COLORS = { ".": "#d9d2c3", "#": "#4b4641", "~": "#6aa6d1", "D": "#b5763a" };
    const EMPTY_COLOR = "#101215";
    const BASE = 8; // pixels per tile in the pre-drawn map, before zooming

    const canvas = document.getElementById("canvas");
    const ctx = canvas.getContext("2d");
    const tooltip = document.getElementById("tooltip");
    const coords = document.getElementById("coords");

    let index = { maps: [], worldNodes: [] };
    const byId = new Map();
    const cache = new Map();
    const waiting = new Map();

    let current = null; // the map being shown
    let view = "grid"; // grid, iso or links
    let tiles = null; // the map's tiles drawn once, then scaled when panning and zooming
    let zoom = 1;
    let panX = 0;
    let panY = 0;
    let highlight = null; // a tile to point out, such as where a warp lands
    let hover = null;
    const layers = { art: true, npcs: true, warps: true, spawns: true, triggers: true, lines: false };

    // the game's own pictures of each map, made by MapRenderer into out/art. Tiles there are 56 × 27 with steps of
    // 28 across and 14 down, and the picture has 512 pixels of headroom above the top tile for tall walls and trees
    const ART_STEP = 28;
    const ART_HEADROOM = 512;
    const art = new Map(); // templateKey -> Image, or null when there's no picture
    const notice = document.getElementById("notice");

    function artFor(map) {
        if (art.has(map.templateKey)) return art.get(map.templateKey);

        const image = new Image();
        art.set(map.templateKey, image);
        image.onload = () => draw();
        image.onerror = () => {
            art.set(map.templateKey, null);
            draw();
        };
        image.src = `art/${encodeURIComponent(map.templateKey)}.webp`;
        return image;
    }

    // ---------- loading ----------

    function loadIndex(data) {
        index = data;

        for (const map of data.maps) byId.set(map.id, map);

        for (const map of data.maps) map.from = [];

        for (const map of data.maps)
            for (const to of map.warps)
                if (byId.has(to) && to !== map.id) byId.get(to).from.push(map.id);

        renderList("");

        //links like index.html#milethVillage@50,60 open that map at that tile, and ?view=iso or ?view=links pick the view
        const [start, at] = decodeURIComponent(location.hash.slice(1)).split("@");
        const match = /^(\d+),(\d+)$/.exec(at ?? "");
        const point = match ? { x: +match[1], y: +match[2] } : null;
        const startView = new URLSearchParams(location.search).get("view");

        if (startView === "iso") view = "iso";

        openMap(byId.has(start) ? start : (byId.has("milethVillage") ? "milethVillage" : data.maps[0]?.id), point)
            .then(() => {
                if (startView) setView(startView);
            });
    }

    function loaded(map) {
        cache.set(map.id, map);
        const resolve = waiting.get(map.id);
        waiting.delete(map.id);
        resolve?.(map);
    }

    function fetchMap(id) {
        if (cache.has(id)) return Promise.resolve(cache.get(id));

        // a script tag rather than fetch, so the page also works when opened straight from disk
        return new Promise((resolve, reject) => {
            waiting.set(id, resolve);
            const script = document.createElement("script");
            script.src = `maps/${encodeURIComponent(id)}.js`;
            script.onerror = () => reject(new Error(`No data for ${id}`));
            document.head.appendChild(script);
        });
    }

    // ---------- sidebar ----------

    function renderList(query) {
        const list = document.getElementById("map-list");
        const q = query.trim().toLowerCase();
        list.innerHTML = "";
        let lastArea = null;

        for (const map of index.maps) {
            let match = "";

            if (q) {
                if (map.name.toLowerCase().includes(q) || map.id.toLowerCase().includes(q) || map.templateKey === q) match = "";
                else if (cache.has(map.id)) {
                    const data = cache.get(map.id);
                    const npc = data.npcs.find(n => n.name.toLowerCase().includes(q));
                    const mob = data.spawns.find(s => s.name.toLowerCase().includes(q));
                    if (npc) match = npc.name;
                    else if (mob) match = mob.name;
                    else continue;
                } else continue;
            }

            if (map.area !== lastArea) {
                const header = document.createElement("div");
                header.className = "area";
                header.textContent = map.area;
                list.appendChild(header);
                lastArea = map.area;
            }

            const item = document.createElement("button");
            item.className = "map-item" + (current?.id === map.id ? " active" : "");
            item.dataset.id = map.id;
            item.innerHTML = `<span></span><small></small>`;
            item.firstChild.textContent = map.name;
            item.lastChild.textContent = match ? match : `${map.width}×${map.height}`;
            if (match) item.lastChild.className = "hit";
            item.onclick = () => openMap(map.id);
            list.appendChild(item);
        }
    }

    // searching NPC and monster names needs every map's data, so load it all the first time someone searches
    let everythingLoaded = false;

    async function loadEverything() {
        if (everythingLoaded) return;
        everythingLoaded = true;
        await Promise.allSettled(index.maps.map(m => fetchMap(m.id)));
    }

    document.getElementById("search").addEventListener("input", async e => {
        renderList(e.target.value);

        if (e.target.value.trim() && !everythingLoaded) {
            await loadEverything();
            renderList(e.target.value);
        }
    });

    // ---------- opening a map ----------

    async function openMap(id, point = null) {
        if (!id) return;

        let map;

        try {
            map = await fetchMap(id);
        } catch (error) {
            alert(error.message);
            return;
        }

        current = map;
        highlight = point;
        tiles = null;
        if (view === "links") setView("grid", false);
        history.replaceState(null, "", "#" + encodeURIComponent(id) + (point ? `@${point.x},${point.y}` : ""));

        document.getElementById("map-name").textContent = map.name;
        document.getElementById("map-meta").textContent =
            `${map.id} · map ${map.templateKey} · ${map.width} × ${map.height}`;

        for (const item of document.querySelectorAll(".map-item"))
            item.classList.toggle("active", item.dataset.id === id);

        document.querySelector(`.map-item[data-id="${CSS.escape(id)}"]`)?.scrollIntoView({ block: "nearest" });

        renderDetails();
        fit(point);
        draw();
    }

    // ---------- details panel ----------

    function renderDetails() {
        const panel = document.getElementById("details");
        const map = current;
        panel.innerHTML = "";

        const section = (title, rows, empty) => {
            const h = document.createElement("h2");
            h.textContent = title;
            panel.appendChild(h);

            if (!rows.length) {
                const div = document.createElement("div");
                div.className = "empty";
                div.textContent = empty;
                panel.appendChild(div);
            }

            for (const row of rows) panel.appendChild(row);
        };

        const row = (label, right, onclick) => {
            const div = document.createElement("div");
            div.className = "row";
            const span = document.createElement("span");
            span.textContent = label;
            const small = document.createElement("small");
            small.textContent = right;
            div.append(span, small);
            div.onclick = onclick;
            return div;
        };

        const goTo = (x, y) => () => { highlight = { x, y }; fit(highlight); draw(); };

        section("NPCs", map.npcs.map(n => row(n.name, `(${n.x}, ${n.y})`, goTo(n.x, n.y))), "None");

        //warps side by side to the same place, such as a whole map edge, are one crossing
        const crossings = [];

        for (const w of map.warps) {
            const last = crossings.find(c => c.to === w.to && c.tiles.some(t => Math.abs(t.x - w.x) + Math.abs(t.y - w.y) === 1));
            if (last) last.tiles.push(w);
            else crossings.push({ to: w.to, tiles: [w] });
        }

        section("Warps out", crossings.map(c => {
            const name = byId.get(c.to)?.name ?? `${c.to} (missing)`;
            const first = c.tiles[0], end = c.tiles[c.tiles.length - 1];
            const where = c.tiles.length === 1 ? `(${first.x}, ${first.y})` : `(${first.x}, ${first.y}) to (${end.x}, ${end.y})`;
            const middle = c.tiles[Math.floor(c.tiles.length / 2)];
            return row(`→ ${name}${c.tiles.length > 1 ? ` (${c.tiles.length} tiles)` : ""}`, where,
                () => openMap(c.to, { x: middle.tx, y: middle.ty }));
        }), "None");

        const into = (byId.get(map.id)?.from ?? []).map(fromId => {
            const from = byId.get(fromId);
            return row(`← ${from.name}`, "", async () => {
                const data = await fetchMap(fromId);
                const warp = data.warps.find(w => w.to === map.id);
                openMap(fromId, warp ? { x: warp.x, y: warp.y } : null);
            });
        });

        const nodes = index.worldNodes.filter(n => n.to === map.id)
            .map(n => row(`World map: ${n.text}`, `(${n.tx}, ${n.ty})`, goTo(n.tx, n.ty)));

        section("Ways in", [...into, ...nodes], "None found");

        section("Monster spawns", map.spawns.map(s =>
            row(`${s.name}${s.level != null ? ` (level ${s.level})` : ""}${s.max ? ` ×${s.max}` : ""}`,
                `(${s.x}, ${s.y}) ${s.w}×${s.h}`, goTo(s.x + Math.floor(s.w / 2), s.y + Math.floor(s.h / 2)))), "None");

        section("Triggers", map.triggers.map(t =>
            row(t.scripts.join(", ") || "trigger", `(${t.x}, ${t.y})`, goTo(t.x, t.y))), "None");
    }

    // ---------- geometry ----------

    // grid: x right, y down. iso: like the game, x runs down-right and y runs down-left
    function toScreen(x, y) {
        if (view === "iso") return [(x - y) * BASE * zoom + panX, (x + y) * BASE / 2 * zoom + panY];
        return [x * BASE * zoom + panX, y * BASE * zoom + panY];
    }

    function toTile(sx, sy) {
        const px = (sx - panX) / zoom / BASE;
        const py = (sy - panY) / zoom / BASE;

        if (view === "iso") return { x: Math.floor(px / 2 + py), y: Math.floor(py - px / 2) };
        return { x: Math.floor(px), y: Math.floor(py) };
    }

    function mapSize() {
        const { width: w, height: h } = current;
        return view === "iso" ? [(w + h) * BASE, (w + h) * BASE / 2] : [w * BASE, h * BASE];
    }

    function fit(point) {
        const rect = canvas.getBoundingClientRect();
        const [w, h] = mapSize();
        zoom = Math.max(0.25, Math.min(rect.width / w, rect.height / h) * 0.95);

        if (point && zoom * BASE < 14) zoom = 14 / BASE;

        if (point) {
            panX = 0;
            panY = 0;
            const [sx, sy] = toScreen(point.x + 0.5, point.y + 0.5);
            panX = rect.width / 2 - sx;
            panY = rect.height / 2 - sy;
        } else {
            const offset = view === "iso" ? current.height * BASE * zoom : 0;
            panX = (rect.width - w * zoom) / 2 + offset;
            panY = (rect.height - h * zoom) / 2;
        }
    }

    // ---------- drawing ----------

    function buildTiles() {
        const [w, h] = mapSize();
        const off = document.createElement("canvas");
        off.width = w;
        off.height = h;
        const c = off.getContext("2d");
        const ox = view === "iso" ? current.height * BASE : 0;

        for (let y = 0; y < current.height; y++) {
            const line = current.grid[y];

            for (let x = 0; x < current.width; x++) {
                c.fillStyle = TILE_COLORS[line[x]] ?? EMPTY_COLOR;

                if (view === "iso") {
                    const sx = (x - y) * BASE + ox;
                    const sy = (x + y) * BASE / 2;
                    c.beginPath();
                    c.moveTo(sx, sy);
                    c.lineTo(sx + BASE, sy + BASE / 2);
                    c.lineTo(sx, sy + BASE);
                    c.lineTo(sx - BASE, sy + BASE / 2);
                    c.closePath();
                    c.fill();
                } else {
                    c.fillRect(x * BASE, y * BASE, BASE, BASE);
                }
            }
        }

        return off;
    }

    // the outline of a rectangle of tiles, as screen points
    function tilePolygon(x, y, w = 1, h = 1) {
        return [toScreen(x, y), toScreen(x + w, y), toScreen(x + w, y + h), toScreen(x, y + h)];
    }

    function fillPolygon(points, fill, stroke) {
        ctx.beginPath();
        ctx.moveTo(...points[0]);
        for (const p of points.slice(1)) ctx.lineTo(...p);
        ctx.closePath();

        if (fill) {
            ctx.fillStyle = fill;
            ctx.fill();
        }

        if (stroke) {
            ctx.strokeStyle = stroke;
            ctx.stroke();
        }
    }

    function center(x, y) {
        return toScreen(x + 0.5, y + 0.5);
    }

    function marker(x, y, color, shape) {
        const [cx, cy] = center(x, y);
        const r = Math.max(3, Math.min(9, BASE * zoom * 0.38));
        ctx.fillStyle = color;
        ctx.strokeStyle = "#000";
        ctx.lineWidth = 1;
        ctx.beginPath();

        if (shape === "square") ctx.rect(cx - r, cy - r, r * 2, r * 2);
        else if (shape === "diamond") {
            ctx.moveTo(cx, cy - r);
            ctx.lineTo(cx + r, cy);
            ctx.lineTo(cx, cy + r);
            ctx.lineTo(cx - r, cy);
            ctx.closePath();
        } else ctx.arc(cx, cy, r, 0, Math.PI * 2);

        ctx.fill();
        ctx.stroke();
    }

    function label(x, y, text, color) {
        if (BASE * zoom < 10) return;
        const [cx, cy] = center(x, y);
        ctx.font = "600 12px Segoe UI, sans-serif";
        ctx.textAlign = "center";
        ctx.lineWidth = 3;
        ctx.strokeStyle = "rgba(0,0,0,.85)";
        ctx.strokeText(text, cx, cy - BASE * zoom * 0.55 - 2);
        ctx.fillStyle = color;
        ctx.fillText(text, cx, cy - BASE * zoom * 0.55 - 2);
    }

    function draw() {
        const rect = canvas.getBoundingClientRect();
        const ratio = window.devicePixelRatio || 1;

        if (canvas.width !== Math.round(rect.width * ratio) || canvas.height !== Math.round(rect.height * ratio)) {
            canvas.width = Math.round(rect.width * ratio);
            canvas.height = Math.round(rect.height * ratio);
        }

        ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
        ctx.fillStyle = "#16181c";
        ctx.fillRect(0, 0, rect.width, rect.height);

        if (view === "links") {
            notice.hidden = true;
            drawLinks(rect);
            return;
        }

        if (!current) return;

        const picture = view === "iso" && layers.art ? artFor(current) : null;
        const pictureReady = picture?.complete && picture.naturalWidth > 0;

        if (pictureReady) {
            const scale = BASE * zoom / ART_STEP;
            ctx.imageSmoothingEnabled = scale < 1;
            ctx.imageSmoothingQuality = "high";
            ctx.drawImage(picture, panX - current.height * ART_STEP * scale, panY - ART_HEADROOM * scale,
                picture.naturalWidth * scale, picture.naturalHeight * scale);
        } else {
            tiles ??= buildTiles();
            ctx.imageSmoothingEnabled = false;
            const ox = view === "iso" ? current.height * BASE * zoom : 0;
            ctx.drawImage(tiles, panX - ox, panY, tiles.width * zoom, tiles.height * zoom);
        }

        if (layers.art && view === "iso" && art.get(current.templateKey) === null) {
            notice.hidden = false;
            notice.textContent = "No game picture for this map yet. Run MapRenderer to draw them (see README).";
        } else if (layers.art && view === "grid") {
            notice.hidden = false;
            notice.textContent = "Game graphics show in the Game angle view.";
        } else notice.hidden = true;

        if (layers.lines && BASE * zoom >= 6) {
            ctx.lineWidth = 1;
            ctx.strokeStyle = "rgba(0,0,0,.18)";
            ctx.beginPath();

            for (let x = 0; x <= current.width; x++) {
                ctx.moveTo(...toScreen(x, 0));
                ctx.lineTo(...toScreen(x, current.height));
            }

            for (let y = 0; y <= current.height; y++) {
                ctx.moveTo(...toScreen(0, y));
                ctx.lineTo(...toScreen(current.width, y));
            }

            ctx.stroke();
        }

        ctx.lineWidth = 1.5;

        if (layers.spawns)
            for (const s of current.spawns) {
                //spawns over the whole map only get an outline, so the walls stay readable
                const whole = s.w * s.h >= current.width * current.height * 0.8;
                fillPolygon(tilePolygon(s.x, s.y, s.w, s.h), whole ? null : "rgba(255,90,90,.16)", "rgba(255,90,90,.9)");
            }

        if (layers.triggers)
            for (const t of current.triggers)
                marker(t.x, t.y, t.scripts.includes("showWorldMap") ? "#c77dff" : "#f0a03c", "diamond");

        if (layers.warps)
            for (const w of current.warps) marker(w.x, w.y, "#3fcf7a", "square");

        if (layers.npcs)
            for (const n of current.npcs) {
                marker(n.x, n.y, "#4ea1ff", "circle");
                label(n.x, n.y, n.name, "#cfe5ff");
            }

        if (hover && inside(hover)) {
            ctx.lineWidth = 2;
            fillPolygon(tilePolygon(hover.x, hover.y), null, "#ffffff");
        }

        if (highlight) {
            ctx.lineWidth = 3;
            fillPolygon(tilePolygon(highlight.x, highlight.y), "rgba(255,230,0,.35)", "#ffe600");
        }
    }

    function inside(p) {
        return current && p.x >= 0 && p.y >= 0 && p.x < current.width && p.y < current.height;
    }

    // ---------- connections view ----------

    let graph = null;

    function buildGraph() {
        const nodes = index.maps.map((m, i) => ({
            id: m.id, map: m, x: Math.cos(i) * 300 + Math.random() * 50, y: Math.sin(i) * 300 + Math.random() * 50, vx: 0, vy: 0
        }));
        // the world map is a node of its own, joined to every map with a world map exit and every map it leads to
        const world = { id: "__worldMap", map: { id: "__worldMap", name: "World map", area: "world map", width: 60, height: 60 },
            x: 0, y: 0, vx: 0, vy: 0, world: true };
        nodes.push(world);

        const byNode = new Map(nodes.map(n => [n.id, n]));
        const edges = [];
        const seen = new Set();

        for (const m of index.maps)
            if (m.worldMap) edges.push([byNode.get(m.id), world]);

        for (const to of new Set(index.worldNodes.map(n => n.to)))
            if (byNode.has(to) && !index.maps.find(m => m.id === to)?.worldMap) edges.push([world, byNode.get(to)]);

        for (const m of index.maps)
            for (const to of m.warps) {
                const key = [m.id, to].sort().join("|");
                if (!byNode.has(to) || to === m.id || seen.has(key)) continue;
                seen.add(key);
                edges.push([byNode.get(m.id), byNode.get(to)]);
            }

        // simple force layout: linked maps pull together, everything pushes apart
        for (let step = 0; step < 400; step++) {
            const heat = 1 - step / 400;

            for (const a of nodes)
                for (const b of nodes) {
                    if (a === b) continue;
                    const dx = a.x - b.x, dy = a.y - b.y;
                    const d2 = dx * dx + dy * dy + 0.01;
                    if (d2 > 250000) continue;
                    const f = 250 / d2;
                    a.vx += dx * f;
                    a.vy += dy * f;
                }

            for (const [a, b] of edges) {
                const dx = b.x - a.x, dy = b.y - a.y;
                const d = Math.sqrt(dx * dx + dy * dy) + 0.01;
                const f = (d - 40) * 0.03;
                a.vx += dx / d * f;
                a.vy += dy / d * f;
                b.vx -= dx / d * f;
                b.vy -= dy / d * f;
            }

            for (const n of nodes) {
                n.vx -= n.x * 0.002;
                n.vy -= n.y * 0.002;
                n.x += Math.max(-20, Math.min(20, n.vx)) * heat;
                n.y += Math.max(-20, Math.min(20, n.vy)) * heat;
                n.vx *= 0.5;
                n.vy *= 0.5;
            }
        }

        return { nodes, edges };
    }

    const AREA_COLORS = new Map();

    function areaColor(area) {
        if (!AREA_COLORS.has(area)) AREA_COLORS.set(area, `hsl(${(AREA_COLORS.size * 47) % 360} 65% 62%)`);
        return AREA_COLORS.get(area);
    }

    function drawLinks(rect) {
        graph ??= buildGraph();
        ctx.save();
        ctx.translate(panX, panY);
        ctx.scale(zoom, zoom);

        ctx.strokeStyle = "rgba(160,170,185,.35)";
        ctx.lineWidth = 1 / zoom;
        ctx.beginPath();

        for (const [a, b] of graph.edges) {
            ctx.moveTo(a.x, a.y);
            ctx.lineTo(b.x, b.y);
        }

        ctx.stroke();

        for (const n of graph.nodes) {
            const r = 4 + Math.sqrt(n.map.width * n.map.height) / 25;
            n.r = r;
            ctx.beginPath();
            ctx.arc(n.x, n.y, r, 0, Math.PI * 2);
            ctx.fillStyle = n.world ? "#c77dff" : areaColor(n.map.area);
            ctx.fill();

            if (current?.id === n.id || hover?.node === n) {
                ctx.lineWidth = 2 / zoom;
                ctx.strokeStyle = "#fff";
                ctx.stroke();
            }
        }

        if (zoom > 0.45) {
            ctx.font = `${11 / zoom}px Segoe UI, sans-serif`;
            ctx.textAlign = "center";
            ctx.fillStyle = "#d0d4da";
            for (const n of graph.nodes) ctx.fillText(n.map.name, n.x, n.y - n.r - 3 / zoom);
        }

        ctx.restore();
    }

    function nodeAt(sx, sy) {
        if (!graph) return null;
        const x = (sx - panX) / zoom, y = (sy - panY) / zoom;
        return graph.nodes.find(n => (n.x - x) ** 2 + (n.y - y) ** 2 <= (n.r + 3) ** 2) ?? null;
    }

    // ---------- views ----------

    function setView(next, redraw = true) {
        const keep = view !== "links" && next !== "links" && current ? centerTile() : null;
        view = next;
        tiles = null;

        for (const [id, v] of [["view-grid", "grid"], ["view-iso", "iso"], ["view-links", "links"]])
            document.getElementById(id).classList.toggle("active", v === next);

        if (next === "links") {
            graph ??= buildGraph();
            const rect = canvas.getBoundingClientRect();
            zoom = 1.2;
            panX = rect.width / 2;
            panY = rect.height / 2;
            const node = graph.nodes.find(n => n.id === current?.id);

            if (node) {
                panX -= node.x * zoom;
                panY -= node.y * zoom;
            }
        } else if (current) {
            const oldZoom = zoom;
            fit(keep);
            if (keep) zoom = oldZoom, recenter(keep);
        }

        if (redraw) draw();
    }

    function centerTile() {
        const rect = canvas.getBoundingClientRect();
        return toTile(rect.width / 2, rect.height / 2);
    }

    function recenter(point) {
        const rect = canvas.getBoundingClientRect();
        panX = 0;
        panY = 0;
        const [sx, sy] = toScreen(point.x + 0.5, point.y + 0.5);
        panX = rect.width / 2 - sx;
        panY = rect.height / 2 - sy;
    }

    document.getElementById("view-grid").onclick = () => setView("grid");
    document.getElementById("view-iso").onclick = () => setView("iso");
    document.getElementById("view-links").onclick = () => setView("links");

    for (const box of document.querySelectorAll("[data-layer]"))
        box.addEventListener("change", () => {
            layers[box.dataset.layer] = box.checked;
            draw();
        });

    // ---------- mouse ----------

    let drag = null;

    canvas.addEventListener("mousedown", e => {
        drag = { x: e.clientX, y: e.clientY, panX, panY, moved: false };
        canvas.classList.add("dragging");
    });

    window.addEventListener("mouseup", e => {
        canvas.classList.remove("dragging");
        const wasClick = drag && !drag.moved;
        drag = null;
        if (wasClick && e.target === canvas) click(e);
    });

    canvas.addEventListener("mousemove", e => {
        const rect = canvas.getBoundingClientRect();
        const sx = e.clientX - rect.left, sy = e.clientY - rect.top;

        if (drag) {
            if (Math.abs(e.clientX - drag.x) + Math.abs(e.clientY - drag.y) > 3) drag.moved = true;
            panX = drag.panX + e.clientX - drag.x;
            panY = drag.panY + e.clientY - drag.y;
        }

        if (view === "links") {
            const node = nodeAt(sx, sy);
            hover = node ? { node } : null;
            showTooltip(!node ? null : node.world ? "World map" : `${node.map.name}\n${node.map.id} · ${node.map.area}\nClick to open`, sx, sy);
            coords.textContent = "";
        } else {
            hover = toTile(sx, sy);
            const ok = inside(hover);
            coords.textContent = ok ? `(${hover.x}, ${hover.y})` : "";
            showTooltip(ok ? describe(hover) : null, sx, sy);
        }

        draw();
    });

    canvas.addEventListener("mouseleave", () => {
        hover = null;
        tooltip.hidden = true;
        coords.textContent = "";
        draw();
    });

    canvas.addEventListener("wheel", e => {
        e.preventDefault();
        const rect = canvas.getBoundingClientRect();
        const sx = e.clientX - rect.left, sy = e.clientY - rect.top;
        const factor = Math.exp(-e.deltaY * 0.0015);
        const next = Math.max(0.1, Math.min(12, zoom * factor));
        panX = sx - (sx - panX) * next / zoom;
        panY = sy - (sy - panY) * next / zoom;
        zoom = next;
        draw();
    }, { passive: false });

    window.addEventListener("resize", draw);

    function thingsAt(p) {
        const at = (list) => list.filter(o => o.x === p.x && o.y === p.y);
        return {
            npcs: layers.npcs ? at(current.npcs) : [],
            warps: layers.warps ? at(current.warps) : [],
            triggers: layers.triggers ? at(current.triggers) : [],
            spawns: layers.spawns ? current.spawns.filter(s =>
                p.x >= s.x && p.y >= s.y && p.x < s.x + s.w && p.y < s.y + s.h) : [],
        };
    }

    function describe(p) {
        const tile = { ".": "Floor", "#": "Wall", "~": "Water", "D": "Door", " ": "Nothing" }[current.grid[p.y][p.x]] ?? "";
        const lines = [`(${p.x}, ${p.y}) ${tile}`];
        const t = thingsAt(p);

        for (const n of t.npcs) lines.push(`NPC: ${n.name}${n.direction ? `, facing ${n.direction.toLowerCase()}` : ""}`);
        for (const w of t.warps) lines.push(`Warp to ${byId.get(w.to)?.name ?? w.to} (${w.tx}, ${w.ty}), click to follow`);
        for (const r of t.triggers) lines.push(`Trigger: ${r.scripts.join(", ")}`);
        for (const s of t.spawns) lines.push(`Spawns ${s.name}${s.level != null ? ` (level ${s.level})` : ""}`);

        return lines.join("\n");
    }

    function showTooltip(text, sx, sy) {
        if (!text) {
            tooltip.hidden = true;
            return;
        }

        tooltip.hidden = false;
        tooltip.textContent = text;
        const stage = canvas.getBoundingClientRect();
        const left = Math.min(sx + 16, stage.width - tooltip.offsetWidth - 6);
        const top = Math.min(sy + 16, stage.height - tooltip.offsetHeight - 6);
        tooltip.style.left = `${left}px`;
        tooltip.style.top = `${top}px`;
    }

    function click(e) {
        const rect = canvas.getBoundingClientRect();
        const sx = e.clientX - rect.left, sy = e.clientY - rect.top;

        if (view === "links") {
            const node = nodeAt(sx, sy);
            if (node && !node.world) openMap(node.id);
            return;
        }

        const p = toTile(sx, sy);
        if (!inside(p)) return;
        const warp = thingsAt(p).warps[0];

        if (warp) openMap(warp.to, { x: warp.tx, y: warp.ty });
        else {
            highlight = p;
            history.replaceState(null, "", `#${encodeURIComponent(current.id)}@${p.x},${p.y}`);
            draw();
        }
    }

    return { index: loadIndex, loaded };
})();
