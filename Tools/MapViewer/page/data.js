"use strict";

//The game data browser: a home page, lists and detail pages for classes, skills, spells, items, monsters and NPCs,
//built from window.GAME (written by build_game_data.py). Links look like #item/stilla, #skills/warrior/gladiator,
//#class/gladiator or #search/mummy.

const G = window.GAME;
const main = document.getElementById("main");
const search = document.getElementById("search");
const suggestions = document.getElementById("suggestions");

/* ---------- words and numbers ---------- */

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
const words = s => title(String(s ?? "").replace(/([a-z])([A-Z])/g, "$1 $2"));
const pct = c => c == null ? "" : `${+(c * 100).toFixed(3)}%`;
const plural = (n, one, many = one + "s") => `${num(n)} ${n === 1 ? one : many}`;

/* ---------- classes ---------- */

//each base class and the advanced classes it leads to, as in the class plans
const CLASS_TREE = [
    ["peasant", []],
    ["warrior", ["gladiator", "champion"]],
    ["wizard", ["elementalist", "enchanter"]],
    ["priest", ["bishop", "bard"]],
    ["monk", ["disciple", "druid"]],
    ["rogue", ["assassin"]]
];

//what each class is for, from Tools/MapViewer/classes.json
const CLASS_INFO = G.classInfo?.classes ?? {};
const ROLE_LEVELS = [["primary", "Main role"], ["secondary", "Second role"], ["tertiary", "Also"]];
const rolesHtml = c => glance(ROLE_LEVELS.map(([k, label]) => [label, (CLASS_INFO[c]?.roles?.[k] ?? []).map(esc).join(", ")]));
const classAbout = c => CLASS_INFO[c]
    ? `<div class="layout class-about"><div>${card("About", `<p class="desc">${esc(CLASS_INFO[c].description)}</p>`)}</div>` +
      `<aside>${CLASS_INFO[c].roles ? card("Roles", rolesHtml(c)) : ""}</aside></div>`
    : "";

const baseOf = c => CLASS_TREE.find(([base, advanced]) => base === c || advanced.includes(c))?.[0] ?? "other";
const classColour = c => `var(--${baseOf(c)})`;
const classBadge = c => c
    ? `<a class="badge class" style="--c:${classColour(c)}" href="#class/${encodeURIComponent(c)}">${esc(title(c))}</a>`
    : `<span class="badge">Any class</span>`;

const allClasses = () => {
    const found = new Set([...Object.values(G.skills), ...Object.values(G.spells), ...Object.values(G.items)].map(x => x.class).filter(Boolean));
    CLASS_TREE.forEach(([base, advanced]) => [base, ...advanced].forEach(c => found.add(c)));
    return [...found];
};

const abilitiesOf = c => [...Object.values(G.skills), ...Object.values(G.spells)].filter(a => a.class === c);

/* ---------- small pieces ---------- */

const KINDS = { item: "items", monster: "monsters", skill: "skills", spell: "spells", npc: "npcs", quest: "quests" };
//the server ignores case in template keys, so a quest's "thibault" is the NPC "Thibault"
const LOWER = Object.fromEntries(Object.entries(KINDS).map(([kind, list]) =>
    [kind, Object.fromEntries(Object.keys(G[list] ?? {}).map(k => [k.toLowerCase(), k]))]));
const keyOf = (kind, key) => G[KINDS[kind]]?.[key] ? key : LOWER[kind]?.[String(key ?? "").toLowerCase()] ?? key;
const thingOf = (kind, key) => G[KINDS[kind]]?.[keyOf(kind, key)];
const href = (kind, key) => `#${kind}/${encodeURIComponent(keyOf(kind, key))}`;

const nameOf = (kind, key) => { const t = thingOf(kind, key); return t?.name ?? t?.title; };
const link = (kind, key, text) => thingOf(kind, key)
    ? `<a href="${href(kind, key)}">${esc(text ?? nameOf(kind, key))}</a>`
    : `<span class="missing" title="No ${kind} with this key">${esc(text ?? key)}</span>`;

//map ids ignore case too: a quest's "PorteForest4R" is the map "porteForest4R"
const MAP_LOWER = Object.fromEntries(Object.keys(G.maps).map(k => [k.toLowerCase(), k]));
const mapId = id => G.maps[id] ? id : MAP_LOWER[String(id ?? "").toLowerCase()] ?? id;
const mapName = id => G.maps[mapId(id)]?.name ?? id;

const mapHref = (id, at) => {
    const point = at ? String(at).match(/(\d+)\s*,\s*(\d+)/) : null;
    return `index.html#${encodeURIComponent(mapId(id))}${point ? `@${point[1]},${point[2]}` : ""}`;
};
const mapLink = (id, at) => `<a href="${mapHref(id, at)}">${esc(mapName(id))}</a>${at ? ` <span class="muted">${esc(at)}</span>` : ""}`;

const lvl = n => {
    if (n == null || n === "") return "";
    const band = n <= 10 ? "b1" : n <= 40 ? "b2" : n <= 70 ? "b3" : "b4";
    return `<span class="lvl ${band}">${num(n)}</span>`;
};

const statChips = stats => {
    const list = Object.entries(stats ?? {});
    return list.length ? `<div class="chips">${list.map(([k, v]) => `<span class="chip"><b>${statName(k)}</b>${num(v)}</span>`).join("")}</div>` : "";
};

const modChips = m => {
    const list = Object.entries(m ?? {});
    return list.length ? `<div class="chips">${list.map(([k, v]) =>
        `<span class="chip ${v < 0 ? "neg" : "pos"}"><b>${statName(k)}</b>${v > 0 ? "+" : ""}${num(v)}</span>`).join("")}</div>` : "";
};

//label and value pairs; empty values are left out, and nothing at all gives ""
const glance = list => {
    const shown = list.filter(([, v]) => v !== "" && v != null && v !== false);
    return shown.length ? `<dl class="glance">${shown.map(([label, value]) => `<dt>${label}</dt><dd>${value}</dd>`).join("")}</dl>` : "";
};

const card = (heading, body, count) =>
    `<section class="card">${heading ? `<h2 class="section">${heading}${count != null ? ` <span class="count">${num(count)}</span>` : ""}</h2>` : ""}${body}</section>`;

const crumbs = list => `<nav class="crumbs">${list.map(([text, to]) => to ? `<a href="${to}">${esc(text)}</a>` : `<span>${esc(text)}</span>`)
    .join(`<span class="sep">/</span>`)}</nav>`;

const pageHead = ({ trail = [], name, badges = [], sub = "" }) =>
    crumbs([["Home", "#"], ...trail]) +
    `<div class="head"><h1>${esc(name)}</h1><div class="badges">${badges.join("")}</div>${sub ? `<div class="sub">${sub}</div>` : ""}</div>`;

const shortDescription = a => (a.description ?? "").split(/\n\s*\n/)[0].trim();
const nobody = `<span class="nobody">Nobody yet</span>`;
const placesOf = npc => thingOf("npc", npc)?.places.map(p => mapLink(p.map, p.at)).join(", ") ?? "";

/* ---------- tables ---------- */

