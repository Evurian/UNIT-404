"""UNIT-404 historical landmarks (ODD integrante-4-arte-hud S9, T11): one large backdrop monument per culture.
blender -b --python landmarks.py -- --culture egipto --out Assets/Integrante4/Art/Egipto --blend-dir "Assets/Integrante4/Art/BlenderSource~"

  mesopotamia: Ishtar Gate (glazed blue towers with bull and dragon reliefs)
  egipto:      the Great Sphinx, facing the map
  grecia:      the Parthenon on its acropolis
  china:       Terracotta Army pit

Each is ONE object `<culture>_landmark`, base-centred, facing -Y in Blender (= -Z in Unity, towards the 2.5D camera and
the path). Albedo only (`<culture>_landmark_albedo.png`): it is seen far away through the day haze. It is pure set dressing:
LevelSceneBuilder.Landmark places it behind the far layer, without colliders (S4)."""
import bpy, sys, os, math, random

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kits  # noqa: E402
from kits import box, cone, join, rocky, day_material, DAY  # noqa: E402
from elements import flat, cyl, prism  # noqa: E402

# Unity size (width x, height y, depth z) in metres: keep in sync with LevelSceneBuilder.LandmarkSizes.
NOMINAL = {
    "mesopotamia": (58.0, 20.8, 9.6),
    "egipto": (22.0, 15.9, 43.5),
    "grecia": (57.0, 30.3, 58.0),
    "china": (52.0, 13.5, 34.0),
}


def mats(culture):
    M = {
        "stone": day_material(culture + "_lm_stone", DAY[culture]["stone"]),
        "trim": day_material(culture + "_lm_trim", DAY[culture]["trim"]),
        "gold": flat(culture + "_lm_gold", "#D9A72E", 0.45),
        "dark": flat(culture + "_lm_dark", "#241B14", 0.9),
        "rock": flat(culture + "_lm_rock", "#9A8F7A", 0.95),
        "earth": flat(culture + "_lm_earth", "#8A6A44", 0.95),
        "earth2": flat(culture + "_lm_earth2", "#6E5236", 0.95),
        "clay": flat(culture + "_lm_clay", "#B87A50", 0.85),
        "armor": flat(culture + "_lm_armor", "#9A5E3C", 0.85),
        "white": flat(culture + "_lm_white", "#EDE6D4", 0.8),
        "teal": flat(culture + "_lm_teal", "#2E9C8F", 0.6),
        "grass": flat(culture + "_lm_grass", "#6E8C4E", 0.95),
        "lime": flat(culture + "_lm_lime", "#D8BC86", 0.92),   # weathered limestone: smooth, no brick courses
        "lime2": flat(culture + "_lm_lime2", "#C4A674", 0.92),
    }
    return M


# ---------------- Mesopotamia: Ishtar Gate ----------------
def ishtar(M):
    P = []
    P.append(box(M["stone"], 44, 9.6, 1.0, 0, 0, 0))                       # podium
    for sx in (-1, 1):
        x = sx * 12.5
        P.append(box(M["trim"], 10, 8, 17.5, x, 0, 1.0))                   # glazed tower
        P.append(box(M["gold"], 10.3, 8.3, 0.5, x, 0, 8.0))                # gold bands
        P.append(box(M["gold"], 10.3, 8.3, 0.5, x, 0, 14.0))
        P.append(box(M["stone"], 10.6, 8.6, 1.0, x, 0, 18.5))              # cornice
        for k in range(5):                                                  # crenels
            P.append(box(M["trim"], 1.2, 1.4, 1.3, x - 4 + k * 2.0, -3.4, 19.5))
        for r in range(3):                                                  # animal reliefs: bulls and dragons in rows
            for k in range(3):
                z = 2.6 + r * 5.4
                m = M["white"] if (r + k) % 2 == 0 else M["gold"]
                P.append(box(m, 2.2, 0.35, 1.2, x - 3 + k * 3.0, -4.15, z))
                P.append(box(m, 0.5, 0.35, 0.9, x - 3 + k * 3.0 + 0.9, -4.15, z + 1.2))  # neck / head
        P.append(box(M["stone"], 9.0, 6.5, 9.0, sx * 24.5, 0, 1.0))        # flanking city wall
        for k in range(4):
            P.append(box(M["stone"], 1.5, 1.2, 1.0, sx * 24.5 - 3.0 + k * 2.0, -2.4, 10.0))
    P.append(box(M["trim"], 15.0, 8, 4.2, 0, 0, 13.3))                     # lintel over the passage
    P.append(box(M["gold"], 15.2, 8.2, 0.4, 0, 0, 13.3))
    P.append(box(M["stone"], 15.4, 8.4, 0.8, 0, 0, 17.5))
    for k in range(6):
        P.append(box(M["trim"], 1.2, 1.4, 1.1, -6.0 + k * 2.4, -3.4, 18.3))
    for k in range(5):
        P.append(box(M["white"], 2.0, 0.35, 1.1, -4.8 + k * 2.4, -4.15, 14.2))
    P.append(box(M["dark"], 9.0, 0.5, 11.0, 0, 3.6, 1.0))                  # shadowed passage behind
    return P


