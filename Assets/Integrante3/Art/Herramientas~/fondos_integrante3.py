"""Paisajes de fondo de los niveles 5 a 8 (Integrante 3) con la skill unit404-niveles-blender del Integrante 4, SIN
editarla: importa elementos_integrante3 (culturas en kits.py) y su backdrops.py, añade las culturas a sus tablas de
colores y sustituye en memoria su build_layer() por uno que dibuja las culturas nuevas y deja las suyas como estaban.
Luego llama a su build(): mismas tres capas, mismo horneado (solo albedo) y misma exportación FBX.

Convención de backdrops.py: cada capa es una tira de 60 m en X (Blender X = Unity X), con el borde delantero en Y = 0
y el paisaje detrás (+Y, lejos del camino). Unity la repite a lo largo del nivel a los dos lados del recorrido.
  mayas:   cerca milpa y selva con campesinos; media ciudad maya (pirámides, palacio, juego de pelota) entre la selva;
           lejos el gran templo-pirámide sobre colinas cubiertas de selva
  aztecas: cerca chinampas con ahuejotes, tules y canoas; media la ciudad blanca sobre el lago con calzada, acueducto
           y templo redondo de Ehécatl; lejos el Templo Mayor y los volcanes nevados (Popocatépetl e Iztaccíhuatl)
  incas:   cerca el valle del Urubamba y laderas de andenes con qolqas, llamas y campesinos; media el Huayna Picchu con
           su templo y las montañas del cañón entre nubes; lejos la cordillera nevada y el mar de nubes
  archivo: cerca estanterías gigantes con escaleras, mesas de lectura con velas y páginas sueltas; media pasillos de
           estanterías con pasarela y lámparas; lejos torres de estanterías colosales y un libro gigante flotando

Uso: blender -b --factory-startup --python Assets/Integrante3/Art/Herramientas~/fondos_integrante3.py -- --culture mayas
          [--size 2048] [--no-bake] [--out <carpeta>] [--no-blend]
"""
import math
import os
import random
import sys

import bpy

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import elementos_integrante3 as ei  # noqa: E402  (añade las culturas 5-8 a kits.py y carga elements.py)
import backdrops as bd  # noqa: E402  (skill del Integrante 4)
from kits import box, cone, join, rocky  # noqa: E402
from elements import cyl  # noqa: E402

ki, kits = ei.ki, ei.ki.kits
SEG = bd.SEG

bd.COLOURS.update({
    "mayas": dict(sand="#7A6040", water="#3E8C8A", rock="#8C8670", leaf="#2F6B35", leaf2="#3F8A44", leaf3="#1F4E2A",
                  trunk="#5A4632", salt="#E2DAC4", grass="#4A7434", maize="#C2B04C", red="#9E3B2C", jade="#2F8F6B"),
    "aztecas": dict(sand="#9C8A62", water="#3F7F96", rock="#6E5A50", leaf="#4E7A3A", leaf2="#6A8A40", leaf3="#3A6234",
                    trunk="#5A4030", salt="#EDE6D6", grass="#6E8C44", snow="#F2F4F8", mountain="#5E6470", tule="#8A9A48",
                    red="#A33A2C", blue="#2E6FA8", flower="#D9A030"),
    "incas": dict(sand="#8C7A58", water="#6F8E86", rock="#7E7A70", leaf="#4F7A3A", trunk="#5A4632", salt="#E8E2D2",
                  grass="#668A42", mountain="#6A6A70", snow="#F4F6FA", cloud="#F2F2F4", llama="#E8DCC8", llama2="#7A5A40"),
    "archivo": dict(sand="#3A2E28", water="#1A1626", rock="#2E2630", leaf="#3A3040", trunk="#3B2A1D", salt="#E2D6B8",
                    grass="#2A2230", floor="#1E1820", wood="#3B2A1D", wood2="#5A4030", book1="#6B2A24", book2="#2F4A36",
                    book3="#263552", book4="#5A3A22", book5="#8A6A34", page="#E2D6B8", candle="#E8E0C8", flame="#FFD27A"),
})
bd.FIGURE_COLOURS.update({
    "mayas": dict(skin="#7A4E32", cloth="#E8DFC8", straw="#C9A75E", clay="#A8643A", dark="#1E1A14", gold="#C99A2E"),
    "aztecas": dict(skin="#8A5536", cloth="#EEE8DA", straw="#C9A75E", clay="#A8643A", dark="#221A14", gold="#D9A72E"),
    "incas": dict(skin="#8A5A3C", cloth="#A8362A", straw="#B89A5A", clay="#A8643A", dark="#1E1A16", gold="#D9A72E"),
    "archivo": dict(skin="#B8A890", cloth="#3A3040", straw="#8A7A5A", clay="#6A4A3A", dark="#0E0A12", gold="#9B7BFF"),
})
NUEVAS = ("mayas", "aztecas", "incas", "archivo")
# build() de la skill pide colores extra por cultura (espuma y ondas del agua): los mismos tonos en los niveles 5-8
if hasattr(bd, "EXTRA_COLOURS"):
    bd.EXTRA_COLOURS.update({
        "mayas": dict(foam="#EAF2E6", ripple="#6FB5A8"), "aztecas": dict(foam="#F2F4F0", ripple="#7FB0C4"),
        "incas": dict(foam="#F4F4F0", ripple="#9AB8B0"), "archivo": dict(foam="#3A3446", ripple="#2A2438"),
    })


