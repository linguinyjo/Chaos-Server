"use strict";

//The game data browser: lists and detail pages for classes, skills, spells, items, monsters and NPCs, built from
//window.GAME (written by build_game_data.py). Links look like #item/stilla, #monster/common_rat or #class/warrior.

const G = window.GAME;
const main = document.getElementById("main");
const search = document.getElementById("search");

const STAT_NAMES = {
    str: "Str", int: "Int", wis: "Wis", con: "Con", dex: "Dex", ac: "AC", hit: "Hit", dmg: "Dmg",
    maximumHp: "HP", maximumMp: "MP", physicalAttack: "P.Atk", magicAttack: "M.Atk", physicalDefense: "P.Def",
    magicDefense: "M.Def", magicResistance: "MR", flatSkillDamage: "Skill dmg", flatSpellDamage: "Spell dmg",
    skillDamagePct: "Skill dmg %", spellDamagePct: "Spell dmg %", cooldownReductionPct: "Cooldown %",
    cooldownReductionMs: "Cooldown ms", atkSpeedPct: "Attack speed %", level: "Level"
};

const statName = k => STAT_NAMES[k] ?? k.replace(/([A-Z])/g, " $1").replace(/^./, c => c.toUpperCase());
const esc = s => String(s ?? "").replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c]);
const num = n => n == null || n === "" ? "" : Number(n).toLocaleString("en-GB");
const title = s => s ? s.charAt(0).toUpperCase() + s.slice(1) : "";
const pct = c => c == null ? "" : `${+(c * 100).toFixed(3)}%`;

//links to other pages
const link = (kind, key, text) => {
    const thing = { item: G.items, monster: G.monsters, skill: G.skills, spell: G.spells, npc: G.npcs }[kind]?.[key];
    return thing ? `<a href="#${kind}/${encodeURIComponent(key)}">${esc(text ?? thing.name)}</a>`
        : `<span class="missing" title="No ${kind} with this key">${esc(text ?? key)}</span>`;
};
const mapLink = (id, at) => {
    const map = G.maps[id];
    const point = at ? at.match(/(\d+)\s*,\s*(\d+)/) : null;
    const href = `index.html#${encodeURIComponent(id)}${point ? `@${point[1]},${point[2]}` : ""}`;
    return `<a href="${href}">${esc(map?.name ?? id)}</a>${at ? ` <span class="muted">${esc(at)}</span>` : ""}`;
};
const onlyOn = d => d.onlyOn?.length ? `only on ${d.onlyOn.map(id => mapLink(id)).join(", ")}` : "";
const classLink = c => c ? `<a href="#class/${encodeURIComponent(c)}">${esc(title(c))}</a>` : `<span class="muted">Any</span>`;

const mods = m => Object.entries(m ?? {})
    .map(([k, v]) => `<span class="${v < 0 ? "neg" : "pos"}">${statName(k)} ${v > 0 ? "+" : ""}${num(v)}</span>`)
    .join(", ");

const facts = list => `<div class="facts">${list.filter(([, v]) => v !== "" && v != null)
    .map(([label, value]) => `<div class="fact"><b>${value}</b><span>${label}</span></div>`).join("")}</div>`;

//every class named by any skill, spell or item
const classes = () => {
    const all = new Map();
    const add = (c, kind) => {
        if (!c) return;
        const entry = all.get(c) ?? { name: c, skills: 0, spells: 0, items: 0 };
        entry[kind]++;
        all.set(c, entry);
    };
    Object.values(G.skills).forEach(s => add(s.class, "skills"));
    Object.values(G.spells).forEach(s => add(s.class, "spells"));
    Object.values(G.items).forEach(i => add(i.class, "items"));
    return [...all.values()].sort((a, b) => a.name.localeCompare(b.name));
};

