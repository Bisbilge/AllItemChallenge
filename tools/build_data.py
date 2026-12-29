"""Turns tools/wiki-cache into the compact wiki data used by the mod.

The wiki describes the newest Terraria (1.4.5+), while tModLoader is still on 1.4.4.9, so two files are written:
  AllItemsChallenge/Data/wiki.json   for tModLoader, with the differences below undone
  Vanilla/Data/wiki.json            for Terraria 1.4.5+, including containers (bags, crates) that game does not expose
"""
import html, json, re
from pathlib import Path

ROOT = Path(__file__).parent
load = lambda n: json.loads((ROOT / "wiki-cache" / f"{n}.json").read_text(encoding="utf8"))

# Containers tModLoader already describes through its drop database.
IN_GAME = re.compile(r"Crate$|^Treasure Bag|Lock Box$|^(Goodie Bag|Present|Herb Bag|Oyster|Can Of Worms|Geode|Pigronata|Huge Dragon Egg)$")

# What 1.4.5 changed, checked against the 1.4.4.9 code and the chests of generated 1.4.4.9 worlds (LootDump in Dump.cs).
NOT_IN_144 = {
    ("Frozen Chest", "DeerThing"),          # replaced Suspicious Looking Eye there in 1.4.5
}
NOT_QUEST_REWARDS = {"CoralstoneBlock"}     # in neither version's Angler code
# Special seeds that already existed in 1.4.4; the others are the secret seeds of 1.4.5.
SEEDS_144 = {"Remix"}
# 1.4.5 rolls these before everything else when a tree is shaken, which lowers all other rates a little.
SHAKEN_FIRST = {"AcornSlingshot": 0.01, "AxeFairyPetItem": 0.001}


def clean(text):
    text = re.sub(r"<br ?/?>", " / ", text or "")
    text = html.unescape(re.sub(r"<[^>]+>", "", text))
    text = re.sub(r"\[\[(?:[^\]|]*\|)?([^\]]*)\]\]", r"\1", text)      # [[page|shown]] -> shown
    text = re.sub(r"\s*/\s*\(", " (", text.replace("%(", "% (")).replace("\u2013", "-")
    return re.sub(r"\s+", " ", text).strip()


def seed_of(rate):
    """The special world a loot row is limited to, or None."""
    m = re.search(r"In (.*?) worlds", rate)
    return m[1] if m and m[1] != "regular" else None


items, by_name, paintings = {}, {}, {}
for r in load("items"):
    key = r["internalname"]
    if not key or key == "None":              # the rows of whole armor sets have no item behind them
        continue
    by_name.setdefault(r["name"], key)
    if r["type"] == "furniture": paintings[r["name"]] = key
    tags = sorted({t.lower() for t in (r["tag"] or "").split("^") if t})
    if key in NOT_QUEST_REWARDS and "quest rewards" in tags: tags.remove("quest rewards")
    e = {}
    if r["hardmode"]: e["h"] = 1
    if r["unobtainable"] or "unobtainable" in tags: e["u"] = 1
    if tags: e["t"] = tags
    if e: items[key] = e

npcs = {}
for r in load("npcs"):
    if r["npcid"]:
        npcs[r["npcid"]] = {"h": 1 if r["hardmode"] else 0, "e": r["environment"] or ""}


def items_named(name):
    """Internal names behind a wiki name, which can also be a whole costume ("Cat set")."""
    if name.endswith(" (painting)"):
        return [paintings[name[:-11]]]
    name = name.removesuffix(" (item)")
    if name in by_name:
        return [by_name[name]]
    if name.endswith(" set"):
        return [key for shown, key in by_name.items() if shown.startswith(name[:-3]) and "bag loot" in items.get(key, {}).get("t", [])]
    return [key for shown, key in by_name.items() if shown.lower() == name.lower()]


def loot_for(v144):
    rows = []
    shaken = {}
    for r in load("drops"):
        name = r["nameraw"]
        if r["isfromnpc"] == "1" or v144 and IN_GAME.search(name) or not items_named(r["item"]):
            continue
        rate = clean(r["rate"])
        seed = seed_of(rate)
        for item in items_named(r["item"]):
            if v144:
                if (name, item) in NOT_IN_144 or seed and seed not in SEEDS_144:
                    continue
                if name.startswith("Shaking "):
                    if item in SHAKEN_FIRST:
                        shaken[name] = shaken.get(name, 1) * (1 - SHAKEN_FIRST[item])
                        continue
                    if name in shaken:
                        rate = re.sub(r"^[\d.]+", lambda m: f"{float(m[0]) / shaken[name]:.4f}".rstrip("0").rstrip("."), rate)
            row = [name, item, clean(r["quantity"]), rate] + ([1] if seed else [])
            if row not in rows: rows.append(row)
    return rows


def container_items(loot):
    """Item that has to be opened, for containers that are items themselves."""
    return {row[0]: by_name[row[0]] for row in loot if row[0] in by_name and IN_GAME.search(row[0])}


for folder, v144 in (("AllItemsChallenge", True), ("Vanilla", False)):
    out = ROOT.parent / folder / "Data" / "wiki.json"
    out.parent.mkdir(parents=True, exist_ok=True)
    loot = loot_for(v144)
    data = {"items": items, "npcs": npcs, "loot": loot}
    if not v144: data["containers"] = container_items(loot)
    out.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")), encoding="utf8")
    print(folder, len(items), len(npcs), len(loot), len(data.get("containers", {})), out.stat().st_size)
