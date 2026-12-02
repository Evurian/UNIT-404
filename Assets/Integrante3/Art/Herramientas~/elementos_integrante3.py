"""Elementos de juego de los niveles 5 a 8 (Integrante 3) con la skill unit404-niveles-blender del Integrante 4, SIN
editarla: importa kits_integrante3 (que ya añade mayas, aztecas, incas y archivo a PALETTE/STYLE/DAY de kits.py) y su
elements.py, añade a sus tablas (NOMINAL, EXTRA, BUILDERS) las piezas propias de cada cultura y una versión propia de
la tablilla (glifo) y del arco del portal para las culturas nuevas, y llama a su build().

Igual que en elements.py: cada pieza se modela a su tamaño de juego (NOMINAL, ejes de Unity x, y, z; en Blender
x, fondo = y, alto = z) con el origen en el CENTRO de esa caja; el constructor la pone como hija de la primitiva con
localScale = unidad / NOMINAL, así llena exactamente su collider. El arco es la excepción (base en el origen).

Uso (Blender en segundo plano, una cultura cada vez):
  blender -b --factory-startup --python Assets/Integrante3/Art/Herramientas~/elementos_integrante3.py -- --culture mayas
          [--size 512] [--no-bake] [--out <carpeta>] [--no-blend]
Salida: Assets/Integrante3/Art/<Cultura>/<cultura>_<pieza>.fbx + mapas, y BlenderSource~/<cultura>_elements.blend
"""
import math
import os
import random
import sys

import bpy

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import kits_integrante3 as ki  # noqa: E402  (añade las culturas 5-8 a kits.py)
import elements as el  # noqa: E402  (skill del Integrante 4, misma carpeta que kits.py)
from kits import box, cone, rocky  # noqa: E402
from elements import flat, cyl, prism  # noqa: E402

# ---------------- tamaños de juego de las piezas nuevas (ejes de Unity: ancho, alto, fondo) ----------------
el.NOMINAL.update({
    "ball": (1.2, 1.2, 1.2),          # Pelota_ (nivel 5): esfera 1.2
    "stalactite": (0.8, 3.0, 0.8),    # Estalactita_ (nivel 5)
    "vine": (0.4, 6.0, 0.4),          # Liana_N_Cuerpo (nivel 5): péndulo
    "stela": (1.0, 3.0, 1.0),         # Estela_Plaza (nivel 5)
    "canoe": (1.2, 0.6, 3.5),         # Canoa_ (nivel 6): cruza de lado a lado
    "stall": (3.0, 1.5, 2.5),         # Puesto_ (nivel 6): puesto del tianguis
    "boulder": (1.4, 1.4, 1.4),       # Roca_ (nivel 7): esfera 1.4 que cae; Roca_Liana_ (nivel 5): piedra que cuelga
    "plank": (7.6, 0.4, 3.0),         # Puente_Tablon_ (nivel 7): tramo del puente de ichu
    "page": (1.0, 1.4, 0.05),         # Pagina_Voladora_ (nivel 8)
    "bookcase": (1.5, 7.0, 3.0),      # Estanteria_Movil_ (nivel 8): de dos caras, libros hacia ±X
    "lectern": (2.0, 1.5, 2.0),       # Atril_Libro_Restaurado (nivel 8)
})
el.EXTRA.update({
    "mayas": ["ball", "stalactite", "vine", "stela", "boulder"],
    "aztecas": ["canoe", "stall"],
    "incas": ["boulder", "plank"],
    "archivo": ["page", "bookcase", "lectern"],
})
NUEVAS = ("mayas", "aztecas", "incas", "archivo")


def mat(nombre, hexc, rough=0.8):
    """Material plano reutilizado por nombre (para no crear cien iguales en las estanterías)."""
    m = bpy.data.materials.get(nombre)
    return m if m is not None else flat(nombre, hexc, rough)


def n(pieza):
    return el.NOMINAL[pieza]


# ======================= tablilla (Glifo) y arco del portal de las culturas nuevas =======================
_tablilla_skill = el.tablet
_arco_skill = el.arch