//sortable, filterable tables
function table(columns, rows, { filters = [], defaultSort = 0, tabs = null } = {}) {
    const id = "t" + Math.random().toString(36).slice(2);
    const state = { sort: defaultSort, up: true, values: {}, tab: null };

    //tabs: a row of buttons, one per value of a grouping, with how many rows each has
    const tabValues = tabs ? Object.entries(rows.reduce((all, r) => {
        const v = String(tabs.value(r) ?? "");
        all[v] = (all[v] ?? 0) + 1;
        return all;
    }, {})).sort(tabs.order ?? ((a, b) => a[0].localeCompare(b[0], undefined, { numeric: true }))) : [];

    const html = `
        ${tabs ? `<div class="tabs sub-tabs" id="${id}-tabs">
            <button type="button" data-all class="active">All <span>${rows.length}</span></button>
            ${tabValues.map(([v, n]) => `<button type="button" data-tab="${esc(v)}">${esc(tabs.show ? tabs.show(v) : v || "Other")} <span>${n}</span></button>`).join("")}
        </div>` : ""}
        <div class="filters" id="${id}-f">
            <input type="search" data-filter="text" placeholder="Filter">
            ${filters.map((f, i) => `<select data-filter="${i}"><option value="">${esc(f.label)}: all</option>
                ${[...new Set(rows.map(f.value))].filter(v => v !== "" && v != null).sort((a, b) => String(a).localeCompare(String(b), undefined, { numeric: true }))
                    .map(v => `<option value="${esc(v)}">${esc(f.show ? f.show(v) : v)}</option>`).join("")}</select>`).join("")}
            <span class="muted" id="${id}-n"></span>
        </div>
        <table id="${id}"><thead><tr>${columns.map((c, i) => `<th data-col="${i}" class="${c.num ? "num" : ""}">${esc(c.label)}</th>`).join("")}</tr></thead><tbody></tbody></table>`;

    requestAnimationFrame(() => {
        const el = document.getElementById(id);
        const bar = document.getElementById(id + "-f");
        const draw = () => {
            const text = (state.values.text ?? "").toLowerCase();
            let shown = rows.filter(r => state.tab === null || String(tabs.value(r) ?? "") === state.tab)
                .filter(r => filters.every((f, i) => !state.values[i] || String(f.value(r)) === state.values[i]))
                .filter(r => !text || columns.some(c => String(c.sort ? c.sort(r) : c.value(r)).toLowerCase().includes(text)));
            const col = columns[state.sort];
            const key = r => col.sort ? col.sort(r) : col.value(r);
            shown = shown.sort((a, b) => {
                const x = key(a), y = key(b);
                const c = typeof x === "number" || typeof y === "number" ? (x ?? -1) - (y ?? -1) : String(x).localeCompare(String(y));
                return state.up ? c : -c;
            });
            el.tBodies[0].innerHTML = shown.map(r => `<tr>${columns.map(c => `<td class="${c.num ? "num" : ""}">${c.html ? c.html(r) : esc(c.value(r))}</td>`).join("")}</tr>`).join("");
            el.querySelectorAll("th").forEach((th, i) => th.className = (columns[i].num ? "num " : "") + (i === state.sort ? "sorted" + (state.up ? " up" : "") : ""));
            document.getElementById(id + "-n").textContent = `${shown.length} of ${rows.length}`;
        };
        el.tHead.addEventListener("click", e => {
            const i = +e.target.dataset.col;
            if (isNaN(i)) return;
            state.up = state.sort === i ? !state.up : true;
            state.sort = i;
            draw();
        });
        document.getElementById(id + "-tabs")?.addEventListener("click", e => {
            const button = e.target.closest("button");
            if (!button) return;
            state.tab = "all" in button.dataset ? null : button.dataset.tab;
            button.parentElement.querySelectorAll("button").forEach(b => b.classList.toggle("active", b === button));
            draw();
        });
        bar.addEventListener("input", e => {
            state.values[e.target.dataset.filter] = e.target.value;
            draw();
        });
        draw();
    });

    return html;
}

const levelSort = r => r.level ?? 0;

