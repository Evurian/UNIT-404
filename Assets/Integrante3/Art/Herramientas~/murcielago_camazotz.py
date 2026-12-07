"""Murciélago de los enjambres de Camazotz (fase 3, jefe 5). Low-poly, con la paleta de Camazotz (pelaje casi negro,
membrana rojiza oscura, ojos rojo anaranjado que brillan en la caverna a oscuras), un rig de 5 huesos (Cuerpo, Ala y
punta de cada lado) y el clip en bucle "Aleteo".

Ejes de Blender: mira hacia -Y (como Camazotz), con el mismo export que sus FBX (forward -Z, up Y): en Unity mira a +Z.
Envergadura ~0,7 m a escala 1 (el constructor lo escala en la escena).

Uso:
  blender -b --factory-startup --python Assets/Integrante3/Art/Herramientas~/murcielago_camazotz.py -- [--preview <carpeta>]
Salida: Assets/Integrante3/Jefes/Camazotz/Modelos/CMZ_Murcielago.fbx y Art/BlenderSource~/cmz_murcielago.blend
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Quaternion, Vector

AQUI = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", "..", ".."))
FBX = os.path.join(REPO, "Assets", "Integrante3", "Jefes", "Camazotz", "Modelos", "CMZ_Murcielago.fbx")
BLEND = os.path.join(REPO, "Assets", "Integrante3", "Art", "BlenderSource~", "cmz_murcielago.blend")


def hexa(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def material(nombre, color, rugoso=0.8, emision=0.0):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    c = hexa(color)
    b.inputs["Base Color"].default_value = (*[x ** 2.2 for x in c], 1)
    b.inputs["Roughness"].default_value = rugoso
    if emision > 0:
        b.inputs["Emission Color"].default_value = (*[x ** 2.2 for x in c], 1)
        b.inputs["Emission Strength"].default_value = emision
    m.diffuse_color = (*[x ** 2.2 for x in c], 1)
    return m


bpy.ops.wm.read_factory_settings(use_empty=True)
PELAJE = material("CMZ_Murcielago_Pelaje", "#1E1B20", 0.9)
MEMBRANA = material("CMZ_Murcielago_Membrana", "#4A2A2E", 0.7)
HUESO = material("CMZ_Murcielago_Hueso", "#2A1A1C", 0.8)
OJO = material("CMZ_Murcielago_Ojo", "#FF4D14", 0.4, 6.0)
COLMILLO = material("CMZ_Murcielago_Colmillo", "#D8CFC0", 0.5)

piezas = []


def nueva(o, mat):
    o.data.materials.append(mat)
    piezas.append(o)
    return o


def esfera(mat, escala, pos, seg=10, anillos=6):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=anillos, radius=1, location=pos)
    o = bpy.context.active_object
    o.scale = escala
    return nueva(o, mat)


def cono(mat, r1, r2, largo, desde, hacia, lados=6):
    """Cono (o cilindro) de `desde` a `hacia`."""
    a, b = Vector(desde), Vector(hacia)
    bpy.ops.mesh.primitive_cone_add(vertices=lados, radius1=r1, radius2=r2, depth=(b - a).length, location=(a + b) / 2)
    o = bpy.context.active_object
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(b - a)
    return nueva(o, mat)


# ---------------- cuerpo y cabeza ----------------
esfera(PELAJE, (0.075, 0.13, 0.07), (0, 0.01, 0))                        # torso
esfera(PELAJE, (0.058, 0.058, 0.052), (0, -0.125, 0.025))                # cabeza
cono(PELAJE, 0.03, 0.012, 0.06, (0, -0.16, 0.02), (0, -0.2, 0.012))      # hocico
for s in (-1, 1):
    cono(PELAJE, 0.03, 0.002, 0.09, (s * 0.03, -0.12, 0.06), (s * 0.06, -0.11, 0.14), 5)       # orejas grandes
    cono(MEMBRANA, 0.018, 0.002, 0.07, (s * 0.03, -0.128, 0.065), (s * 0.057, -0.12, 0.13), 5)  # interior de la oreja
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.013, location=(s * 0.024, -0.168, 0.038))
    nueva(bpy.context.active_object, OJO)                                                      # ojos encendidos
    cono(COLMILLO, 0.006, 0.0005, 0.022, (s * 0.01, -0.192, 0.0), (s * 0.01, -0.194, -0.022), 4)  # colmillos
    cono(PELAJE, 0.012, 0.004, 0.06, (s * 0.03, 0.11, -0.03), (s * 0.04, 0.16, -0.05), 4)       # patas
cono(MEMBRANA, 0.05, 0.005, 0.08, (0, 0.12, 0), (0, 0.2, -0.01), 4)                              # cola con membrana

# ---------------- alas: membrana festoneada entre los dedos, y los huesos de los dedos ----------------
HOMBRO, MUNECA = (0.06, -0.04), (0.19, -0.075)
DEDOS = [(0.36, -0.01), (0.32, 0.1), (0.24, 0.16)]
CONTORNO = [HOMBRO, (0.12, -0.07), MUNECA, (0.28, -0.055), DEDOS[0],
            (0.30, 0.035), DEDOS[1], (0.25, 0.09), DEDOS[2], (0.17, 0.11), (0.11, 0.16), (0.06, 0.08)]
for s in (-1, 1):
    me = bpy.data.meshes.new("ala")
    bm = bmesh.new()
    vs = [bm.verts.new((s * x, y, 0.012)) for x, y in CONTORNO]
    cara = bm.faces.new(vs if s > 0 else list(reversed(vs)))
    bmesh.ops.triangulate(bm, faces=[cara], quad_method="BEAUTY", ngon_method="BEAUTY")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)   # vértices interiores: dobla bien
    bm.to_mesh(me)
    bm.free()
    ala = bpy.data.objects.new("ala", me)
    bpy.context.collection.objects.link(ala)
    sol = ala.modifiers.new("grosor", "SOLIDIFY")
    sol.thickness = 0.006
    sol.offset = 0
    bpy.context.view_layer.objects.active = ala
    bpy.ops.object.modifier_apply(modifier="grosor")
    nueva(ala, MEMBRANA)
    h = (s * HOMBRO[0], HOMBRO[1], 0.014)
    m = (s * MUNECA[0], MUNECA[1], 0.014)
    cono(HUESO, 0.008, 0.007, 0, h, m, 5)                                    # brazo
    for d in DEDOS:
        cono(HUESO, 0.006, 0.003, 0, m, (s * d[0], d[1], 0.014), 4)          # dedos
    cono(HUESO, 0.006, 0.001, 0, m, (s * 0.2, -0.105, 0.02), 4)              # pulgar con garra

# ---------------- una sola malla ----------------
bpy.ops.object.select_all(action="DESELECT")
for o in piezas:
    o.select_set(True)
bpy.context.view_layer.objects.active = piezas[0]
bpy.ops.object.join()
cuerpo = bpy.context.active_object
cuerpo.name = "CMZ_Murcielago"
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.shade_flat()

# ---------------- rig: Cuerpo, Ala.L/R y su punta ----------------
arm = bpy.data.armatures.new("CMZ_Murcielago_Rig")
rig = bpy.data.objects.new("CMZ_Murcielago_Rig", arm)
bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
raiz = arm.edit_bones.new("Cuerpo")
raiz.head, raiz.tail = (0, 0.1, 0), (0, -0.1, 0)
for s, lado in ((1, "L"), (-1, "R")):
    a = arm.edit_bones.new("Ala." + lado)
    a.head, a.tail = (s * HOMBRO[0], HOMBRO[1], 0.012), (s * MUNECA[0], MUNECA[1], 0.012)
    a.parent = raiz
    p = arm.edit_bones.new("Ala." + lado + ".001")
    p.head, p.tail = a.tail, (s * DEDOS[0][0], DEDOS[0][1], 0.012)
    p.parent = a
    p.use_connect = True
bpy.ops.object.mode_set(mode="OBJECT")

# pesos por distancia al eje: el cuerpo entero al hueso Cuerpo, el ala hasta la muñeca a Ala, de ahí a la punta
grupos = {n: cuerpo.vertex_groups.new(name=n) for n in ("Cuerpo", "Ala.L", "Ala.L.001", "Ala.R", "Ala.R.001")}


def rampa(v, a, b):
    return min(1.0, max(0.0, (v - a) / (b - a)))


for v in cuerpo.data.vertices:
    x = v.co.x
    ax, lado = abs(x), "L" if x > 0 else "R"
    punta = rampa(ax, 0.16, 0.22)
    ala = rampa(ax, 0.045, 0.085)
    if ala < 1:
        grupos["Cuerpo"].add([v.index], 1 - ala, "REPLACE")
    if ala > 0:
        if punta < 1:
            grupos["Ala." + lado].add([v.index], ala * (1 - punta), "REPLACE")
        if punta > 0:
            grupos["Ala." + lado + ".001"].add([v.index], ala * punta, "REPLACE")
cuerpo.parent = rig
cuerpo.modifiers.new("Armature", "ARMATURE").object = rig

# ---------------- clip "Aleteo": 12 fotogramas a 24 fps (medio segundo por aleteo), en bucle ----------------
escena = bpy.context.scene
escena.render.fps = 24
escena.frame_start, escena.frame_end = 1, 13
rig.animation_data_create()
accion = bpy.data.actions.new("Aleteo")
rig.animation_data.action = accion
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="POSE")

# arriba > 0 en grados; la punta va con retraso, como un látigo
ALA = {1: 55, 4: 30, 7: -45, 10: -15, 13: 55}
PUNTA = {1: 10, 4: 30, 7: 5, 9: -35, 13: 10}


def girar(nombre, s, claves):
    pb = rig.pose.bones[nombre]
    pb.rotation_mode = "QUATERNION"
    # eje "hacia delante" del mundo (Y) en el espacio local del hueso: el ala sube y baja a su alrededor
    eje = (pb.bone.matrix_local.to_3x3().inverted() @ Vector((0, 1, 0))).normalized()
    for f, grados in claves.items():
        pb.rotation_quaternion = Quaternion(eje, math.radians(-s * grados))
        pb.keyframe_insert("rotation_quaternion", frame=f)


for s, lado in ((1, "L"), (-1, "R")):
    girar("Ala." + lado, s, ALA)
    girar("Ala." + lado + ".001", s, PUNTA)
pc = rig.pose.bones["Cuerpo"]                                   # el cuerpo cabecea un poco con cada aleteo
pc.rotation_mode = "QUATERNION"
eje_x = (pc.bone.matrix_local.to_3x3().inverted() @ Vector((1, 0, 0))).normalized()
for f, g in {1: 4, 7: -6, 13: 4}.items():
    pc.rotation_quaternion = Quaternion(eje_x, math.radians(g))
    pc.keyframe_insert("rotation_quaternion", frame=f)
bpy.ops.object.mode_set(mode="OBJECT")

tris = sum(len(p.vertices) - 2 for p in cuerpo.data.polygons)
print("MURCIELAGO_TRIS", tris)

# ---------------- vista previa (opcional) y export ----------------
a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if "--preview" in a:
    carpeta = a[a.index("--preview") + 1]
    escena.render.engine = "BLENDER_WORKBENCH"
    escena.display.shading.color_type = "MATERIAL"
    escena.display.shading.light = "STUDIO"
    escena.render.resolution_x = escena.render.resolution_y = 512
    escena.world = bpy.data.worlds.new("fondo")
    escena.world.color = (0.05, 0.05, 0.06)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    escena.collection.objects.link(cam)
    escena.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 0.85
    for nombre, pos, f in (("frente_arriba", (0, -1, 0.6), 1), ("frente_abajo", (0, -1, 0.6), 7), ("encima", (0.001, 0, 1.2), 4)):
        cam.location = pos
        cam.rotation_mode = "QUATERNION"
        cam.rotation_quaternion = (Vector((0, 0, 0)) - Vector(pos)).to_track_quat("-Z", "Y")
        escena.frame_set(f)
        escena.render.filepath = os.path.join(carpeta, "murcielago_" + nombre + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    escena.frame_set(1)

os.makedirs(os.path.dirname(BLEND), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
cuerpo.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=FBX, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    use_armature_deform_only=True, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
print("MURCIELAGO_OK", FBX)