def tablet(c, body, trim, glow):
    if c not in NUEVAS:
        return _tablilla_skill(c, body, trim, glow)
    w, h, d = n("tablet")
    z0 = -h / 2
    parts = []
    if c == "mayas":  # panel de caliza con bloques de glifos en 2 columnas, marco de estuco rojo
        parts += [box(trim, w * 0.94, d * 0.7, h * 0.94, base_z=z0 + h * 0.03), box(body, w * 0.8, d * 0.9, h * 0.82, base_z=z0 + h * 0.09)]
        for side in (-1, 1):
            for x in (-0.15, 0.15):
                for z in (0.26, 0.08, -0.1, -0.28):
                    parts.append(box(body, 0.24, 0.03, 0.15, x, side * d * 0.45, z))          # cartucho tallado
                    parts.append(box(glow, 0.12, 0.02, 0.07, x, side * d * 0.5 - side * 0.002, z + 0.02))
    elif c == "aztecas":  # códice de papel amate plegado en biombo, pictogramas turquesa
        for i in range(4):
            x = -w * 0.375 + i * w * 0.25
            y = (0.04 if i % 2 == 0 else -0.04)
            panel = box(trim, w * 0.24, 0.03, h * 0.9, x, y, z0 + h * 0.05)
            panel.rotation_euler = (0, 0, 0.35 if i % 2 == 0 else -0.35)
            parts.append(panel)
            for z in (0.25, 0.0, -0.25):
                parts.append(box(glow, 0.08, 0.05, 0.08, x, y, z))
        parts.append(box(body, w * 0.98, d * 0.6, 0.05, base_z=z0))                       # tapa de madera
        parts.append(box(body, w * 0.98, d * 0.6, 0.05, base_z=h / 2 - 0.05))
    elif c == "incas":  # quipu: cordón principal y cuerdas colgantes con nudos de oro
        lana = [mat("incas_lana_crema", "#D8C08A"), mat("incas_lana_roja", "#9A3B2C"), mat("incas_lana_marron", "#5E4430")]
        parts.append(cyl(lana[2], 0.035, w * 0.94, 10, base_z=h / 2 - 0.1, axis="Y"))
        parts[-1].rotation_euler = (0, math.pi / 2, 0)
        parts[-1].location = (0, 0, h / 2 - 0.1)
        rnd = random.Random(7)
        for i in range(8):
            x = -w * 0.42 + i * w * 0.12
            largo = rnd.uniform(0.55, 0.82)
            parts.append(cyl(lana[i % 3], 0.016, largo, 6, cx=x, base_z=h / 2 - 0.1 - largo))
            for k in range(rnd.randint(1, 3)):
                zk = h / 2 - 0.2 - rnd.uniform(0.0, largo - 0.15)
                parts.append(box(glow, 0.05, 0.05, 0.05, x, 0, zk))
    else:  # archivo: ficha de pergamino con renglones de tinta y un sello violeta
        tinta = mat("archivo_tinta", "#1A1626", 0.4)
        parts.append(box(trim, w * 0.92, d * 0.5, h * 0.94, base_z=z0 + h * 0.03))
        for side in (-1, 1):
            for z in (0.3, 0.2, 0.1, 0.0, -0.1):
                parts.append(box(tinta, w * 0.66, 0.02, 0.025, 0, side * d * 0.26, z))
            parts.append(cyl(glow, 0.1, 0.03, 16, cy=side * d * 0.25, base_z=-0.28, axis="Y"))
            parts[-1].location = (0, side * d * 0.26, -0.28)
    return parts