//list pages
const LISTS = {
    classes: {
        label: "Classes",
        count: () => classes().length,
        render: () => `<h1>Classes</h1><div class="sub">Every class named by a skill, spell or item</div>` +
            table([
                { label: "Class", value: c => c.name, html: c => classLink(c.name) },
                { label: "Skills", value: c => c.skills, num: true },
                { label: "Spells", value: c => c.spells, num: true },
                { label: "Items", value: c => c.items, num: true }
            ], classes())
    },
    skills: {
        label: "Skills",
        count: () => Object.keys(G.skills).length,
        render: path => abilityList("Skills", G.skills, path)
    },
    spells: {
        label: "Spells",
        count: () => Object.keys(G.spells).length,
        render: path => abilityList("Spells", G.spells, path)
    },
    items: {
        label: "Items",
        count: () => Object.keys(G.items).length,
        render: () => `<h1>Items</h1>` + table([
            { label: "Name", value: i => i.name, html: i => link("item", i.key) },
            { label: "Level", value: levelSort, html: i => num(i.level), num: true },
            { label: "Class", value: i => i.class, html: i => i.class ? classLink(i.class) : "" },
            { label: "Slot", value: i => i.slot || i.category },
            { label: "Stats", value: i => Object.keys(i.modifiers).join(" "), html: i => mods(i.modifiers) },
            { label: "Buy", value: i => i.buyCost ?? 0, html: i => num(i.buyCost), num: true },
            { label: "Where from", value: i => i.soldBy.length + i.droppedBy.length,
              html: i => [i.soldBy.length ? `sold by ${i.soldBy.length}` : "", i.droppedBy.length ? `drops from ${new Set(i.droppedBy.map(d => d.monster)).size}` : ""].filter(Boolean).join(", "), num: true }
        ], Object.values(G.items), {
            defaultSort: 1,
            tabs: { value: i => title(i.slot || i.category), order: (a, b) => b[1] - a[1] },
            filters: [
                { label: "Class", value: i => i.class || "any", show: title },
                { label: "Folder", value: i => i.folder }
            ]
        })
    },
    monsters: {
        label: "Monsters",
        count: () => Object.keys(G.monsters).length,
        render: () => `<h1>Monsters</h1>` + table([
            { label: "Name", value: m => m.name, html: m => link("monster", m.key) },
            { label: "Level", value: m => m.level, num: true },
            { label: "HP", value: m => m.stats.maximumHp ?? 0, html: m => num(m.stats.maximumHp), num: true },
            { label: "AC", value: m => m.stats.ac ?? 0, html: m => num(m.stats.ac), num: true },
            { label: "P.Atk", value: m => m.stats.physicalAttack ?? 0, html: m => num(m.stats.physicalAttack), num: true },
            { label: "Exp", value: m => m.exp ?? 0, html: m => num(m.exp), num: true },
            { label: "Drops", value: m => m.drops.length, num: true },
            { label: "Spawns on", value: m => m.places.map(p => G.maps[p.map]?.name ?? p.map).join(", "),
              html: m => [...new Set(m.places.map(p => p.map))].map(id => mapLink(id)).join(", ") || `<span class="muted">nowhere</span>` }
        ], Object.values(G.monsters), {
            defaultSort: 1,
            tabs: { value: m => m.folder.split("/")[0], show: v => v ? title(v.replace(/([A-Z])/g, " $1")) : "Other" },
            filters: [{ label: "Folder", value: m => m.folder }]
        })
    },
    npcs: {
        label: "NPCs",
        count: () => Object.keys(G.npcs).length,
        render: () => `<h1>NPCs</h1>` + table([
            { label: "Name", value: n => n.name, html: n => link("npc", n.key) },
            { label: "Where", value: n => n.places.map(p => G.maps[p.map]?.name ?? p.map).join(", "),
              html: n => n.places.map(p => mapLink(p.map, p.at)).join("<br>") || `<span class="muted">not placed</span>` },
            { label: "Sells", value: n => n.sells.length, num: true },
            { label: "Buys", value: n => n.buys.length, num: true },
            { label: "Teaches", value: n => n.teaches.length, num: true }
        ], Object.values(G.npcs), { tabs: { value: n => n.folder, show: v => v ? title(v.replace(/([A-Z])/g, " $1")) : "Other" } })
    }
};

