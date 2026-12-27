"""Applies the shop changes of the 1.4.5+ changelogs to the shops exported from tModLoader (1.4.4.9)."""
import json
from pathlib import Path

ROOT = Path(__file__).parent
rows = json.loads((ROOT / "shops-1.4.4.json").read_text(encoding="utf8"))
PRICES = {"Katana": "5g", "Revolver": "15g", "LicenseBat": None, "BambooLeaf": "75g", "BlandWhip": "5g", "BirdieRattle": "50g"}
out = []
for npc, item, stage, price, details in rows:
    if npc == "SkeletonMerchant" and item == "FormatC":
        continue                                      # crafted since 1.4.5.7
    if npc == "Dryad" and "PlanterBox" in item:
        stage, details = 2, ""                        # no boss requirements any more
    if npc == "GoblinTinkerer" and item == "RubblemakerSmall":
        stage, details = 0, ""
    price = PRICES.get(item) or price
    out.append([npc, item, stage, price, details])
(ROOT.parent / "Vanilla" / "Data" / "shops.json").write_text(json.dumps(out, ensure_ascii=False, separators=(",", ":")), encoding="utf8")
print(len(rows), len(out), [r for r in out if "Planter" in r[1] or "Rubble" in r[1]][:12], [r for r in rows if r[1] in PRICES], [r for r in rows if "ormat" in r[1]])