def arch(c, body, trim, glow, w=6.6, h=6.0, d=1.0):
    if c not in NUEVAS:
        return _arco_skill(c, body, trim, glow, w, h, d)
    parts = []
    post = 0.8
    if c == "mayas":  # arco falso maya: jambas, bóveda escalonada hacia dentro, friso rojo y crestería
        for sx in (-1, 1):
            parts.append(box(body, post, d, h - 2.4, sx * (w / 2 - post / 2), 0, 0))
            for k in range(5):  # cada hilada avanza hacia el centro
                ancho = post + 0.42 * (k + 1)
                parts.append(box(body, ancho, d, 0.42, sx * (w / 2 - ancho / 2), 0, h - 2.4 + k * 0.42))
            parts.append(box(glow, 0.08, d * 0.5, h - 2.8, sx * (w / 2 - post - 0.06), 0, 0.2))
        parts.append(box(trim, w + 0.4, d * 1.1, 0.5, 0, 0, h - 0.3))                        # friso de estuco
        parts.append(box(glow, w + 0.42, d * 0.3, 0.08, 0, 0, h - 0.1))                       # banda de jade
        parts.append(box(body, w * 0.5, d * 0.5, 1.0, 0, 0, h + 0.2))                         # crestería
        for x in (-0.8, 0.0, 0.8):
            parts.append(box(glow, 0.3, d * 0.52, 0.3, x, 0, h + 0.55))
    elif c == "aztecas":  # jambas de tezontle sobre basas de estuco, dintel con banda turquesa y almenas de caracol
        for sx in (-1, 1):
            x = sx * (w / 2 - post / 2)
            parts += [box(trim, post + 0.2, d + 0.2, 0.5, x, 0, 0), box(body, post, d, h - 1.1, x, 0, 0.5)]
            parts.append(box(glow, 0.08, d * 0.5, h - 1.6, sx * (w / 2 - post - 0.06), 0, 0.7))
        parts.append(box(trim, w + 0.4, d * 1.1, 0.6, 0, 0, h - 0.6))
        parts.append(box(glow, w + 0.42, d * 0.3, 0.1, 0, 0, h - 0.4))
        for i in range(-3, 4):  # almenas: bloque con remate escalonado
            parts += [box(trim, 0.6, d * 0.6, 0.45, i * 0.95, 0, h), box(trim, 0.35, d * 0.6, 0.3, i * 0.95, 0, h + 0.45)]
    elif c == "incas":  # portada trapezoidal de doble jamba (como las de Machu Picchu), dintel monolítico
        def jamba(m, x_ext_base, x_ext_top, grosor, alto, fondo, y=0.0):
            s = 1 if x_ext_base > 0 else -1
            v = []
            for yy in (-fondo / 2 + y, fondo / 2 + y):
                v += [(x_ext_base, yy, 0), (x_ext_base - s * grosor, yy, 0),
                      (x_ext_top - s * grosor, yy, alto), (x_ext_top, yy, alto)]
            f = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
            me = bpy.data.meshes.new("jamba")
            me.from_pydata(v, [], f)
            me.materials.append(m)
            o = bpy.data.objects.new("jamba", me)
            bpy.context.collection.objects.link(o)
            return o
        alto = h - 0.9
        for sx in (-1, 1):
            parts.append(jamba(body, sx * w / 2, sx * (w / 2 - 0.5), 1.0, alto, d))            # jamba exterior inclinada
            parts.append(jamba(trim, sx * (w / 2 - 1.0), sx * (w / 2 - 1.45), 0.35, alto - 0.3, d * 0.7, y=-0.1))
            parts.append(jamba(glow, sx * (w / 2 - 1.33), sx * (w / 2 - 1.76), 0.07, alto - 0.3, d * 0.3, y=-0.3))   # filo brillante
        parts.append(box(body, w - 0.6, d * 1.05, 0.9, 0, 0, alto))                           # dintel de una pieza
        parts.append(box(trim, w - 2.6, d * 0.75, 0.3, 0, -0.1, alto - 0.3))                  # dintel interior
        parts.append(box(glow, w - 1.2, d * 0.3, 0.08, 0, 0, alto + 0.9))
    else:  # archivo: jambas de libros gigantes apilados y un libro cerrado como dintel, cintas violetas
        rnd = random.Random(3)
        tapas = [mat("archivo_cuero_rojo", "#6B2A24"), mat("archivo_cuero_verde", "#2F4A36"), mat("archivo_cuero_azul", "#263552"),
                 mat("archivo_cuero_marron", "#5A3A22")]
        for sx in (-1, 1):
            z = 0.0
            while z < h - 1.5:
                g = rnd.uniform(0.35, 0.6)
                ancho = rnd.uniform(post * 1.05, post * 1.35)
                libro = box(tapas[rnd.randrange(4)], ancho, d * rnd.uniform(0.9, 1.1), g, sx * (w / 2 - post / 2), 0, z)
                libro.rotation_euler = (0, 0, rnd.uniform(-0.12, 0.12))
                parts += [libro, box(trim, ancho - 0.1, d * 0.85, g - 0.1, sx * (w / 2 - post / 2) + sx * 0.06, 0, z + 0.05)]
                z += g
            parts.append(box(glow, 0.08, d * 0.5, h - 2.0, sx * (w / 2 - post - 0.12), 0, 0.2))
        parts.append(box(tapas[0], w + 0.6, d * 1.4, 0.18, 0, 0, h - 1.5))                    # libro dintel: tapas
        parts.append(box(trim, w + 0.4, d * 1.3, 1.0, 0, 0, h - 1.32))                         # páginas
        parts.append(box(tapas[0], w + 0.6, d * 1.4, 0.18, 0, 0, h - 0.32))
        parts.append(box(tapas[0], 0.5, d * 1.4, 1.36, -(w / 2 + 0.3) + 0.25, 0, h - 1.5))    # lomo
        for x in (-1.2, 0.4, 1.6):  # cintas de marcapáginas que cuelgan
            parts.append(box(glow, 0.12, 0.03, 1.1, x, d * 0.66, h - 2.6))
    return parts