//each base class and the advanced classes it leads to, as in the class plans
const CLASS_TREE = [
    ["peasant", []],
    ["warrior", ["gladiator", "champion"]],
    ["wizard", ["elementalist", "enchanter"]],
    ["priest", ["bishop", "bard"]],
    ["monk", ["disciple", "druid"]],
    ["rogue", ["assassin"]]
];

//first paragraph only: the rest repeats the gold, items and trainer shown elsewhere
const shortDescription = a => (a.description ?? "").split(/\n\s*\n/)[0].trim();

//base class tabs, then a row with the base class and its advanced classes, then that class's list
function abilityList(heading, all, path = "") {
    const [openBase, openClass] = path.toLowerCase().split("/");
    const list = Object.values(all);
    const placed = new Set(CLASS_TREE.flatMap(([base, advanced]) => [base, ...advanced]));
    const others = [...new Set(list.map(a => a.class).filter(c => !placed.has(c)))].sort();
    const tree = others.length ? [...CLASS_TREE, ["other", others]] : CLASS_TREE;
    const of = c => list.filter(a => (a.class || "") === (c === "none" ? "" : c));

    const columns = [
        { label: "Name", value: a => a.name, html: a => link(a.kind, a.key) },
        { label: "Level", value: levelSort, html: a => num(a.level), num: true },
        { label: "Stats", value: a => Object.values(a.requirements.stats ?? {}).join(" "),
          html: a => Object.entries(a.requirements.stats ?? {}).map(([k, v]) => `${statName(k)} ${v}`).join(", ") },
        { label: "Description", value: shortDescription, html: a => esc(shortDescription(a)) },
        { label: "Taught by", value: a => a.taughtBy.join(" "), html: a => a.taughtBy.map(n => link("npc", n)).join(", ") || `<span class="muted">nobody</span>` }
    ];
    const classTable = c => table(columns, of(c), { defaultSort: 1 });

    return `<h1>${heading}</h1>` + panels(tree.map(([base, advanced]) => {
        //"other" holds classes outside the plans, and abilities with no class
        const classes = base === "other" ? [...advanced, ...(list.some(a => !a.class) ? ["none"] : [])] : [base, ...advanced];
        const rows = classes.flatMap(of);
        return [title(base), rows, () => panels(classes.map(c => [c === "none" ? "No class" : title(c), of(c), () => classTable(c)]), "inner",
            Math.max(0, classes.indexOf(openClass)))];
    }), "outer", Math.max(0, tree.findIndex(([base]) => base === openBase)));
}

//a row of tabs, each showing one panel: [label, rows, render(rows)]
function panels(list, style = "", open = 0) {
    open = Math.max(0, Math.min(open, list.length - 1));
    const id = "p" + Math.random().toString(36).slice(2);
    requestAnimationFrame(() => document.getElementById(id)?.addEventListener("click", e => {
        const button = e.target.closest("button");
        const box = document.getElementById(id);
        if (!button || button.closest(".tabs")?.parentElement !== box) return;
        e.stopPropagation();
        box.querySelectorAll(":scope > .tabs button").forEach(b => b.classList.toggle("active", b === button));
        box.querySelectorAll(":scope > .panel").forEach((p, i) => {
            p.hidden = String(i) !== button.dataset.panel;
            if (!p.hidden && !p.dataset.drawn) draw(p, i);
        });
    }));
    const draw = (panel, i) => {
        const [, rows, render] = list[i];
        panel.innerHTML = rows.length ? render(rows) : `<p class="muted">None yet</p>`;
        panel.dataset.drawn = "1";
    };
    requestAnimationFrame(() => {
        const first = document.getElementById(id)?.querySelectorAll(":scope > .panel")[open];
        if (first && !first.dataset.drawn) draw(first, open);
    });
    return `<div id="${id}" class="panels ${style}"><div class="tabs">${list.map(([label, rows], i) =>
        `<button type="button" data-panel="${i}" class="${i === open ? "active" : ""}">${esc(label)} <span>${rows.length}</span></button>`).join("")}</div>` +
        list.map((_, i) => `<div class="panel"${i !== open ? " hidden" : ""}></div>`).join("") + `</div>`;
}