# ======================= piezas comunes =======================
def arbol_selva(M, x, y, z, h, rnd):
    """Árbol de selva (ceiba, chicozapote): tronco alto y copa de varias esferas en tres verdes."""
    parts = [cone(M["trunk"], 0.35 * h / 9, 0.18 * h / 9, h * 0.7, 7, x, y, z)]
    for k in range(rnd.randint(3, 5)):
        r = h * rnd.uniform(0.2, 0.3)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r,
                                              location=(x + rnd.uniform(-0.25, 0.25) * h, y + rnd.uniform(-0.2, 0.2) * h,
                                                        z + h * rnd.uniform(0.62, 0.85)))
        c = bpy.context.active_object
        c.scale = (1.0, 1.0, 0.7)
        c.data.materials.append(M[rnd.choice(("leaf", "leaf2", "leaf3"))])
        parts.append(c)
    return parts


def rampa(mat, ancho, x, y_pie, y_cima, z_cima, z0=0.0):
    """Escalinata como cuña: pie en (y_pie, z0) delante y cima en (y_cima, z_cima); la cara inclinada mira a -Y."""
    v = []
    for sx in (-1, 1):
        v += [(x + sx * ancho / 2, y_pie, z0), (x + sx * ancho / 2, y_cima, z0), (x + sx * ancho / 2, y_cima, z_cima)]
    f = [(0, 2, 1), (3, 4, 5), (0, 3, 5, 2), (0, 1, 4, 3), (1, 2, 5, 4)]
    me = bpy.data.meshes.new("rampa")
    me.from_pydata(v, [], f)
    me.materials.append(mat)
    o = bpy.data.objects.new("rampa", me)
    bpy.context.collection.objects.link(o)
    return o


def escalones(mat, ancho, x, y_pie, y_cima, z_cima, z0, n):
    """Líneas de los peldaños sobre la rampa (listones finos), para que se lea como escalera de lejos."""
    parts = []
    for k in range(1, n):
        t = k / n
        parts.append(box(mat, ancho * 1.01, 0.12, 0.08, x, y_pie + (y_cima - y_pie) * t - 0.04, z0 + (z_cima - z0) * t - 0.04))
    return parts


def piramide_maya(M, x, y, z, base, tiers, th, rnd, crest=True):
    """Templo-pirámide maya: cuerpos escalonados con talud, escalinata frontal, templo rojo con puerta y crestería."""
    parts = []
    for i in range(tiers):
        s = base * (1 - i * 0.62 / tiers)
        parts.append(box(M["stone"], s, s * 0.9, th * 0.78, x, y, z + i * th))
        parts.append(box(M["trim"], s * 0.96, s * 0.86, th * 0.22, x, y, z + i * th + th * 0.78))   # moldura
    cima = base * (1 - (tiers - 1) * 0.62 / tiers)
    H = z + tiers * th
    ancho = max(1.6, base * 0.18)
    y_pie, y_cima = y - base * 0.45 - th * 1.2, y - cima * 0.45
    parts.append(rampa(M["trim"], ancho, x, y_pie, y_cima, H, z))
    parts += escalones(M["stone"], ancho, x, y_pie, y_cima, H, z, tiers * 3)
    t = box(M["red"], cima * 0.78, cima * 0.62, th * 1.5, x, y + cima * 0.05, H)                   # templo
    parts += [t, box(M["dark"], cima * 0.18, 0.2, th * 0.9, x, y - cima * 0.27, H)]                  # puerta
    if crest:
        parts.append(box(M["red"], cima * 0.55, cima * 0.18, th * 1.6, x, y + cima * 0.22, H + th * 1.5))   # crestería
        for k in (-1, 0, 1):
            parts.append(box(M["jade"], cima * 0.08, 0.2, th * 0.4, x + k * cima * 0.15, y + cima * 0.12, H + th * 2.2))
    return parts


def figura(M, x, y, z, pose="stand", face=0.0, load=None, hat=False):
    return bd.figure(M, x, y, z, pose, face=face, hat=hat, load=load)


