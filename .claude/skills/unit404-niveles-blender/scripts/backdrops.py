"""UNIT-404 level backdrops (ODD S17, T19): three depth layers per culture, replacing the grey Fondo_* boxes.
blender -b --python backdrops.py -- --culture egipto --out Assets/Integrante4/Art/Egipto --blend-dir "Assets/Integrante4/Art/BlenderSource~"

Each layer is a 60 m strip along X (Blender X = Unity X), base-centred, its front edge at Y = 0 and its scenery behind
(+Y in Blender = away from the 2.5D camera). Unity tiles the strips along the level at three depths and scales the far
ones up (LevelSceneBuilder.Backdrop); levels 3-4 mirror them on both sides of the 3D path. Maps baked
(<culture>_bg_<layer>_albedo|normal|occlusion.png, ODD S13): the normal map carries the courses, ripples and reliefs.
  mesopotamia: near salt fields + river + palms, mid mud-brick city wall, far ziggurats
  egipto:      near Nile + reeds + palms,       mid temple + nilometer,   far pyramids (gilded tips) + dunes
  grecia:      near rocky shore + sea,          mid felled hills + ruined temple, far islands on the sea
  china:       near pines + rocks,              mid Great Wall on hills,  far mountains"""
import bpy, sys, os, math, random
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kits  # noqa: E402
from kits import box, cone, join, rocky, day_material, DAY  # noqa: E402
from elements import flat, cyl, prism  # noqa: E402

SEG = 60.0
LAYERS = ("near", "mid", "far")


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def hills(mat, w, depth, height, y0=0.0, seed=0, cuts=48, river=None, terrace=0.0):
    """Rolling terrain strip: a subdivided grid displaced with low-frequency clouds, edges pulled down to the base.
    river=(centre y, half width, bank width) carves a channel with sloping banks below the water plane (ODD T3: real
    shores instead of a box sitting on the sand); terrace=step quantises the height into flat treads (China hills)."""
    rows = max(4, cuts // 4, int(depth * 2.5) if river else 0)
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=cuts, y_subdivisions=rows, size=1)
    o = bpy.context.active_object
    o.scale = (w, depth, 1.0)
    o.location = (0, y0 + depth / 2, 0)
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
    rnd = random.Random(seed)
    ph = [rnd.uniform(0, 6.28) for _ in range(3)]
    for v in o.data.vertices:
        x, y = v.co.x, v.co.y
        edge = min(1.0, (y - y0) / (depth * 0.35))  # front edge stays at 0 so the strip sits on the ground
        n = 0.5 + 0.25 * math.sin(x * 0.11 + ph[0]) + 0.15 * math.sin(x * 0.27 + ph[1]) + 0.1 * math.sin(x * 0.61 + y * 0.3 + ph[2])
        z = max(0.0, edge) * n * height
        if terrace:
            f = z / terrace
            z = (math.floor(f) + smooth((f - math.floor(f) - 0.55) / 0.45)) * terrace
        if river:
            yc, half, bank = river
            t = smooth((abs(y - yc) - half) / bank)
            z = z * t + (-0.3) * (1 - t)
        v.co.z = z
    o.data.materials.append(mat)
    return o


def waterline(M, w, yc, half, bank, rnd, z=0.05, level=0.09):
    """Water plane for a carved channel plus foam along both banks and pale ripple streaks (ODD T3)."""
    P = [box(M["water"], w, 2 * (half + bank * 0.5), 0.08, 0, yc, z)]
    for side in (-1, 1):
        x = -w / 2 + rnd.uniform(0, 2)
        while x < w / 2 - 2:
            L = rnd.uniform(1.4, 3.6)
            y = yc + side * (half + bank * 0.45 + rnd.uniform(-0.12, 0.12))
            P.append(box(M["foam"], L, rnd.uniform(0.12, 0.26), 0.03, x + L / 2, y, z + 0.08))
            x += L + rnd.uniform(0.6, 2.2)
    for _ in range(int(w / 3)):
        L = rnd.uniform(0.8, 2.2)
        P.append(box(M["ripple"], L, 0.05, 0.02, rnd.uniform(-w / 2 + 2, w / 2 - 2), yc + rnd.uniform(-half * 0.8, half * 0.8), z + 0.085))
    return P


def beach(M, w, y0, y1, z_hi, z_lo, rnd, water_z):
    """Sand slope that dives into the sea (Greece, ODD T3/T12): the foam line rides where it crosses the water level."""
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=30, y_subdivisions=14, size=1)
    o = bpy.context.active_object
    o.scale = (w, y1 - y0, 1.0)
    o.location = (0, (y0 + y1) / 2, 0)
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
    ph = rnd.uniform(0, 6.28)
    for v in o.data.vertices:
        u = (v.co.y - y0) / (y1 - y0)
        v.co.z = z_hi + (z_lo - z_hi) * smooth(u) + 0.12 * math.sin(v.co.x * 0.3 + ph) * (1 - u)
    o.data.materials.append(M["sand"])
    P = [o]
    cross = None
    for i in range(0, 60):
        u = i / 59
        if z_hi + (z_lo - z_hi) * smooth(u) <= water_z + 0.02:
            cross = y0 + u * (y1 - y0)
            break
    cross = cross if cross is not None else (y0 + y1) / 2
    x = -w / 2 + rnd.uniform(0, 2)
    while x < w / 2 - 2:
        L = rnd.uniform(1.8, 4.5)
        P.append(box(M["foam"], L, rnd.uniform(0.18, 0.4), 0.03, x + L / 2, cross + rnd.uniform(-0.15, 0.15), water_z + 0.1))
        x += L + rnd.uniform(0.5, 2.0)
    return P