//detail pages
const DETAILS = {
    class(name) {
        const of = list => Object.values(list).filter(x => x.class === name);
        const abilityColumns = [
            { label: "Level", value: levelSort, html: a => num(a.level), num: true },
            { label: "Name", value: a => a.name, html: a => link(a.kind, a.key) },
            { label: "Gold", value: a => a.requirements.gold ?? 0, html: a => num(a.requirements.gold), num: true },
            { label: "Stats needed", value: a => "", html: a => Object.entries(a.requirements.stats ?? {}).map(([k, v]) => `${statName(k)} ${v}`).join(", ") },
            { label: "Taught by", value: a => a.taughtBy.join(" "), html: a => a.taughtBy.map(n => link("npc", n)).join(", ") || `<span class="muted">nobody</span>` }
        ];
        return `<h1>${esc(title(name))}</h1><div class="sub">Class</div>` + panels([
            ["Skills", of(G.skills), list => table(abilityColumns, list)],
            ["Spells", of(G.spells), list => table(abilityColumns, list)],
            ["Items", of(G.items), list => table([
                { label: "Level", value: levelSort, html: i => num(i.level), num: true },
                { label: "Name", value: i => i.name, html: i => link("item", i.key) },
                { label: "Slot", value: i => i.slot || i.category },
                { label: "Stats", value: i => "", html: i => mods(i.modifiers) },
                { label: "Buy", value: i => i.buyCost ?? 0, html: i => num(i.buyCost), num: true }
            ], list, { tabs: { value: i => title(i.slot || i.category) } })]
        ]);
    },

    item(key) {
        const i = G.items[key];
        const drops = [...i.droppedBy].sort((a, b) => b.chance - a.chance);
        return `<h1>${esc(i.name)}</h1><div class="sub">${esc([i.slot || i.category, i.folder].filter(Boolean).join(" · "))} · <span class="tag">${esc(i.key)}</span></div>` +
            facts([
                ["Level", num(i.level)], ["Class", i.class ? classLink(i.class) : "Any"], ["Circle", num(i.circle)],
                ["Gender", esc(i.gender ?? "")], ["Buy", num(i.buyCost)], ["Sell", num(i.sellValue)], ["Weight", num(i.weight)],
                ["Durability", num(i.durability)], ["Stacks to", i.maxStacks > 1 ? num(i.maxStacks) : ""],
                ["Enchantable", i.enchantable ? "Yes" : ""], ["Dyeable", i.dyeable ? "Yes" : ""],
                ["Flags", esc(i.flags.join(", "))]
            ]) +
            (Object.keys(i.modifiers).length ? `<h2>Stats</h2><div>${mods(i.modifiers)}</div>` : "") +
            (i.description ? `<h2>Description</h2><div class="desc">${esc(i.description)}</div>` : "") +
            `<h2>Sold by</h2>${i.soldBy.map(n => `${link("npc", n)} <span class="muted">${G.npcs[n].places.map(p => mapLink(p.map, p.at)).join(", ")}</span>`).join("<br>") || `<span class="muted">Nobody</span>`}` +
            `<h2>Bought by</h2>${i.boughtBy.map(n => link("npc", n)).join(", ") || `<span class="muted">Nobody</span>`}` +
            `<h2>Dropped by</h2>${drops.length ? `<table><thead><tr><th>Monster</th><th class="num">Level</th><th class="num">Chance</th><th>Note</th></tr></thead><tbody>${drops.map(d =>
                `<tr><td>${link("monster", d.monster)}</td><td class="num">${G.monsters[d.monster].level}</td><td class="num">${pct(d.chance)}</td><td>${onlyOn(d)}</td></tr>`).join("")}</tbody></table>` : `<span class="muted">Nothing</span>`}` +
            `<details><summary>Scripts</summary><pre class="raw">${esc(i.scripts.join(", "))}</pre></details>`;
    },

    monster(key) {
        const m = G.monsters[key];
        const s = m.stats;
        const statFacts = Object.entries(s).filter(([k]) => k !== "level").map(([k, v]) => [statName(k), num(v)]);
        return `<h1>${esc(m.name)}</h1><div class="sub">${["Monster", `level ${m.level}`, m.folder].filter(Boolean).map(esc).join(" · ")} · <span class="tag">${esc(m.key)}</span></div>` +
            facts([["Level", m.level], ...statFacts, ["Exp", num(m.exp)], ["Gold", m.gold ? `${num(m.gold[0])}–${num(m.gold[1])}` : ""],
                ["Aggro range", num(m.aggroRange)]]) +
            `<h2>Timings</h2>` + facts(Object.entries(m.timings).filter(([, v]) => v != null).map(([k, v]) => [statName(k).replace(" Interval Ms", " every (ms)"), num(v)])) +
            `<h2>Skills and spells</h2>${[...m.skills.map(k => link("skill", k)), ...m.spells.map(k => link("spell", k))].join(", ") || `<span class="muted">None</span>`}` +
            `<h2>Drops</h2>${m.drops.length ? `<table><thead><tr><th>Item</th><th class="num">Chance</th><th>Loot table</th><th>Note</th></tr></thead><tbody>${[...m.drops].sort((a, b) => b.chance - a.chance).map(d =>
                `<tr><td>${link("item", d.item)}</td><td class="num">${pct(d.chance)}</td><td class="muted">${esc(d.table)}</td><td>${onlyOn(d)}</td></tr>`).join("")}</tbody></table>` : `<span class="muted">Nothing</span>`}` +
            `<h2>Spawns</h2>${m.places.length ? `<table><thead><tr><th>Map</th><th class="num">Up to</th><th class="num">Per spawn</th><th class="num">Every (s)</th></tr></thead><tbody>${m.places.map(p =>
                `<tr><td>${mapLink(p.map)}</td><td class="num">${num(p.max)}</td><td class="num">${num(p.perSpawn)}</td><td class="num">${num(p.everySecs)}</td></tr>`).join("")}</tbody></table>` : `<span class="muted">Not placed on any map</span>`}`;
    },

    skill(key) { return ability(G.skills[key]); },
    spell(key) { return ability(G.spells[key]); },

    npc(key) {
        const n = G.npcs[key];
        return `<h1>${esc(n.name)}</h1><div class="sub">${["NPC", n.folder].filter(Boolean).map(esc).join(" · ")} · <span class="tag">${esc(n.key)}</span></div>` +
            `<h2>Where</h2>${n.places.map(p => mapLink(p.map, p.at)).join("<br>") || `<span class="muted">Not placed on any map</span>`}` +
            (n.teaches.length ? `<h2>Teaches</h2><table><thead><tr><th>Name</th><th>Kind</th><th class="num">Level</th><th>Class</th></tr></thead><tbody>${n.teaches.map(t => {
                const a = (t.kind === "skill" ? G.skills : G.spells)[t.key];
                return `<tr><td>${link(t.kind, t.key)}</td><td>${title(t.kind)}</td><td class="num">${a ? num(a.level) : ""}</td><td>${a?.class ? classLink(a.class) : ""}</td></tr>`;
            }).join("")}</tbody></table>` : "") +
            (n.sells.length ? `<h2>Sells</h2><table><thead><tr><th>Item</th><th class="num">Level</th><th class="num">Price</th><th class="num">Stock</th></tr></thead><tbody>${n.sells.map(s => {
                const i = G.items[s.item];
                return `<tr><td>${link("item", s.item)}</td><td class="num">${i ? num(i.level) : ""}</td><td class="num">${i ? num(i.buyCost) : ""}</td><td class="num">${num(s.stock)}</td></tr>`;
            }).join("")}</tbody></table>` : "") +
            (n.buys.length ? `<h2>Buys</h2>${n.buys.map(b => link("item", b.item)).join(", ")}` : "");
    }
};

