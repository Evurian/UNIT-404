"""UNIT-404 historical landmarks (ODD integrante-4-arte-hud S9, T11): one large backdrop monument per culture.
blender -b --python landmarks.py -- --culture egipto --out Assets/Integrante4/Art/Egipto --blend-dir "Assets/Integrante4/Art/BlenderSource~"

  mesopotamia: Ishtar Gate (glazed blue towers with bull and dragon reliefs)
  egipto:      the Great Sphinx, facing the map
  grecia:      the Parthenon on its acropolis
  china:       Terracotta Army pit

Each is ONE object `<culture>_landmark`, base-centred, facing -Y in Blender (= -Z in Unity, towards the 2.5D camera and
the path). Maps (S13): `<culture>_landmark_albedo|normal|occlusion.png`, smoothness in the albedo alpha. It is pure set dressing:
LevelSceneBuilder.Landmark places it behind the far layer, without colliders (S4)."""
import bpy, sys, os, math, random

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kits  # noqa: E402
from kits import box, cone, join, rocky, day_material, DAY  # noqa: E402
from elements import flat, cyl, prism  # noqa: E402

# Unity size (width x, height y, depth z) in metres: keep in sync with LevelSceneBuilder.LandmarkSizes.
NOMINAL = {
    "mesopotamia": (58.0, 20.8, 9.6),
    "egipto": (20.0, 15.9, 43.5),
    "grecia": (57.0, 30.3, 58.0),
    "china": (52.0, 13.5, 34.0),
}


def mats(culture):
    M = {
        "stone": day_material(culture + "_lm_stone", DAY[culture]["stone"]),
        "trim": day_material(culture + "_lm_trim", DAY[culture]["trim"]),
        "gold": kits.worn(culture + "_lm_gold", "#D9A72E", 0.45),
        "dark": kits.worn(culture + "_lm_dark", "#241B14", 0.9),
        "rock": kits.worn(culture + "_lm_rock", "#9A8F7A", 0.95),
        "earth": kits.worn(culture + "_lm_earth", "#8A6A44", 0.95),
        "earth2": kits.worn(culture + "_lm_earth2", "#6E5236", 0.95),
        "clay": kits.worn(culture + "_lm_clay", "#B87A50", 0.85),
        "armor": kits.worn(culture + "_lm_armor", "#9A5E3C", 0.85),
        "white": kits.worn(culture + "_lm_white", "#EDE6D4", 0.8),
        "teal": kits.worn(culture + "_lm_teal", "#2E9C8F", 0.6),
        "grass": kits.worn(culture + "_lm_grass", "#6E8C4E", 0.95),
        "lime": kits.worn(culture + "_lm_lime", "#D8BC86", 0.92),   # weathered limestone: smooth, no brick courses
        "lime2": kits.worn(culture + "_lm_lime2", "#C4A674", 0.92),
    }
    return M


# ---------------- Mesopotamia: Ishtar Gate (T11, detailed in T18) ----------------
def beast(M, kind, x, y, z, s=1.0, facing=1):
    """Raised glazed-brick animal on a wall plane at y (relief stands out towards -Y): kind lion | bull | dragon (the
    sirrush: long neck, horn, scaly tail, lion front legs, eagle hind legs). facing +1 walks towards +X."""
    m = M["white"] if kind != "dragon" else M["gold"]
    f = facing
    yy = y - 0.12 * s
    P = [box(m, 2.0 * s, 0.24 * s, 0.75 * s, x, yy, z + 0.55 * s)]                          # body
    for k, dx in enumerate((-0.75, -0.45, 0.45, 0.75)):                                       # legs, mid-stride
        P.append(box(m, 0.18 * s, 0.24 * s, 0.6 * s, x + dx * s + (0.08 if k % 2 else -0.08) * s, yy, z))
    if kind == "dragon":
        P.append(box(m, 0.3 * s, 0.24 * s, 0.9 * s, x + f * 1.05 * s, yy, z + 0.9 * s))      # long upright neck
        P.append(box(m, 0.6 * s, 0.24 * s, 0.25 * s, x + f * 1.3 * s, yy, z + 1.75 * s))      # snake head
        P.append(box(M["white"], 0.08 * s, 0.24 * s, 0.4 * s, x + f * 1.05 * s, yy, z + 1.9 * s))  # horn
        for k in range(4):                                                                     # tail with a curl up
            P.append(box(m, 0.35 * s, 0.24 * s, 0.14 * s, x - f * (1.15 + k * 0.28) * s, yy, z + (0.9 + k * 0.12) * s))
    else:
        P.append(box(m, 0.55 * s, 0.24 * s, 0.6 * s, x + f * 1.15 * s, yy, z + 0.85 * s))     # head
        if kind == "lion":
            P.append(box(M["gold"], 0.5 * s, 0.26 * s, 0.85 * s, x + f * 0.9 * s, yy, z + 0.65 * s))  # mane
            P.append(box(m, 0.6 * s, 0.24 * s, 0.1 * s, x - f * 1.25 * s, yy, z + 0.95 * s))  # tail
        else:
            for k in (-1, 1):
                P.append(box(M["gold"], 0.08 * s, 0.24 * s, 0.45 * s, x + f * (1.15 + k * 0.18) * s, yy, z + 1.4 * s))  # horns
    return P


