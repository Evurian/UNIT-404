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
})
bd.FIGURE_COLOURS.update({
    "mayas": dict(skin="#7A4E32", cloth="#E8DFC8", straw="#C9A75E", clay="#A8643A", dark="#1E1A14", gold="#C99A2E"),
    "aztecas": dict(skin="#8A5536", cloth="#EEE8DA", straw="#C9A75E", clay="#A8643A", dark="#221A14", gold="#D9A72E"),
})
NUEVAS = ("mayas", "aztecas")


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


def volcan(M, x, y, r, h, nieve=0.3, alargado=1.0, rnd=None):
    v = cone(M["mountain"], r, r * 0.12, h, 16, x, y, -0.5)
    v.scale = (alargado, 1, 1)
    rocky(v, h * 0.04, 4)
    cap = cone(M["snow"], r * 0.12 + r * nieve * 0.9, r * 0.1, h * nieve, 16, x, y, -0.5 + h * (1 - nieve) - 0.05)
    cap.scale = (alargado, 1, 1)
    return [v, cap]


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
        P += volcan(M, -18, 34, 11, 16, 0.32)                                                  # Popocatépetl
        P += volcan(M, 14, 36, 8, 10, 0.25, alargado=2.2)                                     # Iztaccíhuatl ("la mujer dormida")
        P.append(bd.hills(M["rock"], SEG, 10, 4.0, 22, 14, 32))                              # sierra al pie de los volcanes
    return P


_build_layer_skill = bd.build_layer


def build_layer(culture, layer, M):
    if culture not in NUEVAS:
        return _build_layer_skill(culture, layer, M)
    rnd = random.Random(sum(map(ord, culture + layer)))
    P = mayas(layer, M, rnd) if culture == "mayas" else aztecas(layer, M, rnd)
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