function ability(a) {
    const r = a.requirements;
    return `<h1>${esc(a.name)}</h1><div class="sub">${[title(a.kind), a.folder].filter(Boolean).map(esc).join(" · ")} · <span class="tag">${esc(a.key)}</span></div>` +
        facts([["Level", num(a.level)], ["Class", a.class ? classLink(a.class) : "None"], ["Gold", num(r.gold)],
            ["Cooldown", a.cooldownMs ? `${num(a.cooldownMs / 1000)} s` : ""], ["Cast lines", num(a.castLines)],
            ["Target", esc(a.spellType ?? "")], ["Category", esc(a.category ?? "")],
            ["Levels up", a.levelsUp ? "Yes" : ""], ["Assail", a.isAssail ? "Yes" : ""]]) +
        (r.stats ? `<h2>Stats needed</h2>${Object.entries(r.stats).map(([k, v]) => `${statName(k)} ${v}`).join(", ")}` : "") +
        (r.items?.length ? `<h2>Items needed</h2>${r.items.map(x => `${link("item", x.itemTemplateKey ?? x.templateKey ?? x)}${x.amount ? ` × ${x.amount}` : ""}`).join(", ")}` : "") +
        (r.skills?.length || r.spells?.length ? `<h2>Needs first</h2>${[...(r.skills ?? []).map(x => link("skill", x.templateKey ?? x)), ...(r.spells ?? []).map(x => link("spell", x.templateKey ?? x))].join(", ")}` : "") +
        `<h2>Taught by</h2>${a.taughtBy.map(n => `${link("npc", n)} <span class="muted">${G.npcs[n].places.map(p => mapLink(p.map, p.at)).join(", ")}</span>`).join("<br>") || `<span class="muted">Nobody</span>`}` +
        (a.description ? `<h2>Description</h2><div class="desc">${esc(a.description)}</div>` : "") +
        `<h2>Script settings</h2><pre class="raw">${esc(JSON.stringify(a.scripts, null, 2))}</pre>`;
}