def rosettes(M, x0, x1, y, z, step=0.9):
    """Row of white daisy rosettes with a gold heart on a wall plane at y."""
    P = []
    x = x0
    while x <= x1:
        P.append(cyl(M["white"], 0.3, 0.12, 10, x, y - 0.06, z, axis="Y"))
        P.append(cyl(M["gold"], 0.1, 0.18, 6, x, y - 0.09, z, axis="Y"))
        x += step
    return P


def merlons(M, x0, n, y, z, step=2.0, mat=None):
    """Stepped Mesopotamian merlons: three receding tiers."""
    P = []
    for k in range(n):
        x = x0 + k * step
        for t in range(3):
            P.append(box(mat or M["trim"], 1.3 - t * 0.4, 1.3, 0.45, x, y, z + t * 0.45))
    return P


def ishtar(M):
    P = []
    P.append(box(M["stone"], 44, 9.6, 1.0, 0, 0, 0))                       # podium
    for sx in (-1, 1):
        x = sx * 12.5
        P.append(box(M["trim"], 10, 8, 17.5, x, 0, 1.0))                   # glazed tower
        for bx in (-3.6, 3.6):                                              # buttresses: vertical relief rhythm
            P.append(box(M["trim"], 1.4, 8.6, 17.5, x + bx, 0, 1.0))
        P.append(box(M["gold"], 10.3, 8.3, 0.5, x, 0, 8.0))                # gold bands
        P.append(box(M["gold"], 10.3, 8.3, 0.5, x, 0, 14.0))
        P.append(box(M["stone"], 10.8, 9.0, 1.0, x, 0, 18.5))              # cornice
        P += merlons(M, x - 4.0, 5, -3.9, 19.5)
        P += rosettes(M, x - 4.4, x + 4.4, -4.3, 1.8)
        P += rosettes(M, x - 4.4, x + 4.4, -4.3, 17.6)
        for r, kind in enumerate(("bull", "dragon", "bull")):               # rows of beasts walking towards the gate
            for k in range(2):
                P += beast(M, kind, x + (-1.6 + k * 3.2) * 0.9, -4.3, 2.8 + r * 5.0, 1.15, facing=-sx)
        P.append(box(M["stone"], 9.0, 6.5, 9.0, sx * 24.5, 0, 1.0))        # flanking city wall
        P += merlons(M, sx * 24.5 - 3.0, 4, -2.6, 10.0, mat=M["stone"])
        P += beast(M, "lion", sx * 24.5, -3.25, 3.0, 1.3, facing=-sx)      # lions of the Processional Way
    P.append(box(M["trim"], 15.0, 8, 4.2, 0, 0, 13.3))                     # lintel over the passage
    P.append(box(M["gold"], 15.2, 8.2, 0.4, 0, 0, 13.3))
    P.append(box(M["stone"], 15.4, 8.4, 0.8, 0, 0, 17.5))
    P += merlons(M, -6.0, 7, -3.9, 18.3, step=2.0)
    P += rosettes(M, -6.5, 6.5, -4.3, 16.6)
    P += beast(M, "dragon", -3.2, -4.3, 13.9, 0.95, facing=1)
    P += beast(M, "dragon", 3.2, -4.3, 13.9, 0.95, facing=-1)
    P.append(box(M["trim"], 15.0, 6.0, 12.3, 0, 0, 1.0))                   # glazed wall between the towers
    P.append(box(M["dark"], 7.0, 0.5, 9.0, 0, -3.1, 1.0))                  # passage
    P.append(cyl(M["dark"], 3.5, 0.5, 24, 0, -3.1, 10.0, axis="Y"))        # round arch over it
    P.append(box(M["gold"], 7.6, 0.2, 0.35, 0, -3.45, 10.0))                # arch spring line
    P += rosettes(M, -6.5, -4.4, -3.0, 4.0) + rosettes(M, 4.4, 6.5, -3.0, 4.0)
    return P


