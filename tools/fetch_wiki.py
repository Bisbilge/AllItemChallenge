"""Downloads the structured (Cargo) tables of terraria.wiki.gg into tools/wiki-cache.

Wiki content is CC BY-NC-SA 4.0: https://terraria.wiki.gg
"""
import json, time, urllib.parse, urllib.request
from pathlib import Path

API = "https://terraria.wiki.gg/api.php"
OUT = Path(__file__).parent / "wiki-cache"
TABLES = {
    "items": ("Items", "itemid,name,internalname,hardmode,type,listcat,tag,unobtainable", ""),
    "npcs": ("NPCs", "npcid,nameraw,type,environment,hardmode", ""),
    "drops": ("Drops", "nameraw,id,name,item,quantity,rate,custom,isfromnpc,normal,expert,master", ""),
}

def fetch(table, fields, where):
    rows, offset = [], 0
    while True:
        q = {"action": "cargoquery", "format": "json", "tables": table, "fields": fields,
             "limit": 500, "offset": offset, "order_by": "_ID"}
        if where:
            q["where"] = where
        req = urllib.request.Request(API + "?" + urllib.parse.urlencode(q),
                                     headers={"User-Agent": "AllItemsChallengeMod/0.1"})
        data = json.load(urllib.request.urlopen(req, timeout=60))
        if "error" in data:
            raise SystemExit(data["error"])
        page = [r["title"] for r in data["cargoquery"]]
        rows += page
        if len(page) < 500:
            return rows
        offset += 500
        time.sleep(1)

if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for name, spec in TABLES.items():
        rows = fetch(*spec)
        (OUT / f"{name}.json").write_text(json.dumps(rows, ensure_ascii=False, indent=0), encoding="utf8")
        print(name, len(rows))