def canoa_lago(M, x, y, z, largo, remeros, rnd, face=0.0):
    """Canoa de un tronco (casco de esfera aplastada) con remeros de pie."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, radius=1.0, location=(x, y, z))
    c = bpy.context.active_object
    c.scale = (largo / 2, 0.45, 0.22)
    c.rotation_euler = (0, 0, face)
    c.data.materials.append(M["trunk"])
    parts = [c]
    for i in range(remeros):
        dx = (-largo * 0.25 + i * largo * 0.45) if remeros > 1 else 0.0
        px, py = x + dx * math.cos(face), y + dx * math.sin(face)
        parts += figura(M, px, py, z + 0.1, "pull" if i == 0 else "stand", face=face + math.pi / 2)
        remo = cyl(M["trunk"], 0.03, 2.0, 5, px + 0.35, py, z - 0.4)
        remo.rotation_euler = (0.4, 0, face)
        parts.append(remo)
    return parts


# ======================= Mayas =======================
def mayas(layer, M, rnd):
    P = []
    if layer == "near":  # milpa con campesinos, sacbé blanco, selva espesa detrás
        hill = bd.hills(M["grass"], SEG, 12, 0.8, 0, 11, 24)
        P.append(hill)
        g = lambda x, y: bd.ground(hill, x, y)
        for fila in range(5):  # milpa: hileras de maíz
            for i in range(16):
                x, y = -26 + i * 0.75 + rnd.uniform(-0.1, 0.1), 1.6 + fila * 0.7
                h = rnd.uniform(1.4, 2.0)
                P.append(cone(M["leaf2"], 0.12, 0.02, h, 4, x, y, g(x, y)))
                P.append(cone(M["maize"], 0.07, 0.0, 0.35, 4, x, y, g(x, y) + h * 0.75))
        for x, pose in ((-20.0, "hoe"), (-15.5, "bend"), (-11.0, "carry")):
            P += figura(M, x, 1.1, g(x, 1.1), pose, face=rnd.uniform(-0.6, 0.6), load="basket" if pose == "carry" else None)
        P.append(box(M["salt"], SEG, 2.2, 0.12, 0, 5.4, g(0, 5.4) - 0.02))                  # sacbé (camino blanco)
        for x in (2.0, 4.5):
            P += figura(M, x, 5.4, g(x, 5.4) + 0.1, "carry", face=math.pi / 2, load="basket")
        P.append(box(M["stone"], 0.9, 0.6, 2.6, 12, 4.2, g(12, 4.2)))                        # estela junto al camino
        P.append(box(M["red"], 0.95, 0.65, 0.3, 12, 4.2, g(12, 4.2) + 2.6))
        for i in range(14):  # selva al fondo de la tira
            x, y = -SEG / 2 + 2 + i * 4.3 + rnd.uniform(-1, 1), rnd.uniform(7.5, 11)
            P += arbol_selva(M, x, y, g(x, y), rnd.uniform(7, 11), rnd)
        for i in range(10):  # helechos y matas al pie
            x, y = rnd.uniform(-28, 28), rnd.uniform(6.5, 8)
            P.append(cone(M["leaf3"], 0.8, 0.0, 1.0, 5, x, y, g(x, y)))
    elif layer == "mid":  # ciudad maya entre la selva: plaza, dos pirámides, palacio y juego de pelota
        hill = bd.hills(M["grass"], SEG, 18, 1.5, 0, 12, 32)
        P.append(hill)
        g = lambda x, y: bd.ground(hill, x, y)
        P.append(box(M["salt"], 34, 9, 0.5, -2, 9, g(-2, 9) - 0.3))                           # plaza estucada
        P += piramide_maya(M, -12, 11, g(-12, 11), 11, 6, 1.5, rnd)
        P += piramide_maya(M, 12, 12, g(12, 12), 9, 5, 1.4, rnd)
        z = g(0, 13)
        P.append(box(M["stone"], 12, 4, 2.4, 0, 14, z))                                      # palacio
        P.append(box(M["red"], 12.2, 4.1, 0.6, 0, 14, z + 2.4))
        for k in range(6):
            P.append(box(M["dark"], 0.8, 0.2, 1.4, -5 + k * 2, 11.95, z + 0.3))
        for sx in (-1, 1):  # juego de pelota: dos taludes con su anillo
            xb = 24 + sx * 2.2
            P.append(box(M["stone"], 1.6, 8, 1.8, xb, 7, g(xb, 7)))
            bpy.ops.mesh.primitive_torus_add(major_radius=0.35, minor_radius=0.1, location=(xb - sx * 0.85, 7, g(xb, 7) + 1.4),
                                             rotation=(0, math.pi / 2, 0))
            P.append(bpy.context.active_object)
            P[-1].data.materials.append(M["jade"])
        for i in range(16):  # selva delante y entre los edificios
            x, y = -SEG / 2 + 1 + i * 3.8 + rnd.uniform(-1, 1), rnd.choice((rnd.uniform(1, 4), rnd.uniform(15, 18)))
            if abs(x + 12) < 6 and y > 8 or abs(x - 12) < 5 and y > 8:
                continue
            P += arbol_selva(M, x, y, g(x, y), rnd.uniform(6, 9), rnd)
        for x in (-4.0, -1.0, 3.0):
            P += figura(M, x, 7.5, g(x, 7.5), "stand", face=rnd.uniform(-0.6, 0.6))
    else:  # far: el gran templo sobre colinas cubiertas de selva
        hill = bd.hills(M["leaf3"], SEG, 24, 6.0, 0, 13, 40)
        P.append(hill)
        g = lambda x, y: bd.ground(hill, x, y)
        P += piramide_maya(M, 4, 14, g(4, 14) - 0.5, 12, 9, 2.0, rnd)                        # templo mayor de la ciudad
        P += piramide_maya(M, -16, 18, g(-16, 18) - 0.5, 8, 6, 1.6, rnd)
        for i in range(70):  # alfombra de copas sobre las colinas
            x, y = rnd.uniform(-29, 29), rnd.uniform(2, 23)
            if abs(x - 4) < 7 and abs(y - 14) < 7 or abs(x + 16) < 5 and abs(y - 18) < 5:
                continue
            r = rnd.uniform(1.4, 2.6)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=(x, y, g(x, y) + r * 0.3))
            c = bpy.context.active_object
            c.scale = (1, 1, 0.6)
            c.data.materials.append(M[rnd.choice(("leaf", "leaf2", "leaf3"))])
            P.append(c)
    return P


# ======================= Aztecas =======================
def chinampa(M, x, y, w, d, rnd):
    parts = [box(M["grass"], w, d, 0.5, x, y, -0.3)]
    for fila in range(int(d / 0.8)):  # surcos: maíz y flores de cempasúchil
        mat = M["leaf2"] if fila % 3 else M["flower"]
        for i in range(int(w / 0.7)):
            px, py = x - w / 2 + 0.4 + i * 0.7, y - d / 2 + 0.4 + fila * 0.8
            parts.append(cone(mat, 0.14, 0.0, rnd.uniform(0.5, 1.1), 4, px, py, 0.2))
    for i in range(int(w / 3.5) + 1):  # ahuejotes solo en el borde de atrás, para no tapar la ciudad
        px, py = x - w / 2 + 0.3 + i * 3.5, y + d / 2
        parts.append(cone(M["trunk"], 0.12, 0.08, 1.2, 5, px, py, 0.2))
        parts.append(cone(M["leaf"], 0.5, 0.05, rnd.uniform(3.2, 4.6), 6, px, py, 1.0))
    return parts


def casa_azteca(M, x, y, z, w, d, h):
    return [box(M["salt"], w, d, h, x, y, z), box(M["red"], w + 0.05, d + 0.05, 0.25, x, y, z + h - 0.5),
            box(M["dark"], 0.7, 0.1, 1.3, x, y - d / 2 - 0.02, z)]


def templo_mayor(M, x, y, z, base, tiers, th):
    """Pirámide de doble escalinata con los adoratorios de Tláloc (azul) y Huitzilopochtli (rojo) arriba."""
    parts = []
    for i in range(tiers):
        s = base * (1 - i * 0.55 / tiers)
        parts.append(box(M["stone"], s, s * 0.85, th * 0.8, x, y, z + i * th))
        parts.append(box(M["salt"], s * 0.97, s * 0.82, th * 0.2, x, y, z + i * th + th * 0.8))
    cima = base * (1 - (tiers - 1) * 0.55 / tiers)
    H = z + tiers * th
    for sx in (-1, 1):  # dos escalinatas con alfardas
        xe = x + sx * base * 0.17
        y_pie, y_cima = y - base * 0.42 - th * 1.5, y - cima * 0.42
        parts.append(rampa(M["trim"], base * 0.16, xe, y_pie, y_cima, H, z))
        parts += escalones(M["stone"], base * 0.16, xe, y_pie, y_cima, H, z, tiers * 3)
        mat = M["blue"] if sx < 0 else M["red"]
        parts.append(box(mat, cima * 0.38, cima * 0.55, th * 1.6, x + sx * cima * 0.24, y + cima * 0.05, H))
        parts.append(box(M["dark"], cima * 0.12, 0.2, th, x + sx * cima * 0.24, y - cima * 0.23, H))
        for k in range(4):  # almenas del techo
            parts.append(box(M["salt"], cima * 0.06, cima * 0.5, th * 0.3, x + sx * cima * 0.24 - cima * 0.13 + k * cima * 0.087, y + cima * 0.05, H + th * 1.6))
    return parts


def montana_nevada(M, x, y, r, h, nieve=0.3, alargado=1.0, roca=0.16, semilla=0, aristas=36, anillos=22, crater=0.0):
    """Montaña nevada de una sola malla de facetas (estilo low-poly de los fondos): ladera algo cóncava que acaba en punta,
    crestas y quebradas que bajan de la cima y un relieve suave de ruido; la nieve va pintada en sus propias caras
    (material 2) por encima de una línea de nieve irregular, con lenguas por las quebradas. Antes la nieve era un cono
    aparte y la roca, con su relieve, asomaba gris a través de él cerca de la cima. Con `crater` (fracción del radio) la
    cima queda truncada con un cráter hundido, como un volcán."""
    import bmesh
    from mathutils import noise, Vector
    rnd = random.Random(semilla * 7919 + int(x * 13) + int(y * 7))
    sem = Vector((rnd.uniform(0, 100), rnd.uniform(0, 100), rnd.uniform(0, 100)))
    n_cr = rnd.randint(4, 6)
    fase = rnd.uniform(0, 6.3)
    me = bpy.data.meshes.new("montana")
    bm = bmesh.new()
    anillo = []
    for i in range(anillos):
        t = i / anillos
        rad = r * ((1 - t) ** 1.15 * (1 - crater) + crater)
        fila = []
        for k in range(aristas):
            a = 2 * math.pi * k / aristas
            # crestas que bajan de la cima (más marcadas arriba) y ruido suave a escala de la montaña
            cresta = 0.5 + 0.5 * math.cos(n_cr * a + fase + 0.6 * math.sin(3 * t))
            q = Vector((math.cos(a) * 1.6, math.sin(a) * 1.6, t * 2.2)) + sem
            d = 1 + roca * (0.9 * noise.noise(q) + 0.7 * (cresta - 0.5) * (0.4 + t))
            fila.append(bm.verts.new((math.cos(a) * rad * d * alargado, math.sin(a) * rad * d, h * t * (1 + 0.03 * noise.noise(q * 2)))))
        anillo.append(fila)
    cima = bm.verts.new((0, 0, h - (r * crater * 0.8 if crater else 0)))   # el fondo del cráter, hundido
    for i in range(anillos - 1):
        for k in range(aristas):
            k2 = (k + 1) % aristas
            bm.faces.new((anillo[i][k], anillo[i][k2], anillo[i + 1][k2], anillo[i + 1][k]))
    for k in range(aristas):
        bm.faces.new((anillo[-1][k], anillo[-1][(k + 1) % aristas], cima))
    bm.faces.new(list(reversed(anillo[0])))
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) == 4], quad_method="BEAUTY")
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("montana", me)
    bpy.context.collection.objects.link(o)
    o.location = (x, y, -1)
    o.data.materials.append(M["mountain"])
    o.data.materials.append(M["snow"])
    # línea de nieve: ondulada alrededor del pico y con 3-5 quebradas por donde la nieve baja en lenguas
    f1, f2 = rnd.uniform(0, 6.3), rnd.uniform(0, 6.3)
    quebradas = [(rnd.uniform(0, 2 * math.pi), rnd.uniform(0.2, 0.45), rnd.uniform(0.07, 0.13)) for _ in range(rnd.randint(4, 6))]
    base = h * (1 - nieve)
    for pol in me.polygons:
        c = pol.center
        ang = math.atan2(c.y, c.x / alargado)
        z = base + h * nieve * (0.16 * math.sin(3 * ang + f1) + 0.08 * math.sin(7 * ang + f2))
        for qa, prof, ancho in quebradas:
            dd = math.atan2(math.sin(ang - qa), math.cos(ang - qa))
            z -= h * nieve * prof * math.exp(-(dd / ancho) ** 2)
        pol.material_index = 1 if c.z > z else 0
        if crater and anillos * aristas in pol.vertices:
            pol.material_index = 0                                    # el interior del cráter, roca oscura sin nieve
    return o


def volcan(M, x, y, r, h, nieve=0.3, alargado=1.0, crater=0.0):
    return [montana_nevada(M, x, y, r, h, nieve, alargado, semilla=int(h), crater=crater)]


def aztecas(layer, M, rnd):
    P = []
    if layer == "near":  # chinampas entre canales, tules y canoas con remeros
        P.append(box(M["water"], SEG, 14, 0.1, 0, 7, -0.1))
        for i in range(4):
            P += chinampa(M, -21 + i * 14 + rnd.uniform(-1, 1), 6.5 + rnd.uniform(-0.5, 0.5), 9, 4.5, rnd)
        for i in range(18):  # matas de tule a la orilla
            x, y = rnd.uniform(-29, 29), rnd.uniform(0.6, 2.2)
            for k in range(5):
                P.append(cone(M["tule"], 0.05, 0.0, rnd.uniform(1.0, 1.8), 3, x + rnd.uniform(-0.3, 0.3), y + rnd.uniform(-0.3, 0.3), -0.05))
        P += canoa_lago(M, -14, 2.8, 0.05, 4.0, 2, rnd)
        P += canoa_lago(M, 8, 3.2, 0.05, 3.5, 1, rnd, face=0.2)
        P += canoa_lago(M, 20, 10.5, 0.05, 4.0, 2, rnd, face=-0.1)
        P += figura(M, -20, 6.5, 0.2, "bend", face=0.3)
        P += figura(M, 7, 6.7, 0.2, "hoe", face=-0.4)
    elif layer == "mid":  # ciudad blanca sobre el lago: calzada, casas, templo de Ehécatl y acueducto
        P.append(box(M["water"], SEG, 20, 0.1, 0, 10, -0.1))
        P.append(box(M["salt"], 30, 9, 0.6, -6, 11, -0.2))                                  # isla de la ciudad
        for i in range(9):
            P += casa_azteca(M, -19 + i * 3.2 + rnd.uniform(-0.3, 0.3), 8.5 + (i % 2) * 3.5, 0.4, 2.6, 2.4, rnd.uniform(1.8, 2.6))
        z = 0.4
        P += [cyl(M["stone"], 2.4, 0.8, 24, 10, 12, z), cyl(M["salt"], 1.8, 2.6, 24, 10, 12, z + 0.8),   # templo de Ehécatl
              cone(M["straw"], 2.3, 0.1, 2.4, 20, 10, 12, z + 3.4)]
        P.append(rampa(M["trim"], 1.4, 10, 8.4, 9.8, z + 0.8, z))
        P.append(box(M["sand"], 3, 20, 0.4, 20, 10, -0.1))                                   # calzada hacia el fondo
        for k in range(4):
            P += figura(M, 20 + rnd.uniform(-0.6, 0.6), 3 + k * 4, 0.3, "carry", face=0.0, load="basket" if k % 2 else "pole")
        for i in range(12):  # acueducto de Chapultepec sobre pilares
            x = -28 + i * 2.5
            P.append(box(M["stone"], 0.5, 0.6, 2.2, x, 17, -0.1))
        P.append(box(M["trim"], 30, 0.9, 0.5, -14.5, 17, 2.1))
        P += canoa_lago(M, 2, 3.5, 0.05, 3.5, 1, rnd, face=0.3)
    else:  # far: Templo Mayor, recinto sagrado y los volcanes nevados
        P.append(box(M["water"], SEG, 40, 0.1, 0, 20, -0.1))
        P.append(box(M["salt"], 36, 14, 0.8, -4, 12, -0.3))
        P += templo_mayor(M, -4, 13, 0.5, 14, 4, 2.2)
        for i in range(10):
            P += casa_azteca(M, -20 + i * 3.6, 7 + (i % 3) * 1.5, 0.5, 3, 2.6, rnd.uniform(2, 3))
        P += volcan(M, -18, 34, 11, 16, 0.32, crater=0.1)                                                # Popocatépetl
        P += volcan(M, 14, 36, 8, 10, 0.25, alargado=2.2)                                     # Iztaccíhuatl ("la mujer dormida")
        P.append(bd.hills(M["rock"], SEG, 10, 4.0, 22, 14, 32))                              # sierra al pie de los volcanes
    return P


# ======================= Incas =======================
# El camino del nivel 7 va por la cresta de Machu Picchu: el paisaje arranca en el fondo del valle del Urubamba (unos
# 30 m más abajo, ver Ambientes en el constructor) y sube en laderas de andenes hasta la altura del camino.
def llama(M, x, y, z, face=0.0, color="llama"):
    from mathutils import Matrix
    w = Matrix.Translation((x, y, z)) @ Matrix.Rotation(face, 4, "Z")
    parts = []
    cuerpo = box(M[color], 0.9, 0.38, 0.45, 0, 0, 0.75)
    parts.append(cuerpo)
    parts.append(box(M[color], 0.18, 0.18, 0.7, 0.4, 0, 1.0))                                   # cuello
    parts.append(box(M[color], 0.3, 0.16, 0.16, 0.5, 0, 1.68))                                  # cabeza
    for sx in (-0.33, 0.33):
        for sy in (-0.12, 0.12):
            parts.append(box(M[color], 0.08, 0.08, 0.75, sx, sy, 0))                            # patas
    bpy.context.view_layer.update()
    for o in parts:
        o.matrix_world = w @ o.matrix_world
    return parts


def qolqa(M, x, y, z):
    """Depósito circular de piedra con techo cónico de ichu."""
    return [cyl(M["stone"], 0.55, 1.2, 12, x, y, z), cone(M["straw"], 0.75, 0.05, 1.0, 12, x, y, z + 1.2)]


def casa_inca(M, x, y, z, w=3.2, d=2.4):
    """Casa de piedra con muros de doble agua y techo de ichu, puerta trapezoidal oscura."""
    return [box(M["stone"], w, d, 1.9, x, y, z), cone(M["straw"], w * 0.75, 0.05, 1.4, 4, x, y, z + 1.9, twist=math.pi / 4),
            box(M["dark"], 0.55, 0.1, 1.1, x, y - d / 2 - 0.02, z)]


def andenes(M, x0, x1, pasos, alto, fondo, rnd, y0=0.0, z0=0.0):
    """Ladera de andenes: escalones de muro de piedra con la cara de arriba verde. Devuelve (partes, alturas)."""
    parts, alturas = [], []
    for k in range(pasos):
        z = z0 + (k + 1) * alto
        y = y0 + k * fondo
        a = x0 + rnd.uniform(-0.6, 0.6)
        b = x1 + rnd.uniform(-0.6, 0.6)
        parts.append(box(M["stone"], b - a, fondo + 0.02, z - z0 - 0.15, (a + b) / 2, y + fondo / 2, z0))
        parts.append(box(M["grass"], b - a, fondo + 0.02, 0.15, (a + b) / 2, y + fondo / 2, z - 0.15))
        alturas.append((y + fondo / 2, z))
    return parts, alturas


def nubes(M, n, x0, x1, y0, y1, z0, z1, r0, r1, rnd):
    parts = []
    for _ in range(n):
        x, y, z = rnd.uniform(x0, x1), rnd.uniform(y0, y1), rnd.uniform(z0, z1)
        for k in range(3):
            r = rnd.uniform(r0, r1)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=(x + k * r * 0.9, y + rnd.uniform(-r, r) * 0.3, z))
            c = bpy.context.active_object
            c.scale = (1.4, 1.0, 0.45)
            c.data.materials.append(M["cloud"])
            parts.append(c)
    return parts


def incas(layer, M, rnd):
    P = []
    if layer == "near":  # valle y laderas de andenes hasta la altura del camino, con qolqas, llamas y campesinos
        P.append(box(M["grass"], SEG, 4, 0.2, 0, 2, 0))                                    # fondo del valle
        P.append(box(M["water"], SEG, 1.6, 0.25, 0, 1.0, 0))                                # el Urubamba
        for i in range(10):  # piedras del río
            r = box(M["rock"], rnd.uniform(0.6, 1.4), rnd.uniform(0.5, 1), rnd.uniform(0.3, 0.7), rnd.uniform(-29, 29), rnd.uniform(0.3, 2.0), 0)
            rocky(r, 0.15, 2)
            P.append(r)
        tramos = [(-30, -9), (-9, 10), (10, 30)]
        for t, (a, b) in enumerate(tramos):
            pasos = 16 - t * 2
            parts, alt = andenes(M, a, b, pasos, 1.15, 1.15, rnd, y0=4.0)
            P += parts
            for k in (pasos - 2, pasos - 6, pasos - 10):  # vida en los andenes de arriba
                y, z = alt[k]
                xm = (a + b) / 2 + rnd.uniform(-5, 5)
                if k == pasos - 2:
                    P += qolqa(M, xm - 4, y + 0.1, z)
                    P += qolqa(M, xm - 1, y + 0.1, z)
                elif k == pasos - 6:
                    P += llama(M, xm, y, z, face=rnd.uniform(0, 6.28))
                    P += llama(M, xm + 2.2, y, z, face=rnd.uniform(0, 6.28), color="llama2")
                else:
                    P += bd.figure(M, xm, y, z, "hoe", face=rnd.uniform(-0.5, 0.5))
                    P += bd.figure(M, xm + 1.5, y, z, "carry", face=rnd.uniform(-0.5, 0.5), load="basket")
        # roca viva entre los tramos
        for x in (-9.0, 10.0):
            r = cone(M["rock"], 3.0, 1.2, 17, 7, x, 9, 0)
            rocky(r, 0.5, 4)
            P.append(r)
    elif layer == "mid":  # el Huayna Picchu y las montañas del cañón, con el templo arriba y nubes bajas
        P.append(bd.hills(M["grass"], SEG, 18, 8.0, 0, 21, 32))
        hp = cone(M["rock"], 9, 1.8, 34, 12, -6, 12, 0)                                     # Huayna Picchu (pan de azúcar)
        rocky(hp, 1.0, 4)
        P.append(hp)
        for k in range(6):  # andenes colgados de su ladera
            r = 6.5 - k * 0.8
            P.append(cyl(M["grass"], r, 0.5, 16, -6, 12 - 0.5, 14 + k * 3))
        P += casa_inca(M, -6, 12, 34)
        for x, y, r, h in ((14, 14, 8, 22), (26, 10, 6, 16), (-24, 14, 7, 20)):
            m = cone(M["rock"], r, 1.0, h, 10, x, y, 0)
            rocky(m, 0.8, 4)
            P.append(m)
            P.append(cone(M["grass"], r * 0.9, r * 0.3, h * 0.45, 10, x, y - 0.6, 0))      # verde de la base
        P += nubes(M, 6, -28, 28, 4, 16, 9, 15, 1.5, 3.0, rnd)
    else:  # far: cordillera nevada (Salkantay) y mar de nubes
        for x, y, r, h, nieve in ((-20, 20, 14, 34, 0.35), (-2, 26, 18, 44, 0.4), (18, 22, 13, 30, 0.3), (30, 28, 10, 24, 0.25)):
            P.append(montana_nevada(M, x, y, r, h, nieve, semilla=int(h)))
        P.append(bd.hills(M["grass"], SEG, 14, 6.0, 0, 22, 32))
        P += nubes(M, 10, -30, 30, 2, 22, 5, 12, 2.0, 3.6, rnd)
    return P


# ======================= Archivo =======================
# El Archivo de El Olvido no tiene cielo: estanterías gigantes que se pierden en la oscuridad violeta.
# Miles de lomos de libro: se acumulan en una sola malla (Lote) en vez de crear un objeto por caja con bpy.ops.
class Lote:
    CARAS = ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))
    ESQ = ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1), (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1))

    def __init__(self):
        self.v, self.f, self.mi, self.mats = [], [], [], []

    def caja(self, mat, sx, sy, sz, cx=0.0, cy=0.0, z0=0.0, rot=None):
        from mathutils import Euler, Vector
        if mat not in self.mats:
            self.mats.append(mat)
        k, n = self.mats.index(mat), len(self.v)
        r = Euler(rot).to_matrix() if rot else None
        c = Vector((cx, cy, z0 + sz / 2))
        for e in self.ESQ:
            q = Vector((e[0] * sx / 2, e[1] * sy / 2, e[2] * sz / 2))
            self.v.append(tuple(c + (r @ q if r else q)))
        for cara in self.CARAS:
            self.f.append(tuple(n + i for i in cara))
            self.mi.append(k)

    def objeto(self, nombre):
        me = bpy.data.meshes.new(nombre)
        me.from_pydata(self.v, [], self.f)
        for m in self.mats:
            me.materials.append(m)
        me.polygons.foreach_set("material_index", self.mi)
        me.update()
        o = bpy.data.objects.new(nombre, me)
        bpy.context.collection.objects.link(o)
        return o


def estanteria_grande(L, M, x, y, z, w, d, h, rnd, baldas=None, escalera=False):
    """Estantería gigante de una cara (mira a -Y) con lomos de colores, baldas y remate."""
    L.caja(M["wood"], w, d, h, x, y + d * 0.1, z)
    baldas = baldas or max(3, int(h / 1.6))
    paso = (h - 0.6) / baldas
    lomos = ("book1", "book2", "book3", "book4", "book5")
    for b in range(baldas):
        zb = z + 0.3 + b * paso
        L.caja(M["wood2"], w, 0.25, 0.12, x, y - d / 2 + 0.1, zb)
        xx = x - w / 2 + 0.15
        while xx < x + w / 2 - 0.25:  # lomos en relieve hacia el frente
            g = rnd.uniform(0.12, 0.35)
            alto = rnd.uniform(0.6, 0.9) * (paso - 0.15)
            mat = M["page"] if rnd.random() < 0.04 else M[rnd.choice(lomos)]
            L.caja(mat, g, 0.2, alto, xx + g / 2, y - d / 2 + 0.05, zb + 0.12)
            xx += g + rnd.uniform(0.0, 0.05)
    L.caja(M["wood2"], w + 0.4, d + 0.3, 0.4, x, y + d * 0.1, z + h)                         # cornisa
    if escalera:  # escalera de mano apoyada
        for sx in (-0.3, 0.3):
            L.caja(M["wood2"], 0.08, 0.08, h * 0.7, x + w * 0.2 + sx, y - d / 2 - 0.6, z, rot=(math.radians(-8), 0, 0))
        for k in range(int(h * 0.7 / 0.5)):
            L.caja(M["wood2"], 0.6, 0.06, 0.06, x + w * 0.2, y - d / 2 - 0.6 + k * 0.07, z + 0.3 + k * 0.5)


def pagina_suelta(L, M, x, y, z, rnd):
    L.caja(M["page"], 0.5, 0.7, 0.02, x, y, z, rot=(rnd.uniform(-0.8, 0.8), rnd.uniform(-0.8, 0.8), rnd.uniform(0, 6.28)))


def archivo(layer, M, rnd):
    L = Lote()
    P = []
    if layer == "near":  # primera fila de estanterías con escaleras, mesas de lectura con velas y montones de libros
        L.caja(M["floor"], SEG, 14, 0.1, 0, 7, -0.1)
        x = -SEG / 2
        while x < SEG / 2 - 1:
            w = rnd.uniform(5, 8)
            estanteria_grande(L, M, x + w / 2, 9, 0, w - 0.3, 1.6, rnd.uniform(9, 13), rnd, escalera=rnd.random() < 0.4)
            x += w
        for i in range(6):  # mesas de lectura con una vela
            xm = -26 + i * 10 + rnd.uniform(-1.5, 1.5)
            L.caja(M["wood2"], 2.4, 1.2, 0.1, xm, 4, 0.8)
            for sx in (-1.1, 1.1):
                for sy in (-0.5, 0.5):
                    L.caja(M["wood2"], 0.1, 0.1, 0.8, xm + sx, 4 + sy, 0)
            L.caja(M["page"], 0.6, 0.45, 0.04, xm - 0.4, 4, 0.9)
            P += [cyl(M["candle"], 0.05, 0.3, 6, xm + 0.8, 4.2, 0.9), cone(M["flame"], 0.05, 0.0, 0.14, 5, xm + 0.8, 4.2, 1.2)]
            for k in range(rnd.randint(2, 5)):  # montón de libros en el suelo
                L.caja(M[rnd.choice(("book1", "book2", "book3", "book4"))], 0.5, 0.36, 0.12, xm + 2, 3 + rnd.uniform(-0.1, 0.1), k * 0.12)
        for _ in range(14):
            pagina_suelta(L, M, rnd.uniform(-29, 29), rnd.uniform(1, 8), rnd.uniform(1, 9), rnd)
    elif layer == "mid":  # pasillos de estanterías con pasarela, barandilla y lámparas colgantes
        L.caja(M["floor"], SEG, 20, 0.1, 0, 10, -0.1)
        for fila, y in enumerate((6, 13)):
            x = -SEG / 2
            while x < SEG / 2 - 1:
                w = rnd.uniform(6, 10)
                estanteria_grande(L, M, x + w / 2, y, 0, w - 0.4, 2.0, rnd.uniform(14, 20) + fila * 4, rnd, baldas=10)
                x += w
        L.caja(M["wood2"], SEG, 1.4, 0.3, 0, 4.6, 9)                                            # pasarela
        for i in range(16):
            L.caja(M["wood2"], 0.08, 0.08, 1.0, -SEG / 2 + 2 + i * 3.8, 4.0, 9.3)              # barandilla
        L.caja(M["wood2"], SEG, 0.08, 0.08, 0, 4.0, 10.3)
        for i in range(5):  # lámparas colgantes
            xl = -24 + i * 12
            L.caja(M["wood2"], 0.04, 0.04, 6, xl, 3, 16)
            P.append(cone(M["flame"], 0.5, 0.2, 0.6, 8, xl, 3, 15.4))
        for _ in range(18):
            pagina_suelta(L, M, rnd.uniform(-29, 29), rnd.uniform(2, 12), rnd.uniform(3, 18), rnd)
    else:  # far: torres de estanterías colosales con puentes y un libro gigante flotando
        L.caja(M["floor"], SEG, 40, 0.1, 0, 20, -0.1)
        for i in range(7):
            xt = -27 + i * 9 + rnd.uniform(-1.5, 1.5)
            yt = rnd.uniform(10, 26)
            h = rnd.uniform(28, 46)
            estanteria_grande(L, M, xt, yt, 0, rnd.uniform(5, 8), 5, h, rnd, baldas=16)
            if i % 2 == 0 and i < 6:  # puente hacia la siguiente torre
                L.caja(M["wood2"], 9.5, 1.2, 0.3, xt + 4.5, yt - 1, h * 0.6)
        L.caja(M["book1"], 14, 10, 1.2, 4, 30, 38, rot=(0.3, 0.15, 0.4))                       # libro gigante flotando
        L.caja(M["page"], 13.4, 9.4, 0.9, 4, 30, 38.15, rot=(0.3, 0.15, 0.4))
        for _ in range(24):
            pagina_suelta(L, M, rnd.uniform(-29, 29), rnd.uniform(4, 30), rnd.uniform(6, 40), rnd)
    return [L.objeto("archivo_lote_" + layer)] + P


_build_layer_skill = bd.build_layer


def build_layer(culture, layer, M):
    if culture not in NUEVAS:
        return _build_layer_skill(culture, layer, M)
    rnd = random.Random(sum(map(ord, culture + layer)))
    P = {"mayas": mayas, "aztecas": aztecas, "incas": incas, "archivo": archivo}[culture](layer, M, rnd)
    return join(P, f"{culture}_bg_{layer}", bevel=0)


bd.build_layer = build_layer

if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    cultura = a[a.index("--culture") + 1]
    if cultura not in NUEVAS:
        raise SystemExit("cultura sin paisaje todavía: " + cultura + " (" + ", ".join(NUEVAS) + ")")
    salida = a[a.index("--out") + 1] if "--out" in a else os.path.join(ki.REPO, "Assets", "Integrante3", "Art", ki.CARPETAS[cultura])
    blends = "" if "--no-blend" in a else os.path.join(ki.REPO, "Assets", "Integrante3", "Art", "BlenderSource~")
    size = int(a[a.index("--size") + 1]) if "--size" in a else kits.BAKE_SIZE
    print("FONDOS_OK", bd.build(cultura, salida, blends, bake="--no-bake" not in a, size=size))