# ---------------- Egipto: Great Sphinx (ODD integrante-4-arte-hud S12, T16) ----------------
# The first version (T11) was box-built and read as a building from the play camera. v2 sculpts the lion body from metaballs,
# carves horizontal erosion strata into it (the real Sphinx's soft/hard limestone layers), and frames a modelled face
# with the striped nemes, so the silhouette reads as a Sphinx at a glance.
STRATUM = 0.85  # metres per limestone layer
HEAD, HEAD_LIFT = 1.6, 1.1  # head scale (T22: 1.4 -> 1.6) about the neck and lift: the real head is small, from far away it vanished


def _hash(i):
    return (math.sin(i * 12.9898) * 43758.5453) % 1.0


def sphinx_stone(name, base, dark, casing=False):
    """Weathered limestone: alternating strata colour by height, large stains, sand-filled lower part, fine pitting."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    coord = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(coord.outputs["Object"], sep.inputs[0])
    # strata: wave bands along Z, distorted a little so the layers wander like real bedding planes
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type, wave.bands_direction = "BANDS", "Z"
    wave.inputs["Scale"].default_value = 1.0 / (STRATUM * 1.6)
    wave.inputs["Distortion"].default_value = 1.5
    wave.inputs["Detail"].default_value = 3.0
    wave.inputs["Detail Scale"].default_value = 0.6
    nt.links.new(coord.outputs["Object"], wave.inputs["Vector"])
    stain = nt.nodes.new("ShaderNodeTexNoise")
    stain.inputs["Scale"].default_value = 0.18
    stain.inputs["Detail"].default_value = 6.0
    nt.links.new(coord.outputs["Object"], stain.inputs["Vector"])
    mixf = nt.nodes.new("ShaderNodeMath"); mixf.operation = "MULTIPLY_ADD"
    nt.links.new(wave.outputs["Fac"], mixf.inputs[0]); mixf.inputs[1].default_value = 0.55
    nt.links.new(stain.outputs["Fac"], mixf.inputs[2])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.35
    ramp.color_ramp.elements[0].color = kits._rgba(dark)
    ramp.color_ramp.elements[1].position = 1.0
    ramp.color_ramp.elements[1].color = kits._rgba(base)
    nt.links.new(mixf.outputs[0], ramp.inputs["Fac"])
    surface = ramp.outputs["Color"]
    if casing:  # restoration masonry around the base: ashlar courses
        def make(vec):
            b = nt.nodes.new("ShaderNodeTexBrick")
            b.inputs["Color1"].default_value = kits._rgba(base)
            b.inputs["Color2"].default_value = kits._rgba(dark)
            b.inputs["Mortar"].default_value = kits._rgba("#8C7450")
            b.inputs["Scale"].default_value = 1.0
            b.inputs["Mortar Size"].default_value = 0.02
            b.inputs["Brick Width"].default_value = 1.1
            b.inputs["Row Height"].default_value = 0.55
            nt.links.new(vec, b.inputs["Vector"])
            return b.outputs["Color"], b.outputs["Fac"]
        bricks, joint = kits._triplanar(nt, coord, make)
        sh = nt.nodes.new("ShaderNodeMix"); sh.data_type = "RGBA"; sh.blend_type = "MULTIPLY"
        sh.inputs[0].default_value = 0.5
        nt.links.new(bricks, sh.inputs[6]); nt.links.new(surface, sh.inputs[7])
        surface = sh.outputs[2]
    # sand drift: the lowest metre is stained with the desert sand colour
    sand = nt.nodes.new("ShaderNodeMapRange")
    sand.inputs["From Min"].default_value, sand.inputs["From Max"].default_value = 3.2, 1.6
    nt.links.new(sep.outputs["Z"], sand.inputs["Value"])
    sm = nt.nodes.new("ShaderNodeMix"); sm.data_type = "RGBA"
    nt.links.new(sand.outputs["Result"], sm.inputs[0])
    nt.links.new(surface, sm.inputs[6]); sm.inputs[7].default_value = kits._rgba("#C9A268")
    surface = sm.outputs[2]
    nt.links.new(surface, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.93
    pit = nt.nodes.new("ShaderNodeTexNoise")
    pit.inputs["Scale"].default_value = 7.0
    pit.inputs["Detail"].default_value = 10.0
    nt.links.new(coord.outputs["Object"], pit.inputs["Vector"])
    hgt = nt.nodes.new("ShaderNodeMath"); hgt.operation = "MULTIPLY_ADD"
    nt.links.new(wave.outputs["Fac"], hgt.inputs[0]); hgt.inputs[1].default_value = 0.6
    nt.links.new(pit.outputs["Fac"], hgt.inputs[2])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.55
    bump.inputs["Distance"].default_value = 0.08
    nt.links.new(hgt.outputs[0], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def _metaball_mesh(name, elements, resolution=0.24, threshold=0.6):
    """elements: (type, (x, y, z), (sx, sy, sz), radius). Returns a mesh object (the metaball is removed)."""
    mb = bpy.data.metaballs.new(name + "_mb")
    mb.resolution, mb.render_resolution, mb.threshold = resolution, resolution, threshold
    for kind, co, size, r in elements:
        e = mb.elements.new(type=kind)
        e.co, e.radius = co, r
        e.size_x, e.size_y, e.size_z = size
    ob = bpy.data.objects.new(name + "_mb", mb)
    bpy.context.scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob, do_unlink=True)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def _erode(o, amp=1.0, z0=0.0):
    """Carve strata into a mesh along its normals: recessed bedding planes, layers stepping in/out, broad lumps."""
    from mathutils import noise, Vector
    me = o.data
    normals = [v.normal.copy() for v in me.vertices]  # read once: editing co invalidates the cached normals
    for v, n in zip(me.vertices, normals):
        p = v.co.copy()
        zz = (p.z - z0) / STRATUM
        layer = math.floor(zz)
        g = zz - layer
        groove = math.exp(-((g - 0.5) / 0.09) ** 2)              # soft layer weathered back
        step = (_hash(layer) - 0.5) * 0.22                         # each layer stands a bit in or out
        lump = noise.noise(p * 0.22) * 0.35 + noise.noise(p * 1.4) * 0.06
        v.co = p + n * amp * (-0.16 * groove + step + lump)


def _shaped_box(mat, top, bot, cy, z0, z1, cx=0.0):
    """Frustum-like box between heights z0 and z1: top/bot = (half_w, half_d, dy), dy shifts that face in Y."""
    import bmesh
    bm = bmesh.new()
    vs = []
    for zz, (hw, hd, dy) in ((z0, bot), (z1, top)):
        for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            vs.append(bm.verts.new((cx + sx * hw, cy + dy + sy * hd, zz)))
    for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        bm.faces.new([vs[i] for i in f])
    me = bpy.data.meshes.new("shaped")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("shaped", me)
    bpy.context.scene.collection.objects.link(o)
    me.materials.append(mat)
    return o


def _smooth(o, levels=2, simple=False):
    m = o.modifiers.new("sub", "SUBSURF")
    m.levels = m.render_levels = levels
    if simple:
        m.subdivision_type = "SIMPLE"
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.modifier_apply(modifier=m.name)
    return o


def sphinx(M):
    z = 1.4  # the Sphinx stands on the pit floor
    body_m = sphinx_stone("egipto_sphinx_body", "#DCC08A", "#B89463")
    case_m = sphinx_stone("egipto_sphinx_case", "#D6BD8E", "#B0946A", casing=True)
    nemes_m = day_material("egipto_sphinx_nemes", dict(kind="ashlar", c=("#DDC491", "#C8AC78", "#B49A6A", 0.12),
                                                       rough=0.9, bump=0.25, bands=("#4D8D84", 1.25, 0.42)))
    face_m = sphinx_stone("egipto_sphinx_face", "#E2C894", "#C2A06C")
    dark = kits.worn("egipto_sphinx_dark", "#4A3826", 0.95)
    E, R = "ELLIPSOID", 1.8  # radius 1.8: the element sizes are then roughly the half extents
    els = [
        (E, (0, 12.5, z + 3.0), (4.3, 5.6, 3.3), R),      # haunch
        (E, (0, 5.0, z + 3.4), (3.8, 8.5, 3.0), R),       # back, a little lower mid-body
        (E, (0, -2.0, z + 4.0), (3.9, 4.5, 3.8), R),      # rib cage
        (E, (0, -5.0, z + 5.6), (3.6, 3.2, 5.0), R),      # chest, upright
        (E, (0, -5.8, z + 9.4), (3.1, 2.8, 3.0), R),      # neck under the head (T22: fuller, carries the bigger head)
    ]
    for sx in (-1, 1):
        x = sx * 2.55
        els += [
            (E, (x, -8.8, z + 1.7), (1.55, 4.6, 1.6), R),     # forelegs stretched towards the map: thick, squared
            (E, (x, -13.6, z + 1.35), (1.55, 3.2, 1.35), R),
            (E, (x, -17.2, z + 1.0), (1.75, 1.9, 1.0), R),    # paws
            (E, (sx * 3.6, 11.0, z + 1.6), (1.6, 4.4, 1.5), R),  # folded hind legs
            (E, (sx * 3.4, 6.0, z + 0.9), (1.4, 1.6, 0.8), R),   # hind paws
        ]
    for k in range(9):  # tail curling along the right flank
        t = k / 8.0
        els.append((E, (4.2 + 0.4 * math.sin(t * 3.1), 17.0 - t * 10.0, z + 0.7 + 0.5 * math.sin(t * 3.1)), (0.55, 0.9, 0.55), 1.4))
    for sx in (-1, 1):  # toes on each front paw (T22: the paws read as slabs)
        for k in range(4):
            els.append((E, (sx * 2.55 + (k - 1.5) * 0.78, -18.9, z + 0.62), (0.38, 0.55, 0.5), 1.4))
    body = _metaball_mesh("sphinx_body", els, resolution=0.2)
    _erode(body, 0.6, z)  # T22: half the strata depth, the body read as stacked rings
    body.data.materials.append(body_m)
    body.data.materials.append(case_m)
    for p in body.data.polygons:  # masonry casing around the base and the paws
        c = p.center
        if c.z < z + 1.9 or c.y < -12.5:
            p.material_index = 1
    P = [body]
    # head (before the HEAD scale): a sculpted face (metaballs: skull, cheeks, jaw, brow, nose) framed by the nemes, a
    # hood that hugs the skull and flares into wings behind the ears, with two striped lappets falling onto the chest
    first = len(P)
    fy, fz = -7.4, z + 11.0  # face centre
    head = _metaball_mesh("sphinx_head", [
        (E, (0, fy, fz), (1.45, 1.5, 1.9), R),                       # skull and face
        (E, (0, fy - 0.55, fz - 1.25), (0.95, 0.85, 0.65), R),       # jaw and chin
        (E, (0, fy - 1.15, fz + 0.85), (1.15, 0.35, 0.28), R),       # brow ridge
        (E, (0, fy - 1.55, fz - 0.05), (0.34, 0.55, 0.7), R),        # nose
        (E, (0, fy - 1.3, fz - 0.95), (0.55, 0.28, 0.2), R),         # lips
        (E, (-0.75, fy - 1.0, fz - 0.35), (0.6, 0.5, 0.7), R),       # cheeks
        (E, (0.75, fy - 1.0, fz - 0.35), (0.6, 0.5, 0.7), R),
    ], resolution=0.12)
    _erode(head, 0.12, z)
    head.data.materials.append(face_m)
    P.append(head)
    nemes = _shaped_box(nemes_m, (1.75, 1.75, 0.15), (3.5, 1.6, 0.9), fy + 1.05, fz - 2.6, fz + 1.95)
    bev = nemes.modifiers.new("soft", "BEVEL")
    bev.width, bev.segments = 0.35, 3
    bpy.context.view_layer.objects.active = nemes
    bpy.ops.object.select_all(action="DESELECT"); nemes.select_set(True)
    bpy.ops.object.modifier_apply(modifier=bev.name)
    _smooth(nemes, 1)  # T22: a rounded linen hood over the skull instead of a box
    P.append(nemes)
    P.append(_shaped_box(nemes_m, (0.45, 0.3, 0.0), (0.7, 0.45, 0.0), fy + 2.3, fz - 3.6, fz - 0.2))  # queue down the back
    P.append(box(nemes_m, 3.2, 0.45, 0.5, 0, fy - 1.25, fz + 1.4))           # forehead band
    for sx in (-1, 1):
        P.append(_shaped_box(nemes_m, (0.5, 0.22, 0.0), (0.62, 0.24, -0.35), fy - 0.55, fz - 4.2, fz - 0.4, sx * 1.95))  # lappets
        ear = box(face_m, 0.35, 0.8, 1.1, sx * 1.62, fy + 0.15, fz - 0.6)
        _smooth(ear, 2)
        P.append(ear)
        P.append(box(dark, 0.62, 0.14, 0.24, sx * 0.6, fy - 1.42, fz + 0.45))   # eyes under the brow
    nose = _shaped_box(face_m, (0.16, 0.25, -0.05), (0.36, 0.42, -0.25), fy - 1.45, fz - 0.65, fz + 0.55)
    _smooth(nose, 2)
    P.append(nose)                                                            # nose: separate so the metaballs do not melt it
    lips = box(face_m, 1.05, 0.45, 0.42, 0, fy - 1.45, fz - 1.2)
    _smooth(lips, 2)
    P.append(lips)
    P.append(box(dark, 0.95, 0.14, 0.09, 0, fy - 1.66, fz - 1.02))            # mouth line
    P.append(cone(M["gold"], 0.28, 0.06, 0.9, 6, 0, fy - 1.5, fz + 1.55))     # uraeus on the band
    from mathutils import Matrix, Vector
    pivot = Vector((0.0, -7.0, z + 9.0))  # top of the neck
    grow = Matrix.Translation(pivot * (1 - HEAD) + Vector((0.0, -0.3, HEAD_LIFT))) @ Matrix.Scale(HEAD, 4)
    bpy.context.view_layer.update()  # objects placed after bpy.ops creation carry a stale matrix_world until then
    for o in P[first:]:
        o.matrix_world = grow @ o.matrix_world
    # pit: sandy floor and carved bedrock walls (eroded in strata like the body), open at the front for the temple
    # T22: narrower (20 m, was 26) so the turned Sphinx needs less depth and stays clear of the pyramids behind it
    P.append(box(M["lime2"], 20, 46, 1.4, 0, 0, 0))
    walls = [_shaped_box(M["earth"], (1.2, 22, 0), (2.0, 22.6, 0), 1.0, 1.4, 3.0, sx * 8.8) for sx in (-1, 1)]
    walls.append(_shaped_box(M["earth"], (10, 1.2, 0), (10, 2.0, 0), 21.5, 1.4, 3.0))
    for w in walls:
        w.data.materials[0] = body_m  # carved from the same bedrock as the body
        _smooth(w, 4, simple=True)  # dense enough for the strata, keeps the carved block shape
        _erode(w, 1.6, z)
        P.append(w)
    for k, x in enumerate((-7.0, -4.6, 4.6, 7.0)):                            # ruined temple walls in front
        P.append(box(case_m, 2.6, 2.2, 1.6 + 0.6 * (k % 2), x, -21.2, 1.4))
    for k, x in enumerate((-6.4, -5.0, 0.0, 5.0, 6.4)):                      # fallen blocks, clear of the paws
        P.append(box(case_m, 1.2, 0.9, 0.7, x, -18.0 - (k % 2) * 1.1, 1.4))
    return P


# ---------------- Grecia: Parthenon on the acropolis (T11, detailed in T18) ----------------
def doric(M, x, y, z, h, r=0.95):
    """Fluted Doric column: 20 flutes cut into the shaft, entasis taper, echinus and abacus."""
    import bmesh
    col = cone(M["stone"], r, r * 0.8, h - 0.9, 40, x, y, z)
    bm = bmesh.new()
    bm.from_mesh(col.data)
    for v in bm.verts:
        ang = math.atan2(v.co.y, v.co.x)
        k = round(ang / (2 * math.pi / 40))
        if k % 2:
            v.co.x *= 0.93
            v.co.y *= 0.93
    bm.to_mesh(col.data)
    bm.free()
    return [col, cone(M["stone"], r * 0.82, r * 1.15, 0.45, 20, x, y, z + h - 0.9),
            box(M["stone"], r * 2.5, r * 2.5, 0.45, x, y, z + h - 0.45)]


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
    P.append(box(M["dark"], 3.2, 0.3, 6.5, 0, -5.8, z1))                    # cella door
    h = 9.4
    for row, y in enumerate((-8.2, 8.2)):                                   # front and rear colonnades: 8 columns
        for i in range(8):
            P += doric(M, -17.5 + i * 5.0, y, z1, h)
    for i in range(1, 6):                                                   # flank colonnades
        for sx in (-1, 1):
            P += doric(M, sx * 17.5, -8.2 + i * 16.4 / 6, z1, h)
    za = z1 + h
    P.append(box(M["stone"], 40.4, 19.6, 0.9, 0, 0, za))                    # architrave
    P.append(box(M["stone"], 40.0, 19.2, 0.9, 0, 0, za + 0.9))              # frieze band
    for i in range(33):                                                     # triglyphs and painted metopes, front and back
        x = -19.4 + i * 1.212
        for y in (-9.65, 9.65):
            if i % 2 == 0:
                P.append(box(M["dark"], 0.5, 0.12, 0.85, x, y, za + 0.92))
            else:
                P.append(box(M["white"], 0.75, 0.1, 0.7, x, y, za + 1.0))  # metope relief
    for i in range(16):                                                     # triglyphs on the flanks
        y = -9.0 + i * 1.2
        for x in (-20.05, 20.05):
            P.append(box(M["dark"], 0.12, 0.5, 0.85, x, y, za + 0.92))
    P.append(box(M["trim"], 40.8, 20.0, 0.5, 0, 0, za + 1.8))               # terracotta cornice
    zp = za + 2.3
    P.append(prism(M["stone"], 40.0, 4.4, 19.6, zp))                        # pediment
    P.append(prism(M["trim"], 40.9, 4.6, 19.0, zp - 0.05))                  # terracotta roof slopes (the gables stay marble)
    rnd = random.Random(3)
    for y in (-9.85, 9.85):                                                 # pediment sculptures in the tympanum
        for i in range(15):
            x = -16.8 + i * 2.4
            hmax = 4.4 * (1 - abs(x) / 20.0) - 0.5
            if hmax < 0.6:
                continue
            hh = hmax * rnd.uniform(0.7, 0.95)
            P.append(box(M["white"], 0.9, 0.35, hh, x, y, zp + 0.15))
            P.append(box(M["white"], 0.5, 0.35, 0.45, x, y, zp + 0.15 + hh))  # head
    for k, x in enumerate((-20.4, 0, 20.4)):                                # acroteria on the gable corners
        P.append(cone(M["white"], 0.5, 0.05, 1.0, 6, x, -9.8, zp + (4.6 if x == 0 else 0.3)))
    for i in range(10):                                                     # fallen drums and blocks around the ruin
        P.append(cyl(M["stone"], 0.9, 1.1, 20, -26 + i * 5.8, -11.5 - (i % 3), z0 - 0.2 + 0.55))
    return P


# ---------------- China: Terracotta Army pit ----------------
def soldier(M, x, y, H=8.0, kneel=False, rnd=None):
    """Terracotta warrior of height H (T18: larger, with lamellar armour, a robe skirt, square shoes, a face and a
    topknot, arms bent to hold a spear; kneel=True is a front-rank archer)."""
    P = []
    rnd = rnd or random
    ground = 0.0
    if kneel:  # kneeling: one shin flat, the body lower
        P.append(box(M["clay"], 0.1 * H, 0.32 * H, 0.1 * H, x + 0.065 * H, y + 0.08 * H, 0))
        P.append(box(M["clay"], 0.1 * H, 0.1 * H, 0.26 * H, x - 0.065 * H, y - 0.05 * H, 0))
        ground = -0.2 * H
    else:
        for sx in (-1, 1):
            P.append(box(M["clay"], 0.09 * H, 0.09 * H, 0.3 * H, x + sx * 0.065 * H, y, 0))                     # legs
            P.append(box(M["dark"], 0.11 * H, 0.15 * H, 0.04 * H, x + sx * 0.065 * H, y - 0.02 * H, 0))         # shoes
    P.append(_shaped_box(M["clay"], (0.13 * H, 0.09 * H, 0), (0.17 * H, 0.11 * H, 0), y, ground + 0.28 * H, ground + 0.46 * H, x))  # robe skirt
    P.append(box(M["armor"], 0.27 * H, 0.16 * H, 0.27 * H, x, y, ground + 0.45 * H))                         # torso armour
    for k in range(4):                                                                                        # lamellar rows
        P.append(box(M["dark"], 0.28 * H, 0.165 * H, 0.012 * H, x, y, ground + (0.48 + k * 0.06) * H))
    P.append(box(M["clay"], 0.37 * H, 0.17 * H, 0.06 * H, x, y, ground + 0.71 * H))                          # shoulder pads
    for sx in (-1, 1):
        P.append(box(M["clay"], 0.06 * H, 0.07 * H, 0.2 * H, x + sx * 0.16 * H, y, ground + 0.52 * H))       # upper arm
        P.append(box(M["clay"], 0.06 * H, 0.2 * H, 0.06 * H, x + sx * 0.16 * H, y - 0.09 * H, ground + 0.5 * H))  # forearm forward
    P.append(box(M["clay"], 0.07 * H, 0.07 * H, 0.05 * H, x, y, ground + 0.77 * H))                         # neck
    head = cone(M["clay"], 0.07 * H, 0.06 * H, 0.14 * H, 10, x, y, ground + 0.81 * H)
    P.append(head)
    P.append(box(M["dark"], 0.08 * H, 0.02 * H, 0.015 * H, x, y - 0.065 * H, ground + 0.88 * H))             # brows
    P.append(cone(M["dark"], 0.035 * H, 0.02 * H, 0.05 * H, 8, x + 0.02 * H, y + 0.01 * H, ground + 0.95 * H))  # topknot
    if not kneel and rnd.random() < 0.6:                                                                      # spear
        P.append(box(M["dark"], 0.02 * H, 0.02 * H, 1.15 * H, x + 0.16 * H, y - 0.18 * H, 0.15 * H))
    return P


def horse(M, x, y, H=2.6):
    P = [box(M["clay"], 0.55 * H, 1.3 * H, 0.5 * H, x, y, 0.7 * H)]                                         # barrel
    for sx in (-1, 1):
        for sy in (-1, 1):
            P.append(box(M["clay"], 0.14 * H, 0.14 * H, 0.72 * H, x + sx * 0.18 * H, y + sy * 0.48 * H, 0))
    P.append(box(M["clay"], 0.3 * H, 0.35 * H, 0.65 * H, x, y - 0.72 * H, 1.0 * H))                          # neck
    P.append(box(M["clay"], 0.28 * H, 0.6 * H, 0.26 * H, x, y - 0.95 * H, 1.5 * H))                          # head
    P.append(box(M["dark"], 0.08 * H, 0.3 * H, 0.2 * H, x, y - 0.6 * H, 1.55 * H))                           # mane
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
        if c in (0, 7):                                                     # roof beams left across the end corridors
            for k in range(9):
                P.append(box(M["earth2"], 5.4, 0.35, 0.3, x, -10.5 + k * 3.0, 2.9))
    rnd = random.Random(9)
    for c in range(7):                                                      # T18: larger soldiers, fewer ranks
        for r in range(5):
            x = -18.4 + c * 6.15 + rnd.uniform(-0.15, 0.15)
            y = -9.6 + r * 5.0
            if c == 3 and r < 2:
                continue  # the chariot lane
            P += soldier(M, x, y, 8.0, kneel=(r == 0), rnd=rnd)
    for sx in (-1, 1):                                                      # four-horse chariot leading the centre corridor
        for k in (0.6, 1.8):
            P += horse(M, -18.4 + 3 * 6.15 + sx * k * 0.6, -11.0, 2.6)
    P.append(box(M["earth2"], 3.0, 2.4, 1.2, -18.4 + 3 * 6.15, -6.8, 0.5))  # chariot box
    P.append(cyl(M["dark"], 1.1, 0.25, 16, -18.4 + 3 * 6.15 - 1.6, -6.8, 1.1, axis="Y"))
    for k in range(3):                                                      # command banners on the berm
        P.append(box(M["dark"], 0.3, 0.3, 9.0, -14 + k * 14, 15.5, 4.5))
        P.append(box(M["armor"], 2.6, 0.12, 1.8, -14 + k * 14 + 1.4, 15.5, 11.0))
    return P


SMOOTH = {"egipto"}  # sculpted (metaball) landmarks: smooth shading, the rest stay faceted
BUILDERS = {"mesopotamia": ishtar, "egipto": sphinx, "grecia": parthenon, "china": terracotta}


def build(culture, out, blend_dir, bake=True, size=kits.BAKE_SIZE):
    kits.clear()
    os.makedirs(out, exist_ok=True)
    M = mats(culture)
    o = join(BUILDERS[culture](M), culture + "_landmark", bevel=0)
    if culture in SMOOTH:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    if bake:
        # S13 (T16, T18): normal + AO + smoothness, not albedo only, so the carved detail catches the sun in Unity
        kits.bake_maps(o, out, size, kinds=kits.SHARP)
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