# ---------------- Egipto: Great Sphinx ----------------
def sphinx(M):
    P = []
    P.append(box(M["rock"], 22, 40, 1.4, 0, 0, 0))                          # bedrock enclosure floor
    P.append(box(M["earth"], 3.0, 40, 3.0, -9.5, 0, 1.4))                   # carved side walls of the pit
    P.append(box(M["earth"], 3.0, 40, 3.0, 9.5, 0, 1.4))
    P.append(box(M["lime"], 8.4, 21, 6.2, 0, 7.5, 1.4))                    # body
    P.append(box(M["lime"], 8.8, 9.0, 7.6, 0, 13.0, 1.4))                  # haunches
    P.append(box(M["lime"], 2.0, 6.0, 2.6, 0, 20.5, 1.4))                  # tail
    for sx in (-1, 1):
        P.append(box(M["lime"], 2.4, 15.0, 3.0, sx * 2.8, -9.5, 1.4))      # forelegs, stretched towards the map
        P.append(box(M["lime"], 3.0, 3.4, 2.0, sx * 2.8, -17.5, 1.4))      # paws
        for k in range(3):
            P.append(box(M["rock"], 0.5, 0.4, 1.2, sx * 2.8 - 0.9 + k * 0.9, -19.3, 1.4))
    P.append(box(M["lime"], 6.2, 6.0, 9.0, 0, -3.0, 1.4))                  # chest and neck
    P.append(box(M["lime"], 5.0, 5.0, 5.6, 0, -4.2, 8.6))                  # head
    P.append(box(M["trim"], 9.0, 6.2, 1.6, 0, -3.6, 13.4))                  # nemes crown
    for sx in (-1, 1):
        P.append(box(M["trim"], 1.9, 5.0, 8.0, sx * 3.5, -3.0, 6.0))        # lappets framing the face
        P.append(box(M["teal"], 1.95, 5.1, 0.7, sx * 3.5, -3.0, 9.6))       # painted stripes
        P.append(box(M["teal"], 1.95, 5.1, 0.7, sx * 3.5, -3.0, 7.6))
        P.append(box(M["dark"], 0.9, 0.3, 0.45, sx * 1.35, -6.75, 11.3))    # eyes
    P.append(box(M["dark"], 0.8, 0.5, 1.1, 0, -6.8, 9.8))                   # nose shadow
    P.append(box(M["dark"], 2.2, 0.3, 0.3, 0, -6.75, 9.0))                  # mouth
    P.append(box(M["trim"], 1.4, 1.4, 2.8, 0, -6.2, 5.9))                   # ceremonial beard
    P.append(cone(M["gold"], 0.4, 0.05, 1.3, 6, 0, -6.4, 14.6))             # uraeus
    return P


# ---------------- Grecia: Parthenon on the acropolis ----------------
def parthenon(M):
    P = []
    hill = cone(M["rock"], 29, 21, 12.0, 14, 0, 0, 0)
    rocky(hill, 1.4, 4)
    P.append(hill)
    P.append(box(M["rock"], 44, 26, 0.6, 0, 0, 11.7))                       # levelled platform
    z0 = 12.3
    for i in range(3):                                                      # stylobate steps
        P.append(box(M["stone"], 42 - i * 1.6, 21 - i * 1.0, 0.5, 0, 0, z0 + i * 0.5))
    z1 = z0 + 1.5
    P.append(box(M["stone"], 26, 11.5, 9.6, 0, 0, z1))                      # cella
    h = 9.4
    for row, y in enumerate((-8.2, 8.2)):                                   # front and rear colonnades: 8 columns
        for i in range(8):
            P.append(cone(M["stone"], 0.95, 0.8, h, 14, -17.5 + i * 5.0, y, z1))
    for i in range(1, 6):                                                   # flank colonnades
        for sx in (-1, 1):
            P.append(cone(M["stone"], 0.95, 0.8, h, 14, sx * 17.5, -8.2 + i * 16.4 / 6, z1))
    P.append(box(M["stone"], 40.4, 19.6, 1.6, 0, 0, z1 + h))                # architrave + frieze
    P.append(box(M["trim"], 40.8, 20.0, 0.5, 0, 0, z1 + h + 1.6))           # terracotta cornice
    P.append(prism(M["stone"], 40.0, 4.4, 19.6, z1 + h + 2.1))              # pediment (long axis along Y)
    P[-1].rotation_euler = (0, 0, 0)
    P.append(prism(M["trim"], 40.6, 0.5, 20.0, z1 + h + 2.1 + 4.3))         # roof cap
    for i in range(10):                                                     # fallen drums and blocks around the ruin
        P.append(cyl(M["stone"], 0.9, 1.1, 10, -26 + i * 5.8, -11.5 - (i % 3), z0 - 0.2 + 0.55))
    return P