//a sortable, filterable table in a card. Rows with rowHref open their page when clicked anywhere
function table(columns, rows, { filters = [], defaultSort = 0, groups = null, rowHref = null, empty = "Nothing here yet" } = {}) {
    const id = "t" + Math.random().toString(36).slice(2);
    const state = { sort: defaultSort, up: true, values: {}, group: null };

    const groupValues = groups ? Object.entries(rows.reduce((all, r) => {
        const v = String(groups.value(r) ?? "");
        all[v] = (all[v] ?? 0) + 1;
        return all;
    }, {})).sort(groups.order ?? ((a, b) => b[1] - a[1])) : [];

    const html = `
        ${groups && groupValues.length > 1 ? `<div class="tabs sub-tabs" id="${id}-g">
            <button type="button" data-all class="active">All <span>${rows.length}</span></button>
            ${groupValues.map(([v, n]) => `<button type="button" data-group="${esc(v)}">${esc(groups.show ? groups.show(v) : v || "Other")} <span>${n}</span></button>`).join("")}
        </div>` : ""}
        <section class="card flush">
            <div class="toolbar" id="${id}-f">
                <input type="search" data-filter="text" placeholder="Filter this list" aria-label="Filter this list">
                ${filters.map((f, i) => `<select data-filter="${i}" aria-label="${esc(f.label)}"><option value="">${esc(f.label)}: all</option>
                    ${[...new Set(rows.map(f.value))].filter(v => v !== "" && v != null).sort((a, b) => String(a).localeCompare(String(b), undefined, { numeric: true }))
                        .map(v => `<option value="${esc(v)}">${esc(f.show ? f.show(v) : v)}</option>`).join("")}</select>`).join("")}
                <span class="count" id="${id}-n"></span>
            </div>
            <div class="scroll"><table id="${id}"><thead><tr>${columns.map((c, i) =>
                `<th data-col="${i}" class="sortable ${c.num ? "num" : ""}">${esc(c.label)}</th>`).join("")}</tr></thead><tbody></tbody></table></div>
            <div class="table-empty" id="${id}-e" hidden>${esc(empty)}</div>
        </section>`;

    requestAnimationFrame(() => {
        const el = document.getElementById(id);
        if (!el) return;
        const draw = () => {
            const text = (state.values.text ?? "").toLowerCase();
            const col = columns[state.sort];
            const key = r => col.value(r);
            const shown = rows
                .filter(r => state.group === null || String(groups.value(r) ?? "") === state.group)
                .filter(r => filters.every((f, i) => !state.values[i] || String(f.value(r)) === state.values[i]))
                .filter(r => !text || columns.some(c => String(c.value(r) ?? "").toLowerCase().includes(text)))
                .sort((a, b) => {
                    const x = key(a), y = key(b);
                    const c = typeof x === "number" || typeof y === "number" ? (x ?? -1) - (y ?? -1)
                        : String(x ?? "").localeCompare(String(y ?? ""), undefined, { numeric: true });
                    return (state.up ? c : -c) || String(a.name ?? "").localeCompare(String(b.name ?? ""));
                });
            el.tBodies[0].innerHTML = shown.map(r => `<tr${rowHref ? ` data-href="${esc(rowHref(r))}"` : ""}>${columns.map(c =>
                `<td class="${[c.num ? "num" : "", c.cls ?? ""].join(" ")}">${c.html ? c.html(r) : esc(c.value(r))}</td>`).join("")}</tr>`).join("");
            el.querySelectorAll("th").forEach((th, i) => th.className = `sortable ${columns[i].num ? "num" : ""} ${i === state.sort ? "sorted" + (state.up ? " up" : "") : ""}`);
            document.getElementById(id + "-n").textContent = shown.length === rows.length ? plural(rows.length, "row") : `${num(shown.length)} of ${num(rows.length)}`;
            document.getElementById(id + "-e").hidden = shown.length > 0;
        };
        el.tHead.addEventListener("click", e => {
            const i = +e.target.dataset.col;
            if (isNaN(i)) return;
            state.up = state.sort === i ? !state.up : !columns[i].num;
            state.sort = i;
            draw();
        });
        el.tBodies[0].addEventListener("click", e => {
            const row = e.target.closest("tr[data-href]");
            if (row && !e.target.closest("a")) location.href = row.dataset.href;
        });
        document.getElementById(id + "-g")?.addEventListener("click", e => {
            const button = e.target.closest("button");
            if (!button) return;
            state.group = "all" in button.dataset ? null : button.dataset.group;
            button.parentElement.querySelectorAll("button").forEach(b => b.classList.toggle("active", b === button));
            draw();
        });
        document.getElementById(id + "-f").addEventListener("input", e => {
            state.values[e.target.dataset.filter] = e.target.value;
            draw();
        });
        draw();
    });

    return html;
}

//a row of tabs, each showing one panel: [label, rows, render(rows), colour]. Panels are drawn when first shown
function panels(list, style = "", open = 0) {
    open = Math.max(0, Math.min(open, list.length - 1));
    const id = "p" + Math.random().toString(36).slice(2);
    const draw = (panel, i) => {
        const [, rows, render] = list[i];
        panel.innerHTML = rows.length ? render(rows) : `<div class="card empty">None yet</div>`;
        panel.dataset.drawn = "1";
    };
    requestAnimationFrame(() => {
        const box = document.getElementById(id);
        if (!box) return;
        const first = box.querySelectorAll(":scope > .panel")[open];
        if (first) draw(first, open);
        box.addEventListener("click", e => {
            const button = e.target.closest("button");
            if (!button || button.closest(".tabs")?.parentElement !== box) return;
            e.stopPropagation();
            box.querySelectorAll(":scope > .tabs button").forEach(b => b.classList.toggle("active", b === button));
            box.querySelectorAll(":scope > .panel").forEach((p, i) => {
                p.hidden = String(i) !== button.dataset.panel;
                if (!p.hidden && !p.dataset.drawn) draw(p, i);
            });
        });
    });
    return `<div id="${id}" class="panels ${style}"><div class="tabs">${list.map(([label, rows, , colour], i) =>
        `<button type="button" data-panel="${i}" class="${i === open ? "active" : ""}"${colour ? ` style="--c:${colour}"` : ""}>${esc(label)} <span>${rows.length}</span></button>`).join("")}</div>` +
        list.map((_, i) => `<div class="panel"${i !== open ? " hidden" : ""}></div>`).join("") + `</div>`;
}

/* ---------- columns used in several places ---------- */

const nameCol = kind => ({ label: "Name", value: x => x.name, html: x => link(kind, x.key), cls: "name" });
const levelCol = { label: "Level", value: x => x.level ?? 0, html: x => lvl(x.level), num: true };

const abilityColumns = [
    nameCol("skill"),
    levelCol,
    { label: "Stats", value: a => Object.values(a.requirements.stats ?? {}).join(" "), html: a => statChips(a.requirements.stats) },
    { label: "Description", value: shortDescription, html: a => esc(shortDescription(a)), cls: "wrap" },
    { label: "Taught by", value: a => a.taughtBy.map(n => G.npcs[n]?.name).join(" "), html: a => a.taughtBy.map(n => link("npc", n)).join(", ") || nobody }
].map((c, i) => i === 0 ? { ...c, html: a => link(a.kind, a.key) } : c);

const abilityTable = list => table(abilityColumns, list, { defaultSort: 1, rowHref: a => href(a.kind, a.key) });

/* ---------- quests ---------- */

const QUESTS = Object.values(G.quests ?? {});