el.BUILDERS["tablet"] = tablet
el.BUILDERS["arch"] = arch


# ======================= piezas propias de cada cultura =======================
def ball(c, body, trim, glow):  # pelota de hule del juego de pelota, con bandas de jade
    r = n("ball")[0] / 2
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=r * 0.94)
    hule = bpy.context.active_object
    hule.data.materials.append(mat("mayas_hule", "#2E2620", 0.6))
    bpy.ops.object.shade_smooth()
    bpy.ops.mesh.primitive_torus_add(major_radius=r * 0.92, minor_radius=0.035, major_segments=40, minor_segments=8)
    banda = bpy.context.active_object
    banda.data.materials.append(glow)
    bpy.ops.mesh.primitive_torus_add(major_radius=r * 0.92, minor_radius=0.03, major_segments=40, minor_segments=8)
    banda2 = bpy.context.active_object
    banda2.rotation_euler = (math.pi / 2, 0, 0)
    banda2.data.materials.append(trim)
    return [hule, banda, banda2]


def stalactite(c, body, trim, glow):  # estalactita de caliza que cuelga del techo de la caverna
    w, h, d = n("stalactite")
    principal = cone(body, 0.04, w * 0.42, h * 0.98, 7, base_z=-h / 2)
    rocky(principal, 0.025, 2)
    lados = [cone(body, 0.02, 0.13, h * 0.42, 6, cx=0.2 * math.cos(a), cy=0.2 * math.sin(a), base_z=h / 2 - h * 0.42 - 0.01)
             for a in (0.6, 2.8, 4.6)]
    gota = cone(glow, 0.0, 0.05, 0.12, 6, base_z=-h / 2 + 0.02)
    gota.rotation_euler = (math.pi, 0, 0)
    gota.location.z = -h / 2 + 0.08
    return [principal, *lados, gota]


def vine(c, body, trim, glow):  # liana trenzada con hojas
    w, h, d = n("vine")
    tallo = mat("mayas_liana", "#5A5A2C")
    hoja = mat("mayas_hoja", "#3F7A3A")
    parts = []
    tramos = 12
    largo = h / tramos
    for i in range(tramos):
        z = -h / 2 + i * largo
        for k, fase in enumerate((0.0, math.pi)):  # dos tallos enroscados
            a = i * 0.9 + fase
            parts.append(cyl(tallo, 0.055, largo + (0.04 if i < tramos - 1 else 0.0), 8, cx=0.06 * math.cos(a), cy=0.06 * math.sin(a), base_z=z))
        if i % 2 == 1:
            a = i * 1.7
            hj = box(hoja, 0.2, 0.025, 0.11, 0.1 * math.cos(a), 0.1 * math.sin(a), z)
            hj.rotation_euler = (0.3, 0.4, a)
            parts.append(hj)
    parts.append(cone(tallo, 0.16, 0.08, 0.3, 8, base_z=-h / 2))                               # nudo del extremo
    parts.append(box(glow, 0.06, 0.06, 0.06, 0.0, 0.0, -h / 2 + 0.33))
    return parts


def stela(c, body, trim, glow):  # estela maya: losa tallada sobre basamento, glifos en las dos caras
    w, h, d = n("stela")
    z0 = -h / 2
    parts = [box(trim, w * 0.98, d * 0.98, 0.3, base_z=z0), box(body, w * 0.78, d * 0.5, h * 0.82, base_z=z0 + 0.3)]
    tapa = cyl(body, w * 0.39, d * 0.5, 20, base_z=z0 + 0.3 + h * 0.82, axis="Y")             # remate redondeado
    tapa.scale = (1.0, 0.45, 1.0)                                                            # eje local Y = alto (cilindro girado)
    parts.append(tapa)
    for side in (-1, 1):
        for x in (-0.17, 0.17):
            for k in range(6):
                z = z0 + 0.55 + k * 0.33
                parts.append(box(trim, 0.28, 0.04, 0.24, x, side * d * 0.26, z))
                if (k + (x > 0)) % 2 == 0:
                    parts.append(box(glow, 0.12, 0.03, 0.1, x, side * d * 0.28, z + 0.07))
    return parts