# ---------------- China: Terracotta Army pit ----------------
def soldier(M, x, y, H=6.5):
    """Terracotta warrior of height H: legs, armoured torso, shoulder pads, hanging arms, head with topknot."""
    P = []
    for sx in (-1, 1):
        P.append(box(M["clay"], 0.1 * H, 0.1 * H, 0.45 * H, x + sx * 0.065 * H, y, 0))
        P.append(box(M["clay"], 0.055 * H, 0.07 * H, 0.31 * H, x + sx * 0.155 * H, y - 0.01 * H, 0.2 * H))        # arm
    P.append(box(M["armor"], 0.26 * H, 0.15 * H, 0.33 * H, x, y, 0.45 * H))                                   # torso
    P.append(box(M["clay"], 0.36 * H, 0.17 * H, 0.05 * H, x, y, 0.72 * H))                                    # shoulders
    P.append(cone(M["clay"], 0.065 * H, 0.055 * H, 0.14 * H, 8, x, y, 0.77 * H))                               # head
    P.append(box(M["dark"], 0.04 * H, 0.04 * H, 0.04 * H, x, y - 0.02 * H, 0.91 * H))                         # topknot
    return P


MOUND = 12.0  # China: the pit sits on a plateau this high (below z = 0), so it clears the mid hills in front of it


def terracotta(M):
    P = []
    mound = cone(M["grass"], 36, 29, MOUND, 16, 0, 0, -MOUND)
    rocky(mound, 0.9, 4)
    P.append(mound)
    P.append(box(M["earth2"], 52, 34, 0.5, 0, 0, 0))                        # excavated floor
    for sx in (-1, 1):                                                      # raised excavation berms
        P.append(box(M["earth"], 3.0, 34, 4.0, sx * 24.5, 0, 0.5))
    P.append(box(M["earth"], 52, 3.0, 4.0, 0, 15.5, 0.5))
    P.append(box(M["earth"], 52, 2.2, 1.6, 0, -15.9, 0.5))                  # low front lip so the army shows
    for c in range(8):                                                      # earthen partition walls between corridors
        x = -21.5 + c * 6.15
        P.append(box(M["earth"], 0.9, 26, 2.4, x + 3.0, 1.0, 0.5))
    rnd = random.Random(9)
    for c in range(7):
        for r in range(6):
            x = -18.4 + c * 6.15 + rnd.uniform(-0.15, 0.15)
            y = -11.0 + r * 4.4
            P += soldier(M, x, y, 6.5)
    for k in range(3):                                                      # command banners on the berm
        P.append(box(M["dark"], 0.3, 0.3, 9.0, -14 + k * 14, 15.5, 4.5))
        P.append(box(M["armor"], 2.6, 0.12, 1.8, -14 + k * 14 + 1.4, 15.5, 11.0))
    return P


BUILDERS = {"mesopotamia": ishtar, "egipto": sphinx, "grecia": parthenon, "china": terracotta}


def build(culture, out, blend_dir, bake=True, size=kits.BAKE_SIZE):
    kits.clear()
    os.makedirs(out, exist_ok=True)
    M = mats(culture)
    o = join(BUILDERS[culture](M), culture + "_landmark", bevel=0)
    if bake:
        kits.bake_maps(o, out, size, kinds=("albedo",))
    kits.export_fbx(o, out)
    if blend_dir:
        os.makedirs(blend_dir, exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, culture + "_landmark.blend"))
    d = o.dimensions
    return o.name, tuple(round(v, 1) for v in d)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    culture = a[a.index("--culture") + 1]
    out = a[a.index("--out") + 1]
    blend_dir = a[a.index("--blend-dir") + 1] if "--blend-dir" in a else ""
    size = int(a[a.index("--size") + 1]) if "--size" in a else kits.BAKE_SIZE
    print("LANDMARK_OK", build(culture, out, blend_dir, bake="--no-bake" not in a, size=size))