//search across everything
function searchResults(text) {
    const q = text.toLowerCase();
    const groups = [
        ["Classes", classes().filter(c => c.name.includes(q)).map(c => classLink(c.name))],
        ...[["Items", "item", G.items], ["Monsters", "monster", G.monsters], ["Skills", "skill", G.skills], ["Spells", "spell", G.spells], ["NPCs", "npc", G.npcs]]
            .map(([label, kind, all]) => [label, Object.values(all).filter(x => x.name.toLowerCase().includes(q) || x.key.toLowerCase().includes(q))
                .sort((a, b) => a.name.localeCompare(b.name)).map(x => link(kind, x.key))]),
        ["Maps", Object.values(G.maps).filter(m => m.name.toLowerCase().includes(q) || m.id.toLowerCase().includes(q)).map(m => mapLink(m.id))]
    ];
    const found = groups.filter(([, list]) => list.length);
    return `<h1>Search: ${esc(text)}</h1>` + (found.map(([label, list]) => `<h2>${label} (${list.length})</h2>${list.join("<br>")}`).join("") || `<p class="muted">Nothing found</p>`);
}

function route() {
    const [kind, ...rest] = decodeURIComponent(location.hash.slice(1)).split("/");
    const key = rest.join("/");
    const section = { class: "classes", item: "items", monster: "monsters", skill: "skills", spell: "spells", npc: "npcs" }[kind] ?? kind;

    document.querySelectorAll("#sections a").forEach(a => a.classList.toggle("active", a.dataset.section === section));

    const exists = kind === "class" || ({ item: G.items, monster: G.monsters, skill: G.skills, spell: G.spells, npc: G.npcs }[kind]?.[key]);
    main.innerHTML = DETAILS[kind] && key && exists ? DETAILS[kind](key)
        : LISTS[kind] ? LISTS[kind].render(key)
        : kind === "search" ? searchResults(key)
        : LISTS.classes.render();
    main.scrollTop = 0;
}

document.getElementById("sections").innerHTML = Object.entries(LISTS)
    .map(([k, l]) => `<a href="#${k}" data-section="${k}">${l.label} <span>${l.count()}</span></a>`).join("") +
    `<a href="index.html">Maps <span>${Object.keys(G.maps).length}</span></a>`;

let searchTimer;
search.addEventListener("input", () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(() => location.hash = search.value.trim() ? `search/${encodeURIComponent(search.value.trim())}` : "classes", 200);
});

window.addEventListener("hashchange", route);
route();
