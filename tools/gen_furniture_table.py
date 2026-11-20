# Builds the furniture markdown table for docs/ASSETS.md from Blender measurements.
# Input TSV (from tools/blender_inspect.py run on the furniture-kit GLB copies): name, x, y, z, tris
# (Blender axes: x width, y depth, z height, metres of the GLB = FBX units / 10).
# Usage: python3 -E -P tools/gen_furniture_table.py <furn.tsv> <kept-models-dir>
import sys, os, re

tsv, kept = sys.argv[1], sys.argv[2]
keep = {os.path.splitext(f)[0] for f in os.listdir(kept) if f.endswith(".fbx")}
SCALE = 2.0  # Kenney furniture kit is half real size (doorway 1.01 tall -> 2.02 m)

rules = [  # (regex on file name, category)
    (r"^(rug)", "rugs"),
    (r"^(bed|cabinetBed)", "beds"),
    (r"^(lounge|chair|bench|stool)", "seating"),
    (r"^(table|desk|sideTable)", "tables"),
    (r"^(kitchen|hood|toaster)", "kitchen"),
    (r"^(bathroom|bathtub|shower|toilet|washer|dryer)", "bathroom"),
    (r"^(bookcase|cabinetTelevision|coatRack|cardboard|trashcan)", "storage"),
    (r"^(television|computer|laptop|radio|speaker)", "electronics"),
    (r"^(lamp|ceilingFan)", "lighting"),
    (r"^(plant|potted)", "plants"),
    (r"^(doorway)", "structure (optional door frame)"),
    (r".*", "decor"),
]
pretty_over = {
    "bear": "Teddy bear", "books": "Stack of books", "cabinetBed": "Bedside cabinet",
    "cabinetBedDrawer": "Bedside drawers", "cabinetBedDrawerTable": "Bedside table with drawer",
    "kitchenFridge": "Fridge", "kitchenFridgeLarge": "Large fridge", "kitchenFridgeSmall": "Small fridge",
    "kitchenFridgeBuiltIn": "Built-in fridge", "kitchenStove": "Gas cooker", "kitchenStoveElectric": "Electric cooker",
    "loungeChair": "Armchair", "loungeChairRelax": "Recliner", "loungeSofa": "Sofa", "loungeSofaLong": "Long sofa",
    "loungeSofaCorner": "Corner sofa", "loungeSofaOttoman": "Ottoman", "loungeDesignSofa": "Design sofa",
    "loungeDesignSofaCorner": "Design corner sofa", "loungeDesignChair": "Design armchair",
    "televisionModern": "Flat-screen TV", "televisionVintage": "Retro TV", "televisionAntenna": "TV antenna",
    "washerDryerStacked": "Washer-dryer stack", "pottedPlant": "Potted plant",
}


def pretty(n):
    if n in pretty_over:
        return pretty_over[n]
    w = re.sub(r"([a-z])([A-Z0-9])", r"\1 \2", n).lower()
    return w[0].upper() + w[1:]


rows = []
for line in open(tsv):
    n, x, y, z, _ = line.rstrip("\n").split("\t")
    if n not in keep:
        continue
    cat = next(c for r, c in rules if re.match(r, n))
    rows.append((cat, n, pretty(n), float(x) * SCALE, float(y) * SCALE, float(z) * SCALE))
missing = keep - {r[1] for r in rows}
print("| Model file (Models/) | Suggested catalogue name | Category | Real size W x D x H (m) |")
print("|---|---|---|---|")
for cat, n, p, x, y, z in sorted(rows):
    print("| `%s.fbx` | %s | %s | %.2f x %.2f x %.2f |" % (n, p, cat, x, y, z))
if missing:
    print("\nUnmeasured: " + ", ".join(sorted(missing)))