def canoe(c, body, trim, glow):  # canoa de un tronco ahuecado (media elipsoide con grosor), borde de estuco y franja turquesa
    w, h, d = n("canoe")
    madera = mat("aztecas_canoa", "#6E4A2C")
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=14, radius=1.0)
    casco = bpy.context.active_object
    me = casco.data
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > 0.001], context="VERTS")   # queda el medio casco de abajo
    for v in bm.verts:
        v.co.x *= w * 0.44
        v.co.y *= d * 0.48
        v.co.z = v.co.z * h * 0.8 + h / 2 - 0.04
    bm.to_mesh(me)
    bm.free()
    me.materials.append(madera)
    sol = casco.modifiers.new("grosor", "SOLIDIFY")
    sol.thickness, sol.offset = 0.06, -1.0                                                     # paredes hacia dentro
    bpy.context.view_layer.objects.active = casco
    bpy.ops.object.modifier_apply(modifier=sol.name)
    bpy.ops.object.shade_smooth()
    # borda pintada: el filo de arriba en el acento turquesa y una franja de estuco por fuera, siguiendo la curva del casco
    me.materials.append(trim)
    me.materials.append(glow)
    arriba = h / 2 - 0.04
    for pol in me.polygons:
        cz = pol.center.z
        hacia_fuera = pol.normal.x * pol.center.x + pol.normal.y * pol.center.y > 0
        if cz > arriba - 0.012:
            pol.material_index = 2
        elif cz > arriba - 0.1 and hacia_fuera:
            pol.material_index = 1
    parts = [casco]
    remo = mat("aztecas_remo", "#9A7448")
    pala = box(remo, 0.06, d * 0.5, 0.03, 0.1, -d * 0.05, -h * 0.05)
    pala.rotation_euler = (0, 0, 0.1)
    parts += [pala, box(remo, 0.2, 0.34, 0.03, 0.12, d * 0.2, -h * 0.05)]
    return parts


def stall(c, body, trim, glow):  # puesto del tianguis: postes, mostrador, toldo de petate y mercancía
    w, h, d = n("stall")
    z0 = -h / 2
    madera = mat("aztecas_madera", "#7A5233")
    petate = mat("aztecas_petate", "#C8A86A")
    parts = [box(madera, w * 0.96, d * 0.7, 0.12, 0, -d * 0.1, z0 + 0.7),                     # mostrador
             box(trim, w * 0.9, d * 0.6, 0.7, 0, -d * 0.1, z0)]                                # base de estuco
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(box(madera, 0.1, 0.1, h - 0.12, sx * (w / 2 - 0.08), sy * (d / 2 - 0.08), z0))
    parts.append(box(petate, w * 0.98, d * 0.98, 0.1, base_z=h / 2 - 0.12))                   # toldo
    parts.append(box(glow, w * 0.98, 0.04, 0.04, 0, -d * 0.49, h / 2 - 0.16))
    parts.append(box(glow, w * 0.98, 0.04, 0.04, 0, d * 0.49, h / 2 - 0.16))
    mercancia = [mat("aztecas_maiz", "#E2B43C"), mat("aztecas_chile", "#B8362A"), mat("aztecas_cacao", "#5C3520"),
                 mat("aztecas_barro", "#A4593A")]
    for i in range(6):  # cestos y vasijas sobre el mostrador
        x = -w * 0.38 + i * w * 0.152
        parts.append(cone(mercancia[3], 0.16, 0.2, 0.16, 12, x, -d * 0.12, z0 + 0.82))
        parts.append(cone(mercancia[i % 3], 0.17, 0.05, 0.1, 10, x, -d * 0.12, z0 + 0.98))
    return parts


def boulder(c, body, trim, glow):  # roca de andesita que cae por las terrazas
    r = n("boulder")[0] / 2
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r * 0.86)
    o = bpy.context.active_object
    o.data.materials.append(body)
    o.scale = (1.0, 0.92, 0.88)
    rocky(o, 0.08, 2)
    return [o]


def plank(c, body, trim, glow):  # tramo del puente colgante de ichu: cuerdas trenzadas y esterilla de varas
    w, h, d = n("plank")
    ichu = mat("incas_ichu", "#B59A5C")
    vara = mat("incas_vara", "#7E6440")
    parts = []
    for i in range(6):  # cuerdas del piso a lo largo del recorrido
        y = -d * 0.42 + i * d * 0.168
        o = cyl(ichu, 0.09, w * 0.99, 8, cy=y, base_z=0, axis="Y")
        o.rotation_euler = (0, math.pi / 2, 0)
        o.location = (0, y, -h / 2 + 0.11)
        parts.append(o)
    x = -w / 2 + 0.15
    while x < w / 2 - 0.1:  # varas cruzadas atadas encima
        parts.append(box(vara, 0.07, d * 0.96, 0.06, x, 0, -h / 2 + 0.19))
        x += 0.2
    for sx in (-1, 1):
        parts.append(box(glow, 0.12, d * 0.9, 0.05, sx * (w / 2 - 0.08), 0, -h / 2 + 0.25))   # amarres de oro
    return parts