//the game's colour codes, such as {=s, don't belong on a page
const plain = text => String(text ?? "").replace(/\{=[a-z]/gi, "");

const levelRange = q => {
    const { minLevel: lo, maxLevel: hi } = q.requires ?? {};
    return lo && hi ? `${lo}–${hi}` : lo ? `${lo}+` : hi ? `up to ${hi}` : "Any";
};

const STEP_TYPES = {
    Talk: { label: "Talk", tone: "var(--wizard)" },
    Bring: { label: "Bring", tone: "var(--priest)" },
    Visit: { label: "Visit", tone: "var(--monk)" },
    Kill: { label: "Kill", tone: "var(--warrior)" },
    Say: { label: "Say", tone: "var(--rogue)" }
};

//everything a quest touches, for the links both ways
const questLinks = q => q.scripted ? {
    npcs: new Set(q.usedBy.npcs),
    monsters: new Set([...q.usedBy.monsters, ...q.mentions.monsters]),
    items: new Set([...q.usedBy.items, ...q.mentions.items, ...Object.keys(q.rewards.items ?? {})]),
    maps: new Set([...q.usedBy.maps, ...q.mentions.maps])
} : questLinkSets(q);

const questLinkSets = q => {
    const npcs = new Set([q.start?.npc, ...(q.steps ?? []).flatMap(s => [s.npc, ...(s.reminders ?? []).map(r => r.npc)])].filter(Boolean));
    const monsters = new Set((q.steps ?? []).flatMap(s => [...(s.monsters ?? []).flatMap(m => m.anyOf ?? []), ...(s.items ?? []).flatMap(i => i.droppedBy ?? [])]));
    const items = new Set([...(q.steps ?? []).flatMap(s => [...(s.items ?? []).map(i => i.item), ...Object.keys(s.rewards?.items ?? {}), ...(s.weapon ? [s.weapon] : [])]), ...Object.keys(q.rewards?.items ?? {})]);
    const maps = new Set((q.steps ?? []).map(s => s.map).filter(Boolean));
    return { npcs, monsters, items, maps };
};

const totalOf = v => [].concat(v ?? []).reduce((a, b) => a + b, 0);
const stageCount = q => (q.stages ?? []).reduce((n, g) => n + g.stages.length, 0);
const questNpcs = q => q.scripted ? q.usedBy.npcs : [...questLinks(q).npcs];
const rewardLine = q => {
    const r = q.rewards ?? {};
    return [totalOf(r.experience) ? `${num(totalOf(r.experience))} exp` : "", totalOf(r.gold) ? `${num(totalOf(r.gold))} gold` : "",
        ...Object.keys(r.items ?? {}).map(k => nameOf("item", k) ?? k)].filter(Boolean).map(esc).join(", ");
};

const questsFor = (kind, key) => QUESTS.filter(q => [...questLinks(q)[kind]].some(k => String(k).toLowerCase() === key.toLowerCase()));

const questCard = (kind, key) => {
    const list = questsFor(kind, key);
    return list.length ? card("Quests", `<ul class="list-plain">${list.map(q => `<li>${link("quest", q.templateKey)}<span class="meta">Level ${levelRange(q)}</span></li>`).join("")}</ul>`, list.length) : "";
};

//what one step asks of the player, in a line
function stepSummary(step) {
    if (step.description) return esc(step.description);
    switch (step.type) {
        case "Talk": return `Talk to ${link("npc", step.npc)}`;
        case "Say": return `Say to ${link("npc", step.npc)}: ${(step.phrases ?? []).map(p => `<q>${esc(plain(p))}</q>`).join(" or ")}`;
        case "Visit": return `Go to ${step.map ? mapLink(step.map, step.tiles?.length === 1 ? step.tiles[0] : null) : "a place"}${step.tiles?.length > 1 ? ` <span class="muted">(any of ${step.tiles.length} tiles)</span>` : ""}${step.items?.length ? ` with ${step.items.map(i => `${i.count ?? 1} × ${link("item", i.item)}`).join(", ")}` : ""}`;
        case "Kill": return `Kill ${(step.monsters ?? []).map(m => `${m.count ?? 1} × ${(m.anyOf ?? []).length === 1 ? link("monster", m.anyOf[0], m.name) : esc(m.name ?? "monster")}`).join(", ")}${step.weapon ? ` using only ${link("item", step.weapon)}` : ""}${step.summon ? `, who appears at ${mapLink(step.summon.map, step.summon.at)}` : ""}`;
        case "Bring": return `Bring ${link("npc", step.npc)} ${(step.items ?? []).map(i => `${i.count ?? 1} × ${link("item", i.item)}`).join(", ")}`;
        default: return esc(step.type);
    }
}

//what one step gives, as a sentence: "You get 600 experience, 300 gold, then are taken to Abel Port (15, 53)"
function stepRewardText(r) {
    if (!r) return "";
    const parts = [
        r.experience ? `${num(r.experience)} experience` : "",
        r.gold ? `${num(r.gold)} gold` : "",
        ...Object.entries(r.items ?? {}).map(([k, n]) => `${n > 1 ? `${num(n)} × ` : ""}${link("item", k)}`),
        ...(r.skills ?? []).map(k => link("skill", k)),
        ...(r.spells ?? []).map(k => link("spell", k)),
        r.legendMark ? `the legend mark “${esc(plain(r.legendMark.text))}”` : ""
    ].filter(Boolean);
    const place = /^(\w+):\((\d+),\s*(\d+)\)$/.exec(r.teleport ?? "");
    const moved = place ? `taken to ${mapLink(place[1], `(${place[2]}, ${place[3]})`)}` : "";
    if (!parts.length) return moved ? `You are ${moved}` : "";
    return `You get ${parts.join(", ")}${moved ? `, then are ${moved}` : ""}`;
}

const minutesText = m => m >= 60 ? `${num(m / 60)} hours` : `${num(m)} minutes`;

function stepCard(step, i) {
    const type = STEP_TYPES[step.type] ?? { label: step.type, tone: "var(--other)" };
    const facts = [
        step.timeLimitMinutes ? `<span class="badge warn">${num(step.timeLimitMinutes)} minute limit</span>` : "",
        step.sharedWithGroup ? `<span class="badge">Shared with group</span>` : ""
    ].join("");
    const choices = choiceList(step.choices);
    const kills = (step.monsters ?? []).filter(m => (m.anyOf ?? []).length > 1);
    const drops = (step.items ?? []).filter(x => x.droppedBy?.length);
    const dialogue = (step.pages ?? []).length || choices;
    return `<li class="step" style="--c:${type.tone}">
        <div class="step-n">${i + 1}</div>
        <div class="step-body card">
            <div class="step-head"><span class="badge class" style="--c:${type.tone}">${type.label}</span><span class="step-what">${stepSummary(step)}</span>${facts}</div>
            ${kills.map(m => `<div class="step-extra"><span class="muted">${esc(m.name)} can be any of</span> ${monsterNames(m.anyOf)}</div>`).join("")}
            ${drops.map(x => `<div class="step-extra"><span class="muted">${esc(nameOf("item", x.item) ?? x.item)} drops from</span> ${monsterNames(x.droppedBy)}</div>`).join("")}
            ${stepRewardText(step.rewards) ? `<div class="step-extra"><span class="muted">${stepRewardText(step.rewards)}</span></div>` : ""}
            ${step.message ? `<div class="step-extra"><span class="muted">When done:</span> ${esc(plain(step.message))}</div>` : ""}
            ${(step.reminders ?? []).map(r => `<div class="step-extra"><span class="muted">If you ask ${link("npc", r.npc)} meanwhile:</span> <q>${esc(plain(r.text))}</q></div>`).join("")}
            ${dialogue ? `<details><summary>Dialogue</summary>${pagesHtml(step.pages)}${choices}</details>` : ""}
        </div>
    </li>`;
}

//monsters listed once per name: "Goblin Soldier (8 versions)" links to the lowest level one
const monsterNames = keys => {
    const byName = new Map();
    keys.forEach(k => {
        const name = nameOf("monster", k) ?? k;
        byName.set(name, [...(byName.get(name) ?? []), k]);
    });
    return [...byName].map(([name, list]) => {
        const sorted = [...list].sort((a, b) => (thingOf("monster", a)?.level ?? 0) - (thingOf("monster", b)?.level ?? 0));
        const levels = [...new Set(sorted.map(k => thingOf("monster", k)?.level).filter(n => n != null))];
        return link("monster", sorted[0], name) + (list.length > 1
            ? ` <span class="muted">(${list.length} versions, level ${levels[0]}${levels.length > 1 ? `–${levels[levels.length - 1]}` : ""})</span>` : "");
    }).join(", ");
};

const pagesHtml = pages => (pages ?? []).map(p => `<p class="line">${esc(plain(p))}</p>`).join("");

const choiceList = choices => (choices ?? []).length ? `<div class="choices">${choices.map(c =>
    `<div class="choice"><div><span class="badge${c.outcome === "Stop" ? "" : " class"}" style="--c:var(--good)">${esc(c.outcome === "Stop" ? "Stops" : "Carries on")}</span> <b>“${esc(plain(c.text))}”</b></div>${pagesHtml(c.pages)}</div>`).join("")}</div>` : "";

function rewardsHtml(r = {}) {
    const rows = [
        r.experience ? ["Experience", [].concat(r.experience).map(num).join(" + ")] : null,
        r.gold ? ["Gold", [].concat(r.gold).map(num).join(" + ")] : null,
        ...(r.legendMarks ?? []).map(t => ["Legend mark", esc(plain(t))]),
        ...Object.entries(r.items ?? {}).map(([k, n]) => ["Item", `${link("item", k)}${n > 1 ? ` × ${n}` : ""}`]),
        r.legendMark ? ["Legend mark", esc(plain(r.legendMark.text))] : null,
        (r.takeItems ?? []).length ? ["Takes back", r.takeItems.map(k => link("item", k)).join(", ")] : null,
        ...[/^(\w+):\((\d+),\s*(\d+)\)$/.exec(r.teleport ?? "")].filter(Boolean).map(m => ["Then taken to", mapLink(m[1], `(${m[2]}, ${m[3]})`)])
    ].filter(Boolean);
    return rows.length ? glance(rows) : `<div class="empty">No rewards yet</div>`;
}

/* ---------- pages ---------- */

const SECTIONS = {
    classes: { label: "Classes", blurb: "Base and advanced classes, with their skills, spells and gear", count: () => CLASS_TREE.flat(2).length },
    skills: { label: "Skills", blurb: "By class, with stats needed and trainers", count: () => Object.keys(G.skills).length },
    spells: { label: "Spells", blurb: "By class, with stats needed and trainers", count: () => Object.keys(G.spells).length },
    items: { label: "Items", blurb: "Gear and goods, where to buy them and what drops them", count: () => Object.keys(G.items).length },
    monsters: { label: "Monsters", blurb: "Stats, exp, drops and where they spawn", count: () => Object.keys(G.monsters).length },
    npcs: { label: "NPCs", blurb: "Where they stand, and what they sell and teach", count: () => Object.keys(G.npcs).length },
    quests: { label: "Quests", blurb: "Who gives them, every step, and the rewards", count: () => QUESTS.length }
};

function home() {
    const untaught = c => abilitiesOf(c).filter(a => !a.taughtBy.length).length;
    return `<div class="hero"><h1>Game data</h1><p>Look up classes, skills, spells, items, monsters and NPCs, and how they connect. Press <kbd>/</kbd> to search.</p></div>` +
        `<div class="grid sections">${Object.entries(SECTIONS).map(([k, s]) =>
            `<a class="tile" href="#${k}"><div class="n">${num(s.count())}</div><div class="t">${s.label}</div><div class="d">${s.blurb}</div></a>`).join("")}
            <a class="tile" href="index.html"><div class="n">${num(Object.keys(G.maps).length)}</div><div class="t">Maps</div><div class="d">Open the map viewer</div></a></div>` +
        `<h2 class="section" style="margin-top:34px">Classes</h2>` + classGrid(untaught);
}

function classGrid(untaught = c => abilitiesOf(c).filter(a => !a.taughtBy.length).length) {
    return `<div class="grid classes">${CLASS_TREE.map(([base, advanced]) => {
        const family = [base, ...advanced];
        const all = family.flatMap(abilitiesOf);
        const missing = family.reduce((n, c) => n + untaught(c), 0);
        return `<div class="tile class-card" style="--c:${classColour(base)}">
            <div class="name"><a href="#class/${base}">${title(base)}</a><span class="muted">${advanced.length ? plural(advanced.length, "advanced class", "advanced classes") : "Starting class"}</span></div>
            ${CLASS_INFO[base]?.summary ? `<p class="summary">${esc(CLASS_INFO[base].summary)}</p>` : ""}
            <div class="adv">${advanced.map(c => `<span class="adv-class">${classBadge(c)}${CLASS_INFO[c]?.summary ? `<span class="muted">${esc(CLASS_INFO[c].summary)}</span>` : ""}</span>`).join("") || `<span class="muted">Everyone starts here</span>`}</div>
            <div class="nums"><span><b>${all.filter(a => a.kind === "skill").length}</b> skills</span><span><b>${all.filter(a => a.kind === "spell").length}</b> spells</span>
                ${missing ? `<span class="warn"><b>${missing}</b> not taught</span>` : ""}</div>
        </div>`;
    }).join("")}</div>`;
}

//skills or spells: base class tabs, then the base class and its advanced classes
function abilityList(kind, path = "") {
    const all = kind === "skill" ? G.skills : G.spells;
    const [openBase, openClass] = path.toLowerCase().split("/");
    const list = Object.values(all);
    const placed = new Set(CLASS_TREE.flat(2));
    const others = [...new Set(list.map(a => a.class).filter(c => c && !placed.has(c)))].sort();
    const tree = [...CLASS_TREE, ...(others.length || list.some(a => !a.class) ? [["other", others]] : [])];
    const of = c => list.filter(a => (a.class || "") === (c === "none" ? "" : c));

    const label = kind === "skill" ? "Skills" : "Spells";
    return pageHead({ trail: [[label]], name: label, sub: "Pick a class, then the base class or one of its advanced classes" }) +
        panels(tree.map(([base, advanced]) => {
            const classes = base === "other" ? [...advanced, ...(list.some(a => !a.class) ? ["none"] : [])] : [base, ...advanced];
            return [title(base), classes.flatMap(of), () => panels(classes.map(c =>
                [c === "none" ? "No class" : title(c), of(c), abilityTable, classColour(c)]), "inner", Math.max(0, classes.indexOf(openClass))), classColour(base)];
        }), "outer", Math.max(0, tree.findIndex(([base]) => base === openBase)));
}

const LISTS = {
    quests: () => pageHead({ trail: [["Quests"]], name: "Quests" }) + table([
        { label: "Quest", value: q => q.title, html: q => link("quest", q.templateKey), cls: "name" },
        { label: "Level", value: q => q.requires?.minLevel ?? 0, html: q => q.requires?.minLevel ? `${lvl(q.requires.minLevel)}${q.requires.maxLevel ? ` <span class="muted">to ${q.requires.maxLevel}</span>` : "+"}` : `<span class="muted">Any</span>`, num: true },
        { label: "Classes", value: q => (q.requires?.classes ?? []).join(" "), html: q => (q.requires?.classes ?? []).map(c => classBadge(c.toLowerCase())).join(" ") || `<span class="muted">Anyone</span>` },
        { label: "NPCs", value: q => questNpcs(q).map(n => nameOf("npc", n) ?? n).join(" "), html: q => questNpcs(q).map(n => link("npc", n)).join(", ") || `<span class="muted">None found</span>` },
        { label: "Steps", value: q => q.scripted ? stageCount(q) : (q.steps ?? []).length, html: q => q.scripted
            ? `<span class="muted">${stageCount(q) ? plural(stageCount(q), "stage") : ""}</span>`
            : `<div class="chips">${(q.steps ?? []).map(st => `<span class="badge class" style="--c:${(STEP_TYPES[st.type] ?? {}).tone ?? "var(--other)"}">${esc(st.type)}</span>`).join("")}</div>` },
        { label: "Rewards", value: q => totalOf(q.rewards?.experience), html: q => rewardLine(q) },
        { label: "Written as", value: q => q.scripted ? "Script" : "Quest file", html: q => q.scripted ? `<span class="badge warn">Script</span>` : `<span class="badge">Quest file</span>` }
    ], QUESTS, {
        defaultSort: 1,
        rowHref: q => href("quest", q.templateKey),
        groups: { value: q => q.scripted ? "Scripts" : "Quest files", order: (a, b) => b[0].localeCompare(a[0]) },
        filters: [{ label: "Class", value: q => (q.requires?.classes ?? ["Anyone"])[0], show: title }]
    }),
    classes: () => pageHead({ trail: [["Classes"]], name: "Classes", sub: "Each base class and the advanced classes it leads to" }) +
        ((G.classInfo?.intro ?? []).length ? `<div class="card intro">${G.classInfo.intro.map(t => `<p>${esc(t)}</p>`).join("")}</div>` : "") +
        classGrid(),
    skills: path => abilityList("skill", path),
    spells: path => abilityList("spell", path),
    items: () => pageHead({ trail: [["Items"]], name: "Items" }) + table([
        nameCol("item"),
        levelCol,
        { label: "Class", value: i => i.class, html: i => i.class ? classBadge(i.class) : "" },
        { label: "Slot", value: i => words(i.slot || i.category) },
        { label: "Stats", value: i => Object.keys(i.modifiers).join(" "), html: i => modChips(i.modifiers) },
        { label: "Buy", value: i => i.buyCost ?? 0, html: i => num(i.buyCost), num: true },
        { label: "Found", value: i => i.soldBy.length + i.droppedBy.length,
          html: i => [i.soldBy.length ? "Shop" : "", i.droppedBy.length ? "Drop" : ""].filter(Boolean).map(t => `<span class="badge">${t}</span>`).join(" ") }
    ], Object.values(G.items), {
        defaultSort: 1,
        rowHref: i => href("item", i.key),
        groups: { value: i => words(i.slot || i.category) },
        filters: [{ label: "Class", value: i => i.class || "any", show: title }]
    }),
    monsters: () => pageHead({ trail: [["Monsters"]], name: "Monsters" }) + table([
        nameCol("monster"),
        { label: "Level", value: m => m.level, html: m => lvl(m.level), num: true },
        { label: "HP", value: m => m.stats.maximumHp ?? 0, html: m => num(m.stats.maximumHp), num: true },
        { label: "AC", value: m => m.stats.ac ?? 0, html: m => num(m.stats.ac), num: true },
        { label: "P.Atk", value: m => m.stats.physicalAttack ?? 0, html: m => num(m.stats.physicalAttack), num: true },
        { label: "Exp", value: m => m.exp ?? 0, html: m => num(m.exp), num: true },
        { label: "Spawns on", value: m => m.places.map(p => mapName(p.map)).join(", "),
          html: m => [...new Set(m.places.map(p => p.map))].map(id => mapLink(id)).join(", ") || `<span class="muted">Not placed</span>` }
    ], Object.values(G.monsters), {
        defaultSort: 1,
        rowHref: m => href("monster", m.key),
        groups: { value: m => m.folder.split("/")[0], show: v => v ? words(v) : "Other", order: (a, b) => a[0].localeCompare(b[0]) }
    }),
    npcs: () => pageHead({ trail: [["NPCs"]], name: "NPCs" }) + table([
        nameCol("npc"),
        { label: "Where", value: n => n.places.map(p => mapName(p.map)).join(", "),
          html: n => n.places.map(p => mapLink(p.map, p.at)).join("<br>") || `<span class="muted">Not placed</span>` },
        { label: "Sells", value: n => n.sells.length, html: n => n.sells.length || "", num: true },
        { label: "Buys", value: n => n.buys.length, html: n => n.buys.length || "", num: true },
        { label: "Teaches", value: n => n.teaches.length, html: n => n.teaches.length || "", num: true }
    ], Object.values(G.npcs), {
        rowHref: n => href("npc", n.key),
        groups: { value: n => n.folder, show: v => v ? words(v) : "Other", order: (a, b) => a[0].localeCompare(b[0]) }
    })
};

const DETAILS = {
    quest(key) {
        const q = G.quests[key];
        if (q.scripted) return scriptedQuest(q);
        const req = q.requires ?? {};
        const needs = (req.completedQuests ?? []).map(k => link("quest", k));
        const leadsTo = QUESTS.filter(o => (o.requires?.completedQuests ?? []).includes(key));
        return pageHead({
                trail: [["Quests", "#quests"], ...(q.folder ? [[words(q.folder)]] : [])],
                name: q.title,
                badges: [`<span class="badge">Level ${esc(levelRange(q))}</span>`, ...(req.classes ?? []).map(c => classBadge(c.toLowerCase())), `<span class="badge key">${esc(key)}</span>`]
            }) +
            `<div class="layout"><div>` +
            card("How it starts", `<div class="step-head"><span class="step-what">${q.start?.npc ? `Talk to ${link("npc", q.start.npc)}${placesOf(q.start.npc) ? `<span class="muted">, in</span> ${placesOf(q.start.npc)}` : ""}` : "No starting NPC"}</span>${q.start?.gold ? `<span class="badge warn">Costs ${num(q.start.gold)} gold</span>` : ""}</div>` +
                (q.start?.pages?.length || q.start?.choices?.length ? `<details style="margin-top:12px"><summary>Dialogue</summary>${pagesHtml(q.start.pages)}${choiceList(q.start.choices)}</details>` : "")) +
            `<h2 class="section">Steps <span class="count">${(q.steps ?? []).length}</span></h2><ol class="steps">${(q.steps ?? []).map(stepCard).join("")}</ol>` +
            ((q.notes ?? []).length ? card("Good to know", q.notes.map(n => `<div class="note">${esc(plain(n.text))}${
                n.npc || (n.items ?? []).length ? `<div class="step-extra">${[n.npc ? link("npc", n.npc) : "", ...(n.items ?? []).map(k => link("item", k))].filter(Boolean).join(" · ")}</div>` : ""}</div>`).join("")) : "") +
            (q.failure ? card("If you fail", glance([
                ["Try again after", q.failure.cooldownMinutes ? `${num(q.failure.cooldownMinutes / 60)} hours` : ""]
            ]) + (q.failure.text ? `<details style="margin-top:12px"><summary>What they say</summary>${pagesHtml([q.failure.text, q.failure.waitText, q.failure.stepWaitText].filter(Boolean))}</details>` : "")) : "") +
            `</div><aside>` +
            card("At a glance", glance([
                ["Level", esc(levelRange(q))],
                ["Classes", (req.classes ?? []).map(c => classBadge(c.toLowerCase())).join(" ") || "Anyone"],
                ["Needs first", needs.join(", ")],
                ["Starts with", q.start?.npc ? link("npc", q.start.npc) : ""],
                ["Steps", num((q.steps ?? []).length)],
                ["Time limit", (q.steps ?? []).some(st => st.timeLimitMinutes) ? "On some steps" : ""],
                ["Costs", q.start?.gold ? `${num(q.start.gold)} gold` : ""],
                ["Repeatable", q.repeatAfterMinutes ? `Every ${minutesText(q.repeatAfterMinutes)}` : ""]
            ])) +
            card("Rewards", rewardsHtml(q.rewards)) +
            (leadsTo.length ? card("Leads to", `<ul class="list-plain">${leadsTo.map(o => `<li>${link("quest", o.templateKey)}<span class="meta">Level ${levelRange(o)}</span></li>`).join("")}</ul>`) : "") +
            `</aside></div>`;
    },

    class(name) {
        const base = baseOf(name);
        const isBase = CLASS_TREE.some(([b]) => b === name);
        const family = CLASS_TREE.find(([b]) => b === base);
        const items = Object.values(G.items).filter(i => i.class === name);
        const skills = Object.values(G.skills).filter(a => a.class === name);
        const spells = Object.values(G.spells).filter(a => a.class === name);
        const related = isBase ? family?.[1] ?? [] : [base];
        return pageHead({
                trail: [["Classes", "#classes"], ...(isBase || base === "other" ? [] : [[title(base), `#class/${base}`]]), [title(name)]],
                name: title(name),
                badges: [classBadge(name).replace("<a ", "<span ").replace("</a>", "</span>")],
                sub: isBase ? (related.length ? `Advances to ${related.map(classBadge).join(" ")}` : "The class everyone starts as")
                    : base !== "other" ? `Advanced class of ${classBadge(base)}` : ""
            }) +
            classAbout(name) +
            panels([
                ["Skills", skills, abilityTable],
                ["Spells", spells, abilityTable],
                ["Items", items, list => table([
                    nameCol("item"), levelCol,
                    { label: "Slot", value: i => words(i.slot || i.category) },
                    { label: "Stats", value: i => "", html: i => modChips(i.modifiers) },
                    { label: "Buy", value: i => i.buyCost ?? 0, html: i => num(i.buyCost), num: true }
                ], list, { defaultSort: 1, rowHref: i => href("item", i.key), groups: { value: i => words(i.slot || i.category) } })]
            ].map(p => [...p, classColour(name)]), "outer");
    },

    item(key) {
        const i = G.items[key];
        const drops = [...i.droppedBy].sort((a, b) => b.chance - a.chance);
        const onlyOn = d => d.onlyOn?.length ? `only on ${d.onlyOn.map(id => mapLink(id)).join(", ")}` : "";
        return pageHead({
                trail: [["Items", "#items"], [words(i.slot || i.category) || "Item"]],
                name: i.name,
                badges: [i.level ? lvl(i.level) : "", i.class ? classBadge(i.class) : "", `<span class="badge key">${esc(i.key)}</span>`]
            }) +
            `<div class="layout"><div>` +
            (Object.keys(i.modifiers).length ? card("Stats", modChips(i.modifiers)) : "") +
            (i.description ? card("Description", `<div class="desc">${esc(i.description)}</div>`) : "") +
            card("Sold by", i.soldBy.length ? `<ul class="list-plain">${i.soldBy.map(n => `<li>${link("npc", n)}<span class="meta">${placesOf(n)}</span></li>`).join("")}</ul>` : `<div class="empty">No shop sells it</div>`, i.soldBy.length) +
            card("Dropped by", drops.length ? `<div class="scroll"><table><thead><tr><th>Monster</th><th class="num">Level</th><th class="num">Chance</th><th></th></tr></thead><tbody>${drops.map(d =>
                `<tr data-href="${href("monster", d.monster)}"><td class="name">${link("monster", d.monster)}</td><td class="num">${lvl(G.monsters[d.monster].level)}</td><td class="num">${pct(d.chance)}</td><td class="muted">${onlyOn(d)}</td></tr>`).join("")}</tbody></table></div>`
                : `<div class="empty">No monster drops it</div>`, drops.length) +
            (i.boughtBy.length ? card("Bought by", i.boughtBy.map(n => link("npc", n)).join(", "), i.boughtBy.length) : "") +
            questCard("items", key) +
            `</div><aside>` + card("At a glance", glance([
                ["Slot", esc(words(i.slot || i.category))], ["Level", num(i.level)], ["Circle", num(i.circle)], ["Class", i.class ? classBadge(i.class) : "Any"],
                ["Gender", esc(i.gender ?? "")], ["Buy", num(i.buyCost)], ["Sell", num(i.sellValue)], ["Weight", num(i.weight)],
                ["Durability", num(i.durability)], ["Stacks to", i.maxStacks > 1 ? num(i.maxStacks) : ""],
                ["Enchantable", i.enchantable ? "Yes" : ""], ["Dyeable", i.dyeable ? "Yes" : ""], ["Flags", esc(i.flags.map(words).join(", "))]
            ])) + `</aside></div>`;
    },

    monster(key) {
        const m = G.monsters[key];
        const s = m.stats;
        const onlyOn = d => d.onlyOn?.length ? `only on ${d.onlyOn.map(id => mapLink(id)).join(", ")}` : "";
        const area = m.folder.split("/")[0];
        return pageHead({
                trail: [["Monsters", "#monsters"], ...(area ? [[words(area)]] : [])],
                name: m.name,
                badges: [lvl(m.level), `<span class="badge key">${esc(m.key)}</span>`]
            }) +
            `<div class="layout"><div>` +
            card("Stats", statChips(Object.fromEntries(Object.entries(s).filter(([k]) => k !== "level")))) +
            card("Drops", m.drops.length ? `<div class="scroll"><table><thead><tr><th>Item</th><th class="num">Chance</th><th>Loot table</th><th></th></tr></thead><tbody>${[...m.drops].sort((a, b) => b.chance - a.chance).map(d =>
                `<tr${d.known ? ` data-href="${href("item", d.item)}"` : ""}><td class="name">${link("item", d.item)}</td><td class="num">${pct(d.chance)}</td><td class="muted">${esc(d.table)}</td><td class="muted">${onlyOn(d)}</td></tr>`).join("")}</tbody></table></div>`
                : `<div class="empty">Drops nothing</div>`, m.drops.length) +
            card("Spawns", m.places.length ? `<div class="scroll"><table><thead><tr><th>Map</th><th class="num">Up to</th><th class="num">Per spawn</th><th class="num">Every</th></tr></thead><tbody>${m.places.map(p =>
                `<tr data-href="${mapHref(p.map)}"><td class="name">${mapLink(p.map)}</td><td class="num">${num(p.max)}</td><td class="num">${num(p.perSpawn)}</td><td class="num">${p.everySecs ? `${num(p.everySecs)} s` : ""}</td></tr>`).join("")}</tbody></table></div>`
                : `<div class="empty">Not placed on any map yet</div>`, m.places.length) +
            card("Skills and spells", [...m.skills.map(k => link("skill", k)), ...m.spells.map(k => link("spell", k))].join(", ") || `<div class="empty">Only its basic attack</div>`) +
            questCard("monsters", key) +
            `</div><aside>` + card("At a glance", glance([
                ["Level", lvl(m.level)], ["HP", num(s.maximumHp)], ["AC", num(s.ac)], ["P.Atk", num(s.physicalAttack)], ["Exp", num(m.exp)],
                ["Gold", m.gold ? `${num(m.gold[0])} – ${num(m.gold[1])}` : ""], ["Aggro range", num(m.aggroRange)],
                ...Object.entries(m.timings).filter(([, v]) => v != null).map(([k, v]) => [words(k.replace(/IntervalMs$/, "")) + " every", `${num(v / 1000)} s`])
            ])) + `</aside></div>`;
    },

    skill(key) { return ability(G.skills[key]); },
    spell(key) { return ability(G.spells[key]); },

    npc(key) {
        const n = G.npcs[key];
        return pageHead({
                trail: [["NPCs", "#npcs"], ...(n.folder ? [[words(n.folder)]] : [])],
                name: n.name,
                badges: [`<span class="badge key">${esc(n.key)}</span>`]
            }) +
            card("Where", n.places.length ? `<ul class="list-plain">${n.places.map(p => `<li>${mapLink(p.map, p.at)}</li>`).join("")}</ul>` : `<div class="empty">Not placed on any map yet</div>`) +
            questCard("npcs", key) +
            (n.teaches.length ? card("Teaches", `<div class="scroll"><table><thead><tr><th>Name</th><th>Kind</th><th class="num">Level</th><th>Class</th></tr></thead><tbody>${n.teaches.map(t => {
                const a = (t.kind === "skill" ? G.skills : G.spells)[t.key];
                return `<tr${a ? ` data-href="${href(t.kind, t.key)}"` : ""}><td class="name">${link(t.kind, t.key)}</td><td>${title(t.kind)}</td><td class="num">${a ? lvl(a.level) : ""}</td><td>${a?.class ? classBadge(a.class) : ""}</td></tr>`;
            }).join("")}</tbody></table></div>`, n.teaches.length) : "") +
            (n.sells.length ? card("Sells", `<div class="scroll"><table><thead><tr><th>Item</th><th class="num">Level</th><th class="num">Price</th><th class="num">Stock</th></tr></thead><tbody>${n.sells.map(s => {
                const i = G.items[s.item];
                return `<tr${i ? ` data-href="${href("item", s.item)}"` : ""}><td class="name">${link("item", s.item)}</td><td class="num">${i ? lvl(i.level) : ""}</td><td class="num">${i ? num(i.buyCost) : ""}</td><td class="num">${num(s.stock)}</td></tr>`;
            }).join("")}</tbody></table></div>`, n.sells.length) : "") +
            (n.buys.length ? card("Buys", n.buys.map(b => link("item", b.item)).join(", "), n.buys.length) : "");
    }
};

function scriptedQuest(q) {
    const req = q.requires ?? {};
    const used = q.usedBy;
    const listOf = (kind, keys) => keys.length ? keys.map(k => kind === "map" ? mapLink(k) : link(kind, k)).join(", ") : "";
    return pageHead({
            trail: [["Quests", "#quests"], ["Scripts"]],
            name: q.title,
            badges: [`<span class="badge">Level ${esc(levelRange(q))}</span>`, ...(req.classes ?? []).map(c => classBadge(c.toLowerCase())), `<span class="badge warn">Script</span>`],
            sub: "This quest is written in code, so this page shows what could be read from it: its stages, rewards, checks, and what uses it."
        }) +
        `<div class="layout"><div>` +
        card("Who and where", glance([
            ["NPCs", listOf("npc", used.npcs)],
            ["Monsters", listOf("monster", used.monsters)],
            ["Items", listOf("item", used.items)],
            ["Map tiles", listOf("map", used.maps)]
        ]) || `<div class="empty">Nothing found using its scripts</div>`) +
        (q.stages.length ? `<h2 class="section">Stages <span class="count">${stageCount(q)}</span></h2>` + q.stages.map(g =>
            `${q.stages.length > 1 ? `<div class="muted" style="margin:0 0 8px">${esc(g.name)}</div>` : ""}<ol class="steps compact">${g.stages.map((st, i) =>
                `<li class="step" style="--c:var(--accent)"><div class="step-n">${i + 1}</div><div class="step-body card"><span class="step-what">${esc(st)}</span></div></li>`).join("")}</ol>`).join("")
            : card("Stages", `<div class="empty">No stages: it's done in one go</div>`)) +
        card("Also mentions", glance([
            ["Items", listOf("item", q.mentions.items.filter(k => !used.items.includes(k)))],
            ["Monsters", listOf("monster", q.mentions.monsters.filter(k => !used.monsters.includes(k)))],
            ["Maps", listOf("map", q.mentions.maps.filter(k => !used.maps.includes(k)))]
        ]) || `<div class="empty">Nothing else</div>`) +
        card("Source", `<ul class="list-plain">${q.source.map(f => `<li><code>${esc(f)}</code></li>`).join("")}</ul>`, q.source.length) +
        `</div><aside>` +
        card("At a glance", glance([
            ["Level", esc(levelRange(q))],
            ["Classes", (req.classes ?? []).map(c => classBadge(c.toLowerCase())).join(" ") || "Anyone"],
            ["Stages", num(stageCount(q))],
            ["Waits", esc(q.waits.join(", "))]
        ])) +
        card("Rewards", rewardsHtml(q.rewards)) +
        `</aside></div>`;
}

function ability(a) {
    const r = a.requirements;
    const base = baseOf(a.class);
    const isBase = CLASS_TREE.some(([b]) => b === a.class);
    const label = a.kind === "skill" ? "Skills" : "Spells";
    const list = a.kind === "skill" ? "skills" : "spells";
    return pageHead({
            trail: [[label, `#${list}`],
                ...(a.class && base !== "other" ? [[title(base), `#${list}/${base}`], ...(isBase ? [] : [[title(a.class), `#${list}/${base}/${a.class}`]])] : [])],
            name: a.name,
            badges: [lvl(a.level), a.class ? classBadge(a.class) : "", `<span class="badge">${title(a.kind)}</span>`, `<span class="badge key">${esc(a.key)}</span>`]
        }) +
        `<div class="layout"><div>` +
        (a.description ? card("Description", `<div class="desc">${esc(shortDescription(a))}</div>`) : "") +
        card("To learn it", glance([
            ["Level", lvl(a.level)], ["Gold", num(r.gold)],
            ["Items", r.items?.length ? r.items.map(x => `${link("item", x.itemTemplateKey ?? x.templateKey ?? x)}${x.amount ? ` × ${x.amount}` : ""}`).join(", ") : ""],
            ["Needs first", [...(r.skills ?? []).map(x => link("skill", x.templateKey ?? x)), ...(r.spells ?? []).map(x => link("spell", x.templateKey ?? x))].join(", ")]
        ]) + (r.stats ? `<div style="margin-top:14px">${statChips(r.stats)}</div>` : "")) +
        card("Taught by", a.taughtBy.length ? `<ul class="list-plain">${a.taughtBy.map(n => `<li>${link("npc", n)}<span class="meta">${placesOf(n)}</span></li>`).join("")}</ul>`
            : `<div class="empty"><span class="nobody">Nobody teaches this yet</span></div>`) +
        `<section class="card"><details><summary>Script settings</summary><pre class="raw">${esc(JSON.stringify(a.scripts, null, 2))}</pre></details></section>` +
        `</div><aside>` + card("At a glance", glance([
            ["Kind", title(a.kind)], ["Class", a.class ? classBadge(a.class) : "None"], ["Level", lvl(a.level)],
            ["Cooldown", a.cooldownMs ? `${num(a.cooldownMs / 1000)} s` : ""], ["Cast lines", num(a.castLines)],
            ["Target", esc(words(a.spellType ?? ""))], ["Category", esc(words(a.category ?? ""))],
            ["Levels up", a.levelsUp ? "Yes" : ""], ["Assail", a.isAssail ? "Yes" : ""]
        ])) + `</aside></div>`;
}

/* ---------- search ---------- */

//everything searchable, each with where it goes and a short note
const INDEX = [
    ...allClasses().map(c => ({ group: "Classes", name: title(c), key: c, to: `#class/${c}`, meta: baseOf(c) === c ? "Base class" : `${title(baseOf(c))} class` })),
    ...Object.values(G.skills).map(a => ({ group: "Skills", name: a.name, key: a.key, to: href("skill", a.key), meta: [a.class && title(a.class), a.level && `level ${a.level}`].filter(Boolean).join(" · ") })),
    ...Object.values(G.spells).map(a => ({ group: "Spells", name: a.name, key: a.key, to: href("spell", a.key), meta: [a.class && title(a.class), a.level && `level ${a.level}`].filter(Boolean).join(" · ") })),
    ...Object.values(G.items).map(i => ({ group: "Items", name: i.name, key: i.key, to: href("item", i.key), meta: [words(i.slot || i.category), i.level && `level ${i.level}`].filter(Boolean).join(" · ") })),
    ...Object.values(G.monsters).map(m => ({ group: "Monsters", name: m.name, key: m.key, to: href("monster", m.key), meta: `level ${m.level}` })),
    ...Object.values(G.npcs).map(n => ({ group: "NPCs", name: n.name, key: n.key, to: href("npc", n.key), meta: n.places[0] ? mapName(n.places[0].map) : "" })),
    ...QUESTS.map(q => ({ group: "Quests", name: q.title, key: q.templateKey, to: href("quest", q.templateKey), meta: `Level ${levelRange(q)}` })),
    ...Object.values(G.maps).map(m => ({ group: "Maps", name: m.name, key: m.id, to: mapHref(m.id), meta: "Map" }))
];

//best matches first: name starts with the text, then a word in the name does, then it appears anywhere
function find(text) {
    const q = text.trim().toLowerCase();
    if (!q) return [];
    const score = x => {
        const n = x.name.toLowerCase();
        return n === q ? 0 : n.startsWith(q) ? 1 : n.split(/[\s'-]+/).some(w => w.startsWith(q)) ? 2 : n.includes(q) || x.key.toLowerCase().includes(q) ? 3 : 9;
    };
    return INDEX.map(x => [score(x), x]).filter(([s]) => s < 9).sort((a, b) => a[0] - b[0] || a[1].name.localeCompare(b[1].name)).map(([, x]) => x);
}

const resultRows = list => list.map(x => `<a href="${x.to}"><span>${esc(x.name)}</span><span class="meta">${esc(x.meta)}</span></a>`).join("");

function searchPage(text) {
    const found = find(text);
    const groups = [...new Set(INDEX.map(x => x.group))].map(g => [g, found.filter(x => x.group === g)]).filter(([, l]) => l.length);
    return pageHead({ trail: [["Search"]], name: `“${text}”`, sub: found.length ? plural(found.length, "result") : "" }) +
        (groups.map(([g, l]) => card(g, `<div id="suggestions" style="position:static;width:auto;box-shadow:none;border:0;padding:0;max-height:none">${resultRows(l)}</div>`, l.length)).join("")
            || `<div class="card empty">Nothing matches. Try part of a name, such as “bat” or “ioc”.</div>`);
}

let picked = -1;

function showSuggestions() {
    const text = search.value;
    const found = find(text);
    picked = -1;

    if (!text.trim()) {
        suggestions.hidden = true;
        return;
    }

    const top = found.slice(0, 9);
    const groups = [...new Set(top.map(x => x.group))];
    suggestions.innerHTML = (top.length
            ? groups.map(g => `<div class="group">${g}</div>` + resultRows(top.filter(x => x.group === g))).join("")
            : `<div class="none">Nothing matches</div>`) +
        (found.length > top.length ? `<a class="all" href="#search/${encodeURIComponent(text.trim())}">See all ${plural(found.length, "result")}</a>` : "");
    suggestions.hidden = false;
}

search.addEventListener("input", showSuggestions);
search.addEventListener("focus", showSuggestions);
search.addEventListener("keydown", e => {
    const options = [...suggestions.querySelectorAll("a")];
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
        e.preventDefault();
        picked = (picked + (e.key === "ArrowDown" ? 1 : -1) + options.length) % options.length;
        options.forEach((o, i) => o.classList.toggle("on", i === picked));
    } else if (e.key === "Enter") {
        const choice = options[picked] ?? (search.value.trim() ? null : undefined);
        if (choice) location.href = choice.href;
        else if (search.value.trim()) location.hash = `search/${encodeURIComponent(search.value.trim())}`;
        suggestions.hidden = true;
        search.blur();
    } else if (e.key === "Escape") {
        search.value = "";
        suggestions.hidden = true;
        search.blur();
    }
});
document.addEventListener("click", e => {
    if (!e.target.closest("#finder")) suggestions.hidden = true;
    if (e.target.closest("#suggestions a")) {
        suggestions.hidden = true;
        search.blur();
    }
});
document.addEventListener("keydown", e => {
    if (e.key === "/" && !e.target.closest("input, select, textarea")) {
        e.preventDefault();
        search.focus();
        search.select();
    }
});

//rows inside detail pages open their page too
main.addEventListener("click", e => {
    const row = e.target.closest("tr[data-href]");
    if (row && !e.target.closest("a") && !row.closest("table[id]")) location.href = row.dataset.href;
});

/* ---------- routing ---------- */

function route() {
    const [kind, ...rest] = decodeURIComponent(location.hash.slice(1)).split("/");
    const key = KINDS[kind] ? keyOf(kind, rest.join("/")) : rest.join("/");
    const section = { class: "classes", item: "items", monster: "monsters", skill: "skills", spell: "spells", npc: "npcs", quest: "quests" }[kind] ?? kind;

    document.querySelectorAll("#sections a").forEach(a => a.classList.toggle("active", a.dataset.section === section));

    const exists = kind === "class" ? allClasses().includes(key) : !!thingOf(kind, key);
    main.innerHTML = DETAILS[kind] && exists ? DETAILS[kind](key)
        : LISTS[kind] ? LISTS[kind](key)
        : kind === "search" && key ? searchPage(key)
        : home();

    document.title = (main.querySelector("h1")?.textContent ?? "Game data") + (kind ? " · Game data" : "");
    window.scrollTo(0, 0);
}

document.getElementById("sections").innerHTML = Object.entries(SECTIONS)
    .map(([k, s]) => `<a href="#${k}" data-section="${k}">${s.label}</a>`).join("") + `<a href="index.html">Maps</a>`;

window.addEventListener("hashchange", route);
route();