def frond(mat, length, x, y, z, tilt, heading, r=0.35):
    """Leaf cone pivoted at its BASE (ODD S32, T28): rotating around the cone centre swung the base ~1.2 m away from
    the trunk top, so the crown floated beside the trunk."""
    o = cone(mat, r, 0.0, length, 4, 0, 0, 0)
    o.data.transform(Matrix.Translation((0, 0, length / 2)))  # mesh starts at the origin
    o.location = (x, y, z)
    o.rotation_euler = (tilt, 0, heading)
    return o


def palm(trunk, leaf, x, y, h=6.0):
    top = h - 0.15
    parts = [cone(trunk, 0.22, 0.14, h, 8, x, y, 0), cone(leaf, 0.24, 0.05, 0.5, 6, x, y, top - 0.2)]  # crown knob
    for i in range(7):
        parts.append(frond(leaf, 2.6, x, y, top, math.radians(68 + 10 * (i % 2)), i * 2 * math.pi / 7))
    return parts


def pine(leaf, trunk, x, y, h=7.0):
    parts = [cyl(trunk, 0.2, h * 0.3, 6, x, y, 0)]
    for i in range(3):
        parts.append(cone(leaf, h * (0.28 - i * 0.06), 0.0, h * 0.45, 8, x, y, h * (0.2 + i * 0.22)))
    return parts


def _shade(hexc, k):
    r, g, b = (int(hexc[i:i + 2], 16) for i in (1, 3, 5))
    return "#%02X%02X%02X" % tuple(max(0, min(255, int(c * k))) for c in (r, g, b))