def page(c, body, trim, glow):  # página voladora de pergamino con renglones y una letra violeta
    w, h, d = n("page")
    tinta = mat("archivo_tinta", "#1A1626", 0.4)
    parts = [box(trim, w * 0.96, 0.03, h * 0.96, base_z=-h * 0.48)]
    for side in (-1, 1):
        for k in range(9):
            z = h * 0.34 - k * 0.11
            largo = w * (0.72 if k % 4 != 3 else 0.45)
            parts.append(box(tinta, largo, 0.008, 0.02, -w * 0.36 + largo / 2 + (0.14 if k == 0 else 0), side * 0.018, z))
        parts.append(box(glow, 0.12, 0.008, 0.14, -w * 0.33, side * 0.018, h * 0.32))           # capitular
    return parts


def bookcase(c, body, trim, glow):  # estantería de dos caras (libros hacia ±X) con lomos de colores
    w, h, d = n("bookcase")
    z0 = -h / 2
    rnd = random.Random(11)
    lomos = [mat("archivo_cuero_rojo", "#6B2A24"), mat("archivo_cuero_verde", "#2F4A36"), mat("archivo_cuero_azul", "#263552"),
             mat("archivo_cuero_marron", "#5A3A22"), mat("archivo_cuero_ocre", "#8A6A34"), mat("archivo_cuero_negro", "#231C1A")]
    parts = [box(body, w * 0.98, 0.1, h, 0, -d / 2 + 0.05, z0), box(body, w * 0.98, 0.1, h, 0, d / 2 - 0.05, z0),   # costados
             box(body, 0.06, d - 0.2, h - 0.2, 0, 0, z0 + 0.1),                                                     # fondo central
             box(body, w, d, 0.15, base_z=z0), box(trim, w, d, 0.2, base_z=h / 2 - 0.2)]                          # zócalo y cornisa
    baldas = 6
    paso = (h - 0.35) / baldas
    for b in range(baldas + 1):
        parts.append(box(body, w * 0.96, d - 0.2, 0.06, base_z=z0 + 0.15 + b * paso - (0.06 if b == baldas else 0)))
    for b in range(baldas):
        base = z0 + 0.21 + b * paso
        for sx in (-1, 1):
            y = -d / 2 + 0.12
            while y < d / 2 - 0.2:
                g = rnd.uniform(0.06, 0.13)
                alto = rnd.uniform(0.55, 0.9) * (paso - 0.12)
                fondo = rnd.uniform(0.5, 0.66)
                m = glow if rnd.random() < 0.05 else lomos[rnd.randrange(len(lomos))]
                libro = box(m, fondo, g, alto, sx * (0.04 + fondo / 2), y + g / 2, base)
                if rnd.random() < 0.08 and y < d / 2 - 0.5:   # alguno inclinado
                    libro.rotation_euler = (sx * 0.25, 0, 0)
                parts.append(libro)
                y += g + rnd.uniform(0.0, 0.015)
    return parts


def lectern(c, body, trim, glow):  # atril con el Libro restaurado abierto
    w, h, d = n("lectern")
    z0 = -h / 2
    parts = [box(body, 1.2, 1.2, 0.18, base_z=z0), cone(body, 0.22, 0.16, 0.85, 8, base_z=z0 + 0.18),
             box(trim, 0.6, 0.6, 0.1, base_z=z0 + 1.0)]
    tablero = box(body, 1.8, 1.3, 0.08, 0, 0, z0 + 1.1)
    tablero.rotation_euler = (0.25, 0, 0)
    parts.append(tablero)
    for sx in (-1, 1):  # libro abierto: dos bloques de páginas en V y letras violetas
        pag = box(trim, 0.78, 1.0, 0.1, sx * 0.4, 0.02, z0 + 1.19)
        pag.rotation_euler = (0.25, sx * -0.08, 0)
        parts.append(pag)
        for k in range(4):
            letra = box(glow, 0.5, 0.06, 0.02, sx * 0.4, 0.3 - k * 0.2, z0 + 1.32 - k * 0.05)
            letra.rotation_euler = (0.25, sx * -0.08, 0)
            parts.append(letra)
    return parts


el.BUILDERS.update({"ball": ball, "stalactite": stalactite, "vine": vine, "stela": stela, "canoe": canoe, "stall": stall,
                    "boulder": boulder, "plank": plank, "page": page, "bookcase": bookcase, "lectern": lectern})


# ======================= piezas aztecas del recorrido que seguían en color plano =======================
el.NOMINAL.update({
    "chinampa": (5.0, 1.2, 7.0),          # Chinampa_ (nivel 6): huerto flotante por el que se camina
    "tlaloc": (3.0, 4.0, 2.0),            # Adoratorio_Tlaloc (cima del nivel 6)
    "huitzilopochtli": (3.0, 4.0, 2.0),   # Adoratorio_Huitzilopochtli
})
el.EXTRA["aztecas"] = el.EXTRA["aztecas"] + ["chinampa", "tlaloc", "huitzilopochtli"]


def chinampa(c, body, trim, glow):
    """Chinampa: tierra de lodo y césped contenida por estacas de ahuejote y varas trenzadas; arriba surcos de maíz y
    cempasúchil pintados a ras (todo dentro de la caja: se camina por encima)."""
    w, h, d = n("chinampa")
    z0 = -h / 2
    lodo = mat("aztecas_lodo", "#4A3A2A")
    cesped = mat("aztecas_cesped", "#5E8A3E")
    surco = mat("aztecas_surco", "#3E5A2A")
    flor = mat("aztecas_flor", "#D9A030")
    vara = mat("aztecas_vara", "#7A6040")
    parts = [box(lodo, w * 0.94, d * 0.94, h * 0.85, base_z=z0), box(cesped, w * 0.96, d * 0.96, h * 0.15 - 0.01, base_z=z0 + h * 0.85)]
    for k in range(int(d / 0.7)):  # surcos alternos: maíz (verde oscuro) y flores
        y = -d / 2 + 0.5 + k * 0.7
        parts.append(box(flor if k % 3 == 2 else surco, w * 0.86, 0.22, 0.01, 0, y, h / 2 - 0.012))
    for sx in (-1, 1):  # estacas en los bordes largos y cortos
        for i in range(int(d / 0.8) + 1):
            parts.append(cyl(vara, 0.07, h * 0.98, 6, cx=sx * (w / 2 - 0.08), cy=-d / 2 + 0.1 + i * (d - 0.2) / int(d / 0.8), base_z=z0))
    for sy in (-1, 1):
        for i in range(int(w / 0.8) + 1):
            parts.append(cyl(vara, 0.07, h * 0.98, 6, cx=-w / 2 + 0.1 + i * (w - 0.2) / int(w / 0.8), cy=sy * (d / 2 - 0.08), base_z=z0))
    for zt in (z0 + 0.3, z0 + 0.65):  # varas trenzadas entre las estacas
        for sx in (-1, 1):
            parts.append(box(vara, 0.05, d * 0.97, 0.06, sx * (w / 2 - 0.05), 0, zt))
        for sy in (-1, 1):
            parts.append(box(vara, w * 0.97, 0.05, 0.06, 0, sy * (d / 2 - 0.05), zt))
    return parts


def _adoratorio(c, trim, glow, color, franjas):
    """Adoratorio de la cima del Templo Mayor: base, muros con puertas a los dos lados (±X), franjas de color, techo con
    almenas. Cabe entero en su caja (3 x 2 de planta, 4 de alto)."""
    w, h, d = n("tlaloc")
    z0 = -h / 2
    oscuro = mat("aztecas_puerta", "#1E1610")
    parts = [box(trim, w, d, 0.3, base_z=z0), box(color, w * 0.9, d * 0.9, h * 0.55, base_z=z0 + 0.3)]
    for sx in (-1, 1):  # puertas en las dos caras largas del recorrido
        parts.append(box(oscuro, 0.06, d * 0.4, h * 0.35, sx * w * 0.45, 0, z0 + 0.3))
    for k, m in enumerate(franjas):  # franjas pintadas
        parts.append(box(m, w * 0.92, d * 0.92, 0.14, base_z=z0 + 0.3 + h * 0.4 + k * 0.2))
    parts.append(box(trim, w * 0.96, d * 0.96, 0.25, base_z=z0 + 0.3 + h * 0.55))                 # cornisa
    techo_z = z0 + 0.55 + h * 0.55
    parts.append(box(color, w * 0.8, d * 0.75, h - (techo_z - z0) - 0.45, base_z=techo_z))      # techo alto
    for i in range(5):  # almenas
        parts.append(box(trim, w * 0.12, d * 0.7, 0.4, -w * 0.32 + i * w * 0.16, 0, h / 2 - 0.42))
    parts.append(box(glow, w * 0.82, d * 0.77, 0.05, base_z=techo_z + 0.1))                     # banda del acento
    return parts