def terrain_material(name, hexc, ripples=False):
    """Ground of the backdrops (ODD S13, T17/T19): broad light/dark patches, fine grain and, for sand, wind ripples in
    the bump, so the baked normal map gives the dunes texture instead of a flat colour."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    bsdf.inputs["Roughness"].default_value = 0.95
    coord = nt.nodes.new("ShaderNodeTexCoord")
    patch = nt.nodes.new("ShaderNodeTexNoise")
    patch.inputs["Scale"].default_value = 0.09
    patch.inputs["Detail"].default_value = 5.0
    nt.links.new(coord.outputs["Object"], patch.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = 0.3, 0.7
    ramp.color_ramp.elements[0].color = kits._rgba(_shade(hexc, 0.84))
    ramp.color_ramp.elements[1].color = kits._rgba(_shade(hexc, 1.08))
    nt.links.new(patch.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    grain = nt.nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 3.0
    grain.inputs["Detail"].default_value = 8.0
    nt.links.new(coord.outputs["Object"], grain.inputs["Vector"])
    height = grain.outputs["Fac"]
    if ripples:
        wave = nt.nodes.new("ShaderNodeTexWave")
        wave.bands_direction = "X"
        wave.inputs["Scale"].default_value = 1.4
        wave.inputs["Distortion"].default_value = 4.0
        wave.inputs["Detail Scale"].default_value = 0.4
        nt.links.new(coord.outputs["Object"], wave.inputs["Vector"])
        add = nt.nodes.new("ShaderNodeMath"); add.operation = "MULTIPLY_ADD"
        nt.links.new(wave.outputs["Fac"], add.inputs[0]); add.inputs[1].default_value = 1.5
        nt.links.new(grain.outputs["Fac"], add.inputs[2])
        height = add.outputs[0]
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.5
    bump.inputs["Distance"].default_value = 0.05
    nt.links.new(height, bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def pyramid(M, x, y, s, course=0.9, cap=0.2):
    """Stepped pyramid (ODD S12, T17): one box per course so the steps show, a smooth limestone casing cap seated on
    the last course and a gilded pyramidion on the apex (S15, T21: every top ends in a point, none is left open or
    flat), a sand drift round the base."""
    half, h = s * 0.495, s * 0.62
    stop = h * (1 - cap)
    P = []
    n = max(3, int(stop / course))
    for i in range(n):
        w = 2 * half * (1 - i * course / h)
        P.append(box(M["stone"], w, w, course, x, y, i * course))
    zc = n * course
    seat = half * (1 - (n - 1) * course / h)  # half width of the last course: the cap covers it, no open ledge
    tip = min(1.2, (h - zc) * 0.22)
    P.append(cone(M["casing"], seat * 1.414, seat * 1.414 * tip / (h - zc), h - zc - tip, 4, x, y, zc, twist=math.pi / 4))
    P.append(cone(M["gold"], seat * 1.414 * tip / (h - zc), 0.0, tip, 4, x, y, h - tip, twist=math.pi / 4))
    P.append(cone(M["sand"], half * 1.12, half * 0.95, 1.0, 16, x, y, -0.3))
    return P


def pylon(M, x, y, gate_w=2.0):
    """Temple pylon (ODD T17): two battered towers with a cavetto cornice, carved and painted relief registers on the
    front, flagpoles with pennants in their niches, and the gate between them."""
    from landmarks import _shaped_box
    P = []
    for sx in (-1, 1):
        cx = x + sx * (gate_w / 2 + 2.6)
        P.append(_shaped_box(M["stone"], (2.0, 0.9, 0.0), (2.6, 1.2, 0.0), y, 0, 7.5, cx))
        P.append(box(M["trim"], 4.6, 2.3, 0.35, cx, y, 7.5))                                  # cornice torus
        P.append(_shaped_box(M["trim"], (2.6, 1.35, 0.0), (2.35, 1.15, 0.0), y, 7.85, 8.45, cx))  # cavetto flare
        front = lambda z: y - (1.2 - 0.3 * z / 7.5) - 0.03
        # big scene: the king smiting, facing the gate
        P.append(box(M["relief"], 0.55, 0.06, 2.2, cx + sx * 0.6, front(2.0), 1.6))
        P.append(box(M["relief"], 0.36, 0.06, 0.4, cx + sx * 0.6, front(3.9), 3.8))
        P.append(box(M["paint"], 0.5, 0.06, 0.32, cx + sx * 0.6, front(4.3), 4.2))           # blue crown
        P.append(box(M["relief"], 0.9, 0.06, 0.14, cx + sx * 0.15, front(3.4), 3.3))          # raised arm
        for k in range(4):                                                                     # kneeling captives
            P.append(box(M["relief"], 0.35, 0.06, 0.75, cx - sx * (0.3 + k * 0.5), front(1.4), 1.0))
        for k in range(5):                                                                     # upper register
            P.append(box(M["relief"], 0.22, 0.06, 0.8, cx - 1.4 + k * 0.7, front(5.6), 5.2))
            P.append(box(M["relief"], 0.18, 0.06, 0.18, cx - 1.4 + k * 0.7, front(6.1), 6.05))
        P.append(box(M["paint2"], 3.6, 0.06, 0.12, cx, front(4.9), 4.85))                      # painted band
        for k in (-1, 1):                                                                      # flagpoles
            px = cx + k * 1.1
            P.append(box(M["trunk"], 0.14, 0.14, 11.0, px, y - 1.45, 0))
            P.append(box(M["paint2"], 1.1, 0.05, 0.5, px + 0.6, y - 1.45, 10.2))
    P.append(box(M["trim"], gate_w + 0.6, 1.8, 5.4, x, y, 0))
    P.append(box(M["trim"], gate_w + 1.2, 2.0, 0.5, x, y, 5.4))
    P.append(box(M["dark"], gate_w - 0.4, 0.2, 4.0, x, y - 0.92, 0))
    return P


def papyrus(M, x, y, rnd, n=7):
    """Papyrus clump: thin stems ending in a green umbel."""
    P = []
    for _ in range(n):
        a, r = rnd.uniform(0, 6.28), rnd.uniform(0, 0.45)
        px, py, ht = x + r * math.cos(a), y + r * math.sin(a), rnd.uniform(1.4, 2.4)
        st = cone(M["leaf"], 0.035, 0.02, ht, 4, px, py, -0.1)
        st.rotation_euler = (rnd.uniform(-0.18, 0.18), rnd.uniform(-0.18, 0.18), 0)
        P += [st, cone(M["reed"], 0.02, 0.24, 0.28, 6, px + st.rotation_euler[1] * ht * 0.5, py - st.rotation_euler[0] * ht * 0.5, ht - 0.2)]
    return P


def ziggurat(stone, trim, x, y, w=16.0, tiers=4):
    parts = []
    for i in range(tiers):
        s = w * (1 - i * 0.2)
        parts.append(box(stone if i % 2 == 0 else trim, s, s * 0.8, 2.6, x, y, i * 2.6))
    parts.append(box(trim, w * 0.12, w * 0.5, tiers * 2.6, x, y - w * 0.15, 0))  # front stairway
    return parts


def temple(stone, trim, x, y, cols=6, h=6.0, broken=(), z=0.0, capital=None, pediment=False):
    """Peristyle temple (ODD S37, T38): columns on all four sides under the roof, not only a front row.
    capital: material of an open papyrus capital on each whole column (Egypt, ODD T17).
    pediment: Greek roof (S18, T24): architrave, cornice and a gabled roof with its triangular pediments, so no Greek
    colonnade stands bare ("hay solo columnas pero sin su techo")."""
    parts = [box(trim, cols * 2.4, 6.0, 0.8 + z, x, y, 0)]
    x0 = x - (cols - 1) * 1.2
    for row, dy in enumerate((-2.0, 2.0)):  # front and back rows
        for i in range(cols):
            ch = h * (0.45 if i in broken and row == 0 else 1.0)
            parts.append(cone(stone, 0.5, 0.42, ch, 16, x0 + i * 2.4, y + dy, 0.8 + z))
            if capital is not None and ch == h:
                parts.append(cone(capital, 0.42, 0.78, 0.8, 16, x0 + i * 2.4, y + dy, 0.8 + z + h - 0.8))
                parts.append(cyl(trim, 0.5, 0.2, 16, x0 + i * 2.4, y + dy, 0.8 + z + h - 1.1))  # painted band under it
    for sx in (x0, x0 + (cols - 1) * 2.4):  # side columns between the corner ones
        parts.append(cone(stone, 0.5, 0.42, h * (0.45 if broken else 1.0), 16, sx, y, 0.8 + z))
    if not broken:
        parts.append(box(trim, cols * 2.4, 6.0, 0.9, x, y, h + 0.8 + z))
        if pediment:
            top = h + 1.7 + z
            parts.append(box(stone, cols * 2.4 + 0.5, 6.5, 0.35, x, y, top))  # cornice
            roof = prism(trim, 6.9, 1.6, cols * 2.4 + 0.7, top + 0.35)        # gable along the length
            roof.rotation_euler = (0, 0, math.pi / 2)
            roof.location = (x, y, 0)
            parts.append(roof)
    return parts


# ---------------- T32 (ODD S32): working people and more culture landmarks ----------------
def _xf(o, m):
    """Rebase the primitive so its mesh starts at z = 0 on its own axis, then bake matrix m into the mesh."""
    o.location = (0, 0, 0)
    z0 = min(v.co.z for v in o.data.vertices)
    o.data.transform(m @ Matrix.Translation((0, 0, -z0)))
    return o


FIG_OK = True  # set per layer in build_layer: far figures read as dots (ODD S10), so only near-layer workers stay


def figure(M, x, y, z=0.0, pose="stand", face=0.0, hat=False, load=None):
    """Low-poly worker, 1.7 m. pose: stand | bend (moulding bricks, planting) | pull (hauling a rope, leaning forward)
    | carry (basket on the head or a pole on the shoulder: load = 'basket' | 'pole') | hoe. Faces -Y rotated by face."""
    if not FIG_OK:
        return []
    tilt = {"stand": 0, "bend": 65, "pull": 35, "carry": 0, "hoe": 25}[pose]
    world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(face, 4, "Z")
    hip = Matrix.Translation((0, 0, 0.85)) @ Matrix.Rotation(math.radians(-tilt), 4, "X")  # lean towards -Y
    parts = []
    for sx in (-1, 1):  # legs (pull: one leg back)
        leg = cone(M["cloth"], 0.08, 0.06, 0.85, 6)
        lean = Matrix.Rotation(math.radians(18 if (pose == "pull" and sx > 0) else 0), 4, "X")
        parts.append(_xf(leg, world @ Matrix.Translation((sx * 0.1, 0, 0)) @ lean @ Matrix.Translation((0, 0, 0))))
    parts.append(_xf(cone(M["cloth"], 0.2, 0.15, 0.55, 6), world @ hip))                      # torso / tunic
    head = cone(M["skin"], 0.12, 0.1, 0.24, 6)
    parts.append(_xf(head, world @ hip @ Matrix.Translation((0, 0, 0.6))))
    if hat:  # conical straw hat
        parts.append(_xf(cone(M["straw"], 0.3, 0.0, 0.16, 8), world @ hip @ Matrix.Translation((0, 0, 0.8))))
    for sx in (-1, 1):
        arm = cone(M["skin"], 0.05, 0.04, 0.55, 5)
        if pose in ("pull", "bend", "hoe"):
            # world direction of the arm: bend hangs straight down, pull reaches forward, hoe forward-down
            a = Matrix.Rotation(math.radians({"bend": 0, "pull": -70, "hoe": -45}[pose] + tilt), 4, "X")
        elif pose == "carry" and load == "basket":
            a = Matrix.Rotation(math.radians(sx * 160), 4, "Y")  # both hands up to the basket
        else:
            a = Matrix.Rotation(math.radians(sx * 8), 4, "Y")
        parts.append(_xf(arm, world @ hip @ Matrix.Translation((sx * 0.22, 0, 0.5)) @ a @ Matrix.Translation((0, 0, -0.5))))
    if load == "basket":
        parts.append(_xf(cone(M["straw"], 0.14, 0.24, 0.22, 8), world @ hip @ Matrix.Translation((0, 0, 0.74))))
    elif load == "pole":
        pole = cyl(M["trunk"], 0.025, 1.6, 5)
        parts.append(_xf(pole, world @ hip @ Matrix.Translation((0, 0, 0.55)) @ Matrix.Rotation(math.pi / 2, 4, "Y") @ Matrix.Translation((0, 0, -0.8))))
        for sx in (-1, 1):
            parts.append(_xf(cone(M["straw"], 0.16, 0.2, 0.25, 6), world @ hip @ Matrix.Translation((sx * 0.75, 0, 0.12))))
    if pose == "hoe":
        hoe = cyl(M["trunk"], 0.02, 1.3, 5)
        parts.append(_xf(hoe, world @ hip @ Matrix.Translation((0, -0.35, 0.3)) @ Matrix.Rotation(math.radians(140), 4, "X")))
    return parts


def ground(hill, x, y):
    """Height of the hills strip at (x, y): nearest grid vertex (strips are built at the origin)."""
    best = min(hill.data.vertices, key=lambda v: (v.co.x - x) ** 2 + (v.co.y - y) ** 2)
    return best.co.z


def wall_line(hill, x):
    """Great Wall course at x: (y, foundation base, walkway height). The walkway rides 1.6 m over the ground at the
    centre and the body reaches 0.3 m under the lowest ground of its 2.1 x 1.4 footprint, so it never floats."""
    y = 9.0 + 2.0 * math.sin(x * 0.07)
    lowest = min(ground(hill, x + dx, y + dy) for dx in (-1.05, 1.05) for dy in (-0.7, 0.7))
    return y, lowest - 0.3, ground(hill, x, y) + 1.6


def boat(M, x, y, z, l=4.0, crew=1, rnd=None):
    parts = [box(M["trunk"], l, 1.0, 0.35, x, y, z), cone(M["trunk"], 0.5, 0.05, 0.6, 4, x - l / 2 - 0.25, y, z)]
    parts[-1].rotation_euler = (0, math.radians(-70), math.pi / 4)
    for i in range(crew):
        parts += figure(M, x - l * 0.25 + i * l * 0.4, y, z + 0.3, "bend" if i == 0 else "stand", face=math.pi / 2)
    return parts


def extras(culture, layer, M, rnd, hill):
    P = []
    g = (lambda x, y: ground(hill, x, y)) if hill else (lambda x, y: 0.0)
    if culture == "mesopotamia":
        if layer == "near":  # brick makers: moulds, drying rows, stacks
            for r in range(3):
                for i in range(14):
                    x, y = -26 + i * 0.6, 1.0 + r * 0.55
                    P.append(box(M["clay"], 0.36, 0.22, 0.09, x, y, g(x, y)))
            for i, (x, pose, load) in enumerate(((-17.0, "bend", None), (-15.5, "bend", None), (-13.0, "carry", "basket"), (-28.5, "stand", None))):
                P += figure(M, x, 1.6 + 0.3 * (i % 2), g(x, 1.6), pose, face=rnd.uniform(-0.6, 0.6), load=load)
            for x in (-11.0, -10.0):
                for k in range(4):
                    P.append(box(M["clay"], 0.8, 0.6, 0.2, x, 1.4, g(x, 1.4) + k * 0.2))
            for i, x in enumerate((8.0, 10.0, 12.0)):  # basket line to the river
                P += figure(M, x, 2.2, g(x, 2.2), "carry", face=math.pi / 2, load="basket")
            P += boat(M, 20, 4.0, 0.12, 4.5, 2, rnd)  # reed boat on the river
        elif layer == "mid":  # city gate with glazed towers, doors and windows
            for sx in (-1, 1):
                P.append(box(M["stone"], 4, 2.4, 6.5, sx * 3.6, 9.0, 0))
                P.append(box(M["trim"], 4.1, 2.5, 1.0, sx * 3.6, 9.0, 4.2))  # glazed band
                for k in range(3):
                    P.append(box(M["stone"], 0.9, 2.5, 0.8, sx * 3.6 - 1.4 + k * 1.4, 9.0, 6.5))
            P.append(box(M["trim"], 3.2, 2.4, 1.2, 0, 9.0, 4.0))
            P.append(box(M["dark"], 2.2, 0.2, 4.0, 0, 7.75, 0))  # gate opening
            for i in range(10):
                x = -SEG / 2 + 3 + i * 6
                P.append(box(M["dark"], 0.7, 0.1, 1.2, x - 0.6, 2.45, g(x, 2.5)))  # doors on the houses' fronts
                P.append(box(M["dark"], 0.5, 0.1, 0.4, x + 0.9, 2.45, g(x, 2.5) + 1.2))
            for x in (-8.0, -6.5, 6.0, 7.5):
                P += figure(M, x, 1.6, g(x, 1.6), "carry", face=rnd.uniform(-0.4, 0.4), load="basket" if x < 0 else None)
        else:  # temple on the big ziggurat top and a palm grove
            P.append(box(M["trim"], 4.0, 3.5, 2.6, -12, 10, 10.4))
            for i in range(8):
                P += palm(M["trunk"], M["leaf"], -SEG / 2 + 3 + i * 7.5, 3.0 + rnd.uniform(-1, 1), rnd.uniform(4, 6))
    elif culture == "egipto":
        if layer == "near":  # haulers pulling a block on a sledge, a water pourer, reed boats on the Nile
            x0 = -12.0
            P.append(box(M["trunk"], 3.6, 1.6, 0.25, x0, 1.6, g(x0, 1.6)))
            P.append(box(M["stone"], 3.0, 1.4, 1.6, x0, 1.6, g(x0, 1.6) + 0.25))
            P.append(box(M["trunk"], 9.0, 0.05, 0.05, x0 - 6.3, 1.6, g(x0, 1.6) + 0.95))  # rope
            for i in range(6):
                x = x0 - 3.2 - i * 1.4
                P += figure(M, x, 1.35 + 0.5 * (i % 2), g(x, 1.6), "pull", face=-math.pi / 2)
            P += figure(M, x0 + 2.4, 1.2, g(x0 + 2.4, 1.2), "bend", face=math.pi / 2)  # pours water under the sledge
            P += boat(M, 10, 4.5, 0.12, 4.5, 2, rnd)
            P += boat(M, 22, 5.2, 0.12, 3.5, 1, rnd)
        elif layer == "mid":  # pylon gateway with reliefs and flagpoles, between two obelisks (ODD T17)
            P += pylon(M, 3, 8)
            for sx in (-1, 1):
                P.append(cone(M["trim"], 0.45, 0.28, 6.0, 4, 3 + sx * 7.6, 5.6, 0, twist=math.pi / 4))
                P.append(cone(M["gold"], 0.28, 0.0, 0.5, 4, 3 + sx * 7.6, 5.6, 6.0, twist=math.pi / 4))
            for x in (-2.0, 0.0):
                P += figure(M, x, 2.0, g(x, 2.0), "stand", face=rnd.uniform(-0.5, 0.5))
        # far: no unfinished pyramid any more (S15, T21: "les falta completar su parte de arriba")
    elif culture == "grecia":
        if layer == "near":  # fishermen in their boats, a pier with amphorae
            P += boat(M, -14, 7.0, -0.45, 4.0, 2, rnd)
            P += boat(M, 6, 11.0, -0.45, 3.5, 1, rnd)
            P.append(box(M["salt"], 3.0, 2.0, 0.02, -14, 8.6, -0.48))  # net on the water
            P.append(box(M["trunk"], 2.0, 7.0, 0.25, 18, 3.5, -0.3))   # pier
            for k in range(4):
                P.append(cyl(M["trunk"], 0.12, 1.0, 6, 17.2 + (k % 2) * 1.6, 1 + (k // 2) * 4, -1.0))
            for k in range(4):
                P.append(cone(M["clay"], 0.05, 0.22, 0.6, 10, 17.5 + k * 0.35, 1.6, -0.05))
            P += figure(M, 18.3, 4.5, -0.05, "carry", face=0.0, load="basket")
        elif layer == "mid":  # olive grove on the slope, potters by their kiln
            for i in range(9):
                x, y = -26 + i * 2.6 + rnd.uniform(-0.5, 0.5), 3.0 + rnd.uniform(-1, 1)
                z = g(x, y)
                P.append(cone(M["trunk"], 0.14, 0.08, 1.4, 6, x, y, z))
                bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.9, location=(x, y, z + 1.9))
                crown = bpy.context.active_object
                crown.data.materials.append(M["leaf"])
                P.append(crown)
            xk = 20.0
            bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, radius=1.2, location=(xk, 2.5, g(xk, 2.5)))
            P.append(bpy.context.active_object)
            P[-1].data.materials.append(M["clay"])
            for k in range(6):
                x = xk - 3.5 + k * 0.45
                P.append(cone(M["clay"], 0.05, 0.2, 0.55, 10, x, 1.4, g(x, 1.4)))
            P += figure(M, xk - 1.8, 1.8, g(xk - 1.8, 1.8), "bend", face=0.4)
            P += figure(M, xk + 1.8, 1.6, g(xk + 1.8, 1.6), "carry", face=-0.5, load="basket")
            for k in range(3):  # a few fallen column drums lying on the slope below the temple (S18: ruins read as ruins)
                x = -4.0 + k * 1.6
                P.append(cyl(M["stone"], 0.48, 1.1, 12, x, 1.4 + (k % 2) * 0.6, g(x, 1.6) + 0.3, axis="Y"))
        else:  # a trireme and a temple on the big island
            P.append(box(M["trunk"], 10, 1.6, 0.8, -6, 12, -0.6))
            P.append(cone(M["trunk"], 0.8, 0.1, 1.6, 4, -11.6, 12, -0.6))
            P[-1].rotation_euler = (0, math.radians(-75), math.pi / 4)
            P.append(box(M["salt"], 0.08, 3.0, 2.6, -6, 12, 0.2))  # sail
            for k in range(10):
                oar = box(M["trunk"], 0.08, 2.6, 0.06, -10 + k * 0.9, 12, -0.4)
                oar.rotation_euler = (math.radians(20), 0, 0)
                P.append(oar)
            P += temple(M["stone"], M["trim"], 4, 24, 4, 3.0, z=6.4, pediment=True)
    else:  # china
        if layer == "near":  # rice terraces with farmers in straw hats
            for t in range(4):
                tw = 20 - t * 3
                P.append(box(M["grass"], tw, 2.2, 0.6 + t * 0.6, 17, 6.5 + t * 2.0, 0))
                P.append(box(M["bund"], tw + 0.5, 2.5, 0.06, 17, 6.5 + t * 2.0, 0.6 + t * 0.6))   # earth bund framing the paddy
                P.append(box(M["paddy"], tw - 0.3, 1.9, 0.04, 17, 6.5 + t * 2.0, 0.66 + t * 0.6))
                for r in range(3):  # rice rows
                    for k in range(int(tw * 1.6)):
                        P.append(cone(M["rice"], 0.07, 0.0, 0.34, 4, 17 - tw / 2 + 0.4 + k * 0.62, 6.5 + t * 2.0 - 0.6 + r * 0.6, 0.7 + t * 0.6))
                for k in range(2):
                    x = 10 + k * 7 + t * 1.5
                    if x < 17 + tw / 2 - 1:
                        P += figure(M, x, 6.5 + t * 2.0, 0.7 + t * 0.6, "bend" if (k + t) % 2 else "hoe", face=rnd.uniform(-0.8, 0.8), hat=True)
        elif layer == "mid":  # wall builders carrying loads on shoulder poles, scaffolding at a tower
            for i, x in enumerate((-20.0, -12.0, -3.0, 8.0, 16.0)):
                y, _, walk = wall_line(hill, x)
                P += figure(M, x, y, walk, "carry", face=math.pi / 2, hat=True, load="pole")
            xs = -SEG / 2 + 1 + 15 * 2.0  # tower at i = 15
            ys, _, ws = wall_line(hill, xs)
            zs = ground(hill, xs, ys - 1.9)
            for k in range(4):
                P.append(box(M["trunk"], 0.08, 0.08, ws + 2.0 - zs, xs - 1.8 + k * 1.2, ys - 1.9, zs))
            for k in range(3):
                P.append(box(M["trunk"], 3.8, 0.4, 0.06, xs, ys - 1.9, zs + 1.2 + k * 1.3))
        else:  # pagoda on the foothills
            for t in range(5):
                w = 4.0 - t * 0.6
                P.append(box(M["stone"], w, w, 1.5, 2, 8, t * 1.8))
                P.append(cone(M["trim"], w * 0.95, w * 0.3, 0.45, 4, 2, 8, t * 1.8 + 1.5, twist=math.pi / 4))
            P.append(cone(M["gold"], 0.12, 0.0, 1.2, 6, 2, 8, 9.0))
    return P


def build_layer(culture, layer, M):
    global FIG_OK
    FIG_OK = layer == "near" and culture != "grecia"
    rnd = random.Random(sum(map(ord, culture + layer)))  # stable across runs (str hash is salted)
    P = []
    hill = None
    if culture == "mesopotamia":
        if layer == "near":
            P.append(hills(M["sand"], SEG, 10, 0.6, 0, 1, 24, river=(4.0, 1.3, 1.6)))
            P += waterline(M, SEG, 4.0, 1.3, 1.6, rnd)
            for i in range(9):
                P.append(box(M["salt"], rnd.uniform(2, 5), rnd.uniform(1, 1.6), 0.06, -SEG / 2 + 3 + i * 6.5, rnd.uniform(0.6, 1.8), 0.25))
            for i in range(5):
                P += palm(M["trunk"], M["leaf"], -SEG / 2 + 6 + i * 12 + rnd.uniform(-2, 2), 7.0, rnd.uniform(5, 7))
        elif layer == "mid":
            P.append(hills(M["sand"], SEG, 14, 1.5, 0, 2, 24))
            P.append(box(M["stone"], SEG, 1.6, 3.5, 0, 9.0, 0))  # low city wall: the far ziggurats rise above it
            for i in range(20):
                P.append(box(M["trim"], 1.2, 1.8, 0.9, -SEG / 2 + 1.5 + i * 3.0, 9.0, 3.5))
            for i in range(10):  # flat-roofed mud-brick houses in front of the wall
                P.append(box(M["stone"], rnd.uniform(3, 5), 3, rnd.uniform(1.8, 3.2), -SEG / 2 + 3 + i * 6, 4.0, 0))
        else:
            P.append(hills(M["sand"], SEG, 20, 3.0, 0, 3, 32))
            P += ziggurat(M["stone"], M["trim"], -12, 10, 18, 4)
            P += ziggurat(M["stone"], M["trim"], 16, 14, 12, 3)
    elif culture == "egipto":
        if layer == "near":
            P.append(hills(M["sand"], SEG, 10, 0.5, 0, 4, 24, river=(4.8, 1.7, 1.7)))
            P += waterline(M, SEG, 4.8, 1.7, 1.7, rnd)
            for i in range(12):  # papyrus thickets on both banks of the Nile (ODD T17)
                P += papyrus(M, -SEG / 2 + 2 + i * 5.0 + rnd.uniform(-1, 1), 2.7 + rnd.uniform(-0.2, 0.2), rnd)
                P += papyrus(M, -SEG / 2 + 4 + i * 5.0 + rnd.uniform(-1, 1), 6.9 + rnd.uniform(-0.2, 0.2), rnd, 5)
            for i in range(26):  # lotus pads and a few white flowers on the water
                x, y = rnd.uniform(-SEG / 2 + 1, SEG / 2 - 1), 4.8 + rnd.uniform(-1.3, 1.3)
                P.append(cyl(M["lotus"], rnd.uniform(0.25, 0.45), 0.03, 10, x, y, 0.13))
                if i % 4 == 0:
                    P.append(cone(M["salt"], 0.04, 0.16, 0.18, 6, x + 0.1, y, 0.16))
            for i in range(5):
                P += palm(M["trunk"], M["leaf"], -SEG / 2 + 5 + i * 12 + rnd.uniform(-2, 2), 8.0, rnd.uniform(5, 7.5))
        elif layer == "mid":
            P.append(hills(M["sand"], SEG, 14, 1.2, 0, 5, 24))
            P += temple(M["stone"], M["trim"], -10, 8, 6, 7.0, capital=M["leaf"])
            P.append(box(M["trim"], 6, 6, 1.0, 14, 7, 0))  # nilometer well with its stepped stairs and column
            for i in range(4):
                P.append(box(M["stone"], 6 - i * 1.2, 6 - i * 1.2, 0.5, 14, 7, 1.0 + i * 0.5))
            P.append(cone(M["trim"], 0.4, 0.35, 6.0, 12, 14, 7, 3.0))
        else:
            # S16 (T22): the pyramids stand deep in the strip (fronts at y >= 19) so the Sphinx in front of them never
            # passes through one; deeper dunes carry them. A queen pyramid beside the big one; all inside the 60 m strip.
            P.append(hills(M["sand"], SEG, 46, 4.0, 0, 6, 48))
            for x, y, s_ in ((-20, 29, 20), (7, 36, 34), (26.8, 24, 6.4)):
                P += pyramid(M, x, y, s_)
    elif culture == "grecia":
        if layer == "near":
            P.append(box(M["water"], SEG, 20, 0.1, 0, 12, -0.6))
            P += beach(M, SEG, 0, 7.5, 0.35, -0.95, rnd, -0.5)
            for i in range(60):  # wave streaks on the open water
                P.append(box(M["ripple"], rnd.uniform(1.2, 3.2), 0.07, 0.02, rnd.uniform(-SEG / 2, SEG / 2), rnd.uniform(8, 21), -0.47))
            for i in range(9):  # rocks standing in the shallows, with a foam skirt
                x, y = -SEG / 2 + 3 + i * 7 + rnd.uniform(-1.5, 1.5), rnd.uniform(6, 14)
                s_ = rnd.uniform(1.4, 3.0)
                r = cone(M["rock"], s_, s_ * 0.45, s_ * 0.9, 9, x, y, -0.9)
                rocky(r, 0.5, 4)
                P += [r, box(M["foam"], s_ * 2.3, s_ * 1.7, 0.03, x, y, -0.45)]
        elif layer == "mid":
            P.append(hills(M["grass"], SEG, 16, 6.0, 0, 7, 40))
            for i in range(14):  # felled hills: stumps
                P.append(cyl(M["trunk"], 0.3, 0.6, 6, -SEG / 2 + 3 + i * 4 + rnd.uniform(-1, 1), rnd.uniform(1.5, 4), 0.8))
            # S18 (T24): a whole temple with its roof on its podium, no bare row of columns
            P += temple(M["stone"], M["trim"], 6, 5, 6, 6.0, z=3.0, pediment=True)
        else:
            P.append(box(M["water"], SEG, 40, 0.1, 0, 20, -0.6))
            for i in range(50):
                P.append(box(M["ripple"], rnd.uniform(2, 5), 0.12, 0.02, rnd.uniform(-SEG / 2, SEG / 2), rnd.uniform(1, 38), -0.47))
            for x, s in ((-18, 10), (4, 16), (22, 8)):
                isl = cone(M["rock"], s, s * 0.3, s * 0.45, 12, x, 24, -0.6)
                rocky(isl, 0.8, 4)
                P += [isl, box(M["foam"], s * 2.6, s * 2.0, 0.03, x, 24, -0.45)]
    else:  # china
        if layer == "near":
            P.append(hills(M["grass"], SEG, 10, 0.8, 0, 8, 24))
            for i in range(8):
                P += pine(M["leaf"], M["trunk"], -SEG / 2 + 4 + i * 7.5 + rnd.uniform(-1.5, 1.5), rnd.uniform(3, 7), rnd.uniform(5, 8))
            for i in range(5):
                r = box(M["rock"], 2.5, 2, 1.8, -SEG / 2 + 8 + i * 12, 1.5, 0)
                rocky(r, 0.4, 4)
                P.append(r)
        elif layer == "mid":
            hill = hills(M["grass"], SEG, 16, 7.0, 0, 9, 40, terrace=1.1)  # stepped loess terraces (ODD S10)
            P.append(hill)
            for i in range(30):  # the Great Wall riding the ridge, standing on the hills (ODD S37, T38)
                x = -SEG / 2 + 1 + i * 2.0
                y, base, walk = wall_line(hill, x)
                P.append(box(M["stone"], 2.1, 1.4, walk - base, x, y, base))  # body + foundation down into the ground
                if i % 2 == 0:
                    P.append(box(M["stone"], 0.6, 1.5, 0.5, x, y, walk))
                if i % 10 == 5:
                    P.append(box(M["trim"], 3.0, 3.0, walk + 2.0 - base, x, y, base))
        else:
            # ink-painting karst: slender peaks in two cool greys, the far tier paler (ODD S10)
            for tier, (mat, ys, k) in enumerate(((M["ink2"], 24, 1.0), (M["ink"], 14, 0.75))):
                for i in range(6):
                    s_ = rnd.uniform(8, 13) * k
                    x = -SEG / 2 + 4 + i * 10.5 + tier * 5 + rnd.uniform(-2.5, 2.5)
                    m = cone(mat, s_ * 0.42, s_ * 0.03, s_ * 1.5, 9, x, ys + rnd.uniform(-2, 2), 0)
                    rocky(m, 1.0, 4)
                    P.append(m)
            P.append(hills(M["grass"], SEG, 12, 2.0, 0, 10, 24))
    if hill is None:
        hill = next((o for o in P if o.name.startswith("Grid")), None)
    P += extras(culture, layer, M, rnd, hill)
    return join(P, f"{culture}_bg_{layer}", bevel=0)


FIGURE_COLOURS = {
    "mesopotamia": dict(skin="#8A5A3A", cloth="#E6D9BC", straw="#C9A75E", clay="#A8643A", dark="#2A2018", gold="#C99A2E"),
    "egipto": dict(skin="#8A5536", cloth="#F2EEE2", straw="#C9A75E", clay="#A8643A", dark="#231C14", gold="#D9A72E"),
    "grecia": dict(skin="#B07A55", cloth="#E9E4D8", straw="#C9A75E", clay="#C0683A", dark="#1E1A18", gold="#C99A2E"),
    "china": dict(skin="#B48660", cloth="#3E5A78", straw="#D2B36C", clay="#9C6A44", dark="#1E1E22", gold="#D9A72E"),
}

EXTRA_COLOURS = {  # foam, ripple (water streaks), wet bank; China: bund, paddy, rice, ink peaks, mist
    "mesopotamia": dict(foam="#F4F1E6", ripple="#7FB3CC"),
    "egipto": dict(foam="#F4F1E6", ripple="#7ABFCB"),
    "grecia": dict(foam="#FFFFFF", ripple="#8FBAD6"),
    "china": dict(foam="#EEF0E8", ripple="#9DBBCB", bund="#8A7A52", paddy="#8FA88C", rice="#7FA044", ink="#56666B", ink2="#8697A0", mist="#DCE3E1"),
}
DETAIL_COLOURS = dict(casing="#E2CC9C", relief="#A27C4C", paint="#2E5FA8", paint2="#A8452E", reed="#7FA04A", lotus="#4F8A4A")
COLOURS = {  # sand/grass, water, rock, leaf, trunk, salt
    "mesopotamia": dict(sand="#C9A46C", water="#3D7FA6", rock="#9C8664", leaf="#4E7A3A", trunk="#6B4E32", salt="#EEE8DA", grass="#8E9A4E"),
    "egipto": dict(sand="#E2C38A", water="#2F8DA3", rock="#B89A6A", leaf="#5C8C3E", trunk="#6B4E32", salt="#F2EAD6", grass="#9AA65A"),
    "grecia": dict(sand="#D8C9A8", water="#3F86B0", rock="#A39E94", leaf="#5E7D45", trunk="#6E5236", salt="#FFFFFF", grass="#8C9A55"),
    "china": dict(sand="#B9A684", water="#4A7FA0", rock="#7D8A86", leaf="#2F5E3A", trunk="#5A4030", salt="#E8E8E0", grass="#6E8C4E"),
}


def build(culture, out, blend_dir, bake=True, size=kits.BAKE_SIZE):
    kits.clear()
    os.makedirs(out, exist_ok=True)
    col = COLOURS[culture]
    # S13 (T19): solid parts get the worn material; water keeps its flat glassy colour
    M = {k: (flat if k == "water" else kits.worn)(f"{culture}_bg_{k}", v, 0.9) for k, v in col.items()}
    M["sand"] = terrain_material(f"{culture}_bg_sand", col["sand"], ripples=True)
    M["grass"] = terrain_material(f"{culture}_bg_grass", col["grass"])
    for k, v in DETAIL_COLOURS.items():  # pyramid casing, carved reliefs and paint, Nile plants (T17)
        M[k] = kits.worn(f"{culture}_bg_{k}", v, 0.85)
    M["stone"] = day_material(culture + "_bg_stone", DAY[culture]["stone"])
    M["trim"] = day_material(culture + "_bg_trim", DAY[culture]["trim"])
    for k, v in EXTRA_COLOURS[culture].items():
        wet = k in ("foam", "ripple", "paddy", "mist")
        M[k] = (flat if wet else kits.worn)(f"{culture}_bg_{k}", v, 0.7 if wet else 0.9)
    for k, v in FIGURE_COLOURS[culture].items():  # workers, clay, dark openings (T32)
        M[k] = kits.worn(f"{culture}_bg_{k}", v, 0.85)
    names = []
    for i, layer in enumerate(LAYERS):
        o = build_layer(culture, layer, M)
        o.location = (0, i * 50.0, 0)
        if bake:
            kits.bake_maps(o, out, size, kinds=kits.SHARP)  # S13 (T19): normal + AO, not albedo only
        kits.export_fbx(o, out)
        names.append(o.name)
    if blend_dir:
        os.makedirs(blend_dir, exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, culture + "_backdrop.blend"))
    return names


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    culture = a[a.index("--culture") + 1]
    out = a[a.index("--out") + 1]
    blend_dir = a[a.index("--blend-dir") + 1] if "--blend-dir" in a else ""
    size = int(a[a.index("--size") + 1]) if "--size" in a else kits.BAKE_SIZE
    print("BACKDROP_OK", build(culture, out, blend_dir, bake="--no-bake" not in a, size=size))