def tlaloc(c, body, trim, glow):
    azul = mat("aztecas_azul_tlaloc", "#2E6FA8")
    blanco = mat("aztecas_blanco", "#EDE6D6")
    return _adoratorio(c, trim, glow, azul, [blanco, azul, blanco])


def huitzilopochtli(c, body, trim, glow):
    rojo = mat("aztecas_rojo_huitzi", "#A33A2C")
    blanco = mat("aztecas_blanco", "#EDE6D6")
    return _adoratorio(c, trim, glow, rojo, [blanco, rojo, blanco])


el.BUILDERS.update({"chinampa": chinampa, "tlaloc": tlaloc, "huitzilopochtli": huitzilopochtli})


# ======================= árboles de la selva del nivel 5 (seguían en color plano) =======================
el.NOMINAL.update({
    "ceiba": (1.0, 6.0, 1.0),     # Tronco_ (nivel 5): se estira al alto de cada tronco (5 o 7 m)
    "copa": (4.0, 0.8, 4.0),      # Copa_ (nivel 5): losa de copa sobre la que se puede posar el robot
})
el.EXTRA["mayas"] = el.EXTRA["mayas"] + ["ceiba", "copa"]


def ceiba(c, body, trim, glow):
    """Tronco de ceiba: corteza con aristas verticales, raíces tabulares en la base y una liana enroscada."""
    w, h, d = n("ceiba")
    z0 = -h / 2
    corteza = mat("mayas_corteza", "#6B5A44")
    oscura = mat("mayas_corteza_oscura", "#4E4032")
    liana = mat("mayas_liana", "#5A5A2C")
    parts = [cone(corteza, 0.36, 0.3, h, 10, base_z=z0)]
    for k in range(6):  # aristas de la corteza
        a = k * math.pi / 3
        parts.append(box(oscura, 0.08, 0.08, h * 0.96, 0.31 * math.cos(a), 0.31 * math.sin(a), z0))
    for k in range(5):  # raíces tabulares
        a = k * 2 * math.pi / 5 + 0.3
        raiz = box(corteza, 0.12, 0.42, 0.9, 0.27 * math.cos(a), 0.27 * math.sin(a), z0)
        raiz.rotation_euler = (0, 0, a + math.pi / 2)
        parts.append(raiz)
    for i in range(16):  # liana enroscada
        a = i * 0.8
        parts.append(cyl(liana, 0.035, h / 16 + (0.05 if i < 15 else 0.0), 6, 0.36 * math.cos(a), 0.36 * math.sin(a), z0 + i * h / 16))
    return parts


def copa(c, body, trim, glow):
    """Copa de árbol de selva: lecho de hojas y racimos redondeados en tres verdes, todo dentro de su losa."""
    w, h, d = n("copa")
    z0 = -h / 2
    verdes = [mat("mayas_hoja", "#3F7A3A"), mat("mayas_hoja_clara", "#4F8F44"), mat("mayas_hoja_oscura", "#2C5E2E")]
    parts = [cyl(verdes[2], w * 0.47, h * 0.7, 16, base_z=z0)]
    rnd = random.Random(21)
    for k in range(11):
        a = rnd.uniform(0, 6.28)
        r = rnd.uniform(0.2, 1.5)
        rr = rnd.uniform(0.45, 0.7)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=rr, location=(r * math.cos(a), r * math.sin(a), 0))
        s = bpy.context.active_object
        s.scale = (1.0, 1.0, (h * 0.5) / rr)
        s.location.z = z0 + h * 0.5
        s.data.materials.append(verdes[k % 3])
        parts.append(s)
    for k in range(5):  # flores de ceiba
        a = k * 1.25
        parts.append(box(mat("mayas_flor", "#E8D2C8"), 0.12, 0.12, 0.06, 1.7 * math.cos(a), 1.7 * math.sin(a), z0 + h * 0.7))
    return parts


el.BUILDERS.update({"ceiba": ceiba, "copa": copa})


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    cultura = a[a.index("--culture") + 1]
    if cultura not in ki.CARPETAS:
        raise SystemExit("cultura desconocida: " + cultura + " (mayas, aztecas, incas, archivo)")
    salida = a[a.index("--out") + 1] if "--out" in a else os.path.join(ki.REPO, "Assets", "Integrante3", "Art", ki.CARPETAS[cultura])
    blends = "" if "--no-blend" in a else os.path.join(ki.REPO, "Assets", "Integrante3", "Art", "BlenderSource~")
    size = int(a[a.index("--size") + 1]) if "--size" in a else el.ELEMENT_BAKE
    print("ELEMENTOS_OK", el.build(cultura, salida, blends, bake="--no-bake" not in a, size=size))
