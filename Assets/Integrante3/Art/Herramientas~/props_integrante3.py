"""Props de cultura de los niveles 5 a 8 (Integrante 3) con la skill unit404-niveles-blender del Integrante 4, SIN
editarla: importa elementos_integrante3 (culturas en kits.py) y su props.py, añade a sus tablas (NOMINAL, SETS, GLOWS,
PLANT, BUILDERS) los props de cada cultura y llama a su build(): mismo horneado, misma comprobación de tamaño
(PROPS_BAD_FIT) y misma exportación FBX.

Convención de props.py: cada prop tiene la base en el origen (centro de su huella, en el suelo), mira a -Y en Blender
(-Z en Unity, hacia el camino) y mide NOMINAL (ejes de Unity: ancho x, alto y, fondo z). El constructor
(ConstructorNiveles.Props) los coloca como bloques sólidos al borde del camino y en puertas, y Vestir los viste.
  mayas:   incensario (brilla), altar redondo, trono jaguar, vasijas, columna serpiente emplumada, dintel de glifos
  aztecas: chac mool, brasero (brilla), piedra del Sol, maguey, cabeza de serpiente, guerrero águila, dintel
  incas:   Intihuatana, qolqa, aríbalos, brasero (brilla), llama, jamba trapezoidal, dintel monolítico
  archivo: pila de libros, tintero con pluma (brilla), candelabro (brilla), globo terráqueo, baúl de pergaminos,
           columna de libros, dintel libro

Uso: blender -b --factory-startup --python Assets/Integrante3/Art/Herramientas~/props_integrante3.py -- --culture mayas
          [--size 1024] [--no-bake] [--only incensario,altar] [--out <carpeta>] [--no-blend]
"""
import math
import os
import random
import sys

import bpy

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import elementos_integrante3 as ei  # noqa: E402  (añade las culturas 5-8 a kits.py y carga elements.py)
import props as pr  # noqa: E402  (skill del Integrante 4)
from kits import box, cone, rocky  # noqa: E402
from elements import cyl  # noqa: E402

ki, kits = ei.ki, ei.ki.kits

# Tamaño de juego (ancho, alto, fondo en Unity): igual que PropTam en ConstructorNiveles.
pr.NOMINAL.update({
    # Mayas
    "incensario": (1.0, 1.5, 1.0), "altarmaya": (1.8, 1.0, 1.8), "jaguar": (1.2, 1.55, 2.3), "vasijas": (1.6, 1.2, 1.4),
    "serpiente": (1.4, 4.5, 1.6), "dintelmaya": (8.4, 1.4, 1.4),
    # Aztecas
    "chacmool": (1.1, 1.2, 2.0), "brasero": (1.2, 1.6, 1.2), "piedrasol": (2.6, 2.9, 0.7), "maguey": (2.0, 1.2, 2.0),
    "cabezaserpiente": (1.4, 1.4, 2.0), "aguila": (1.2, 3.4, 1.2), "dintelazteca": (8.4, 1.4, 1.4),
    # Incas
    "intihuatana": (1.8, 2.2, 1.8), "qolqa": (2.4, 3.0, 2.4), "aribalos": (1.4, 1.4, 1.2), "braseroinca": (1.0, 1.4, 1.0),
    "llama": (0.6, 2.05, 1.4), "jambainca": (1.4, 4.0, 1.4), "dintelinca": (8.4, 1.2, 1.4),
    # Archivo
    "pilalibros": (1.4, 1.6, 1.2), "tintero": (1.0, 1.7, 1.0), "candelabro": (0.8, 2.2, 0.8), "globo": (1.0, 2.0, 1.0),
    "baul": (1.65, 1.4, 1.0), "columnalibros": (1.3, 4.6, 1.3), "dintellibro": (9.0, 1.4, 1.6),
})
pr.SETS.update({
    "mayas": ["incensario", "altarmaya", "jaguar", "vasijas", "serpiente", "dintelmaya"],
    "aztecas": ["chacmool", "brasero", "piedrasol", "maguey", "cabezaserpiente", "aguila", "dintelazteca"],
    "incas": ["intihuatana", "qolqa", "aribalos", "braseroinca", "llama", "jambainca", "dintelinca"],
    "archivo": ["pilalibros", "tintero", "candelabro", "globo", "baul", "columnalibros", "dintellibro"],
})
pr.GLOWS.update({"incensario", "brasero", "braseroinca", "tintero", "candelabro"})
_base = dict(pr.PLANT["china"], salt="#EDE6D6")
pr.PLANT.update({
    "mayas": dict(_base, leaf="#3F7A3A", clay="#A8643A", red="#9E3B2C", jade="#2F8F6B", gold="#C99A2E", paint="#2B2018"),
    "aztecas": dict(_base, leaf="#5E8A50", clay="#A8643A", red="#A33A2C", jade="#21A0B0", gold="#D9A72E", paint="#2B2018"),
    "incas": dict(_base, leaf="#668A42", clay="#B06A3C", red="#A8362A", jade="#3E9E73", gold="#D9A72E", paint="#2B2018"),
    "archivo": dict(_base, leaf="#3A3040", clay="#5A4030", red="#6B2A24", jade="#2F4A36", gold="#B8963A", paint="#1A1626"),
})
size = pr.size


# ======================= Mayas =======================
def incensario(c, M):
    """Incensario de barro con cara del dios y brasas de copal arriba."""
    w, d, h = size("incensario")
    return [box(M["stone"], 0.8, 0.8, 0.2), cone(M["clay"], 0.32, 0.38, 0.9, 14, base_z=0.2),
            box(M["red"], 0.36, 0.08, 0.36, 0, -0.36, 0.55), box(M["paint"], 0.24, 0.05, 0.06, 0, -0.4, 0.7),   # cara
            cone(M["clay"], 0.38, 0.46, 0.18, 14, base_z=1.1), cone(M["glow"], 0.36, 0.0, 0.22, 10, base_z=1.28)]


def altarmaya(c, M):
    """Altar redondo de piedra con una banda de glifos y la cara de un dios."""
    w, d, h = size("altarmaya")
    parts = [cyl(M["stone"], w / 2, h * 0.8, 20), cyl(M["trim"], w / 2 * 0.96, h * 0.2, 20, base_z=h * 0.8)]
    for k in range(8):
        a = k * math.pi / 4
        g = box(M["trim"], 0.3, 0.06, 0.28, (w / 2 - 0.01) * math.cos(a), (w / 2 - 0.01) * math.sin(a), 0.3)
        g.rotation_euler = (0, 0, a + math.pi / 2)
        parts.append(g)
    return parts


def jaguar(c, M):
    """Trono jaguar rojo con manchas de jade (como el de Chichén Itzá), mira a -Y."""
    w, d, h = size("jaguar")
    parts = [box(M["stone"], w, d, 0.2), box(M["red"], w * 0.7, d * 0.75, 0.6, 0, 0.1, 0.8)]          # cuerpo
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(box(M["red"], 0.18, 0.18, 0.6, sx * w * 0.25, sy * d * 0.28, 0.2))       # patas
    parts += [box(M["red"], w * 0.55, 0.55, 0.5, 0, -d * 0.3, 0.95),                              # cabeza
              box(M["paint"], 0.12, 0.05, 0.1, -0.13, -d * 0.3 - 0.28, 1.2), box(M["paint"], 0.12, 0.05, 0.1, 0.13, -d * 0.3 - 0.28, 1.2),
              box(M["red"], 0.12, 0.12, 0.08, -0.2, -d * 0.3, 1.45), box(M["red"], 0.12, 0.12, 0.08, 0.2, -d * 0.3, 1.45)]   # orejas
    rnd = random.Random(5)
    for _ in range(9):  # manchas de jade
        parts.append(box(M["jade"], 0.1, 0.1, 0.03, rnd.uniform(-0.3, 0.3), rnd.uniform(-0.4, 0.6), 1.4))
    parts.append(box(M["red"], 0.08, 0.5, 0.08, 0, d * 0.3, 0.95))                               # cola
    return parts


def vasijas(c, M):
    """Grupo de vasijas pintadas (rojo y crema con banda negra)."""
    parts = []
    for x, y, r, h, mat in ((-0.45, 0.1, 0.32, 1.1, "clay"), (0.35, -0.2, 0.28, 0.85, "red"), (0.4, 0.4, 0.22, 0.6, "clay")):
        parts += [cone(M[mat], r * 0.7, r, h * 0.55, 12, x, y, 0), cone(M[mat], r, r * 0.55, h * 0.45, 12, x, y, h * 0.55),
                  cyl(M["paint"], r * 1.01, 0.06, 12, x, y, h * 0.5)]
    return parts


def serpiente(c, M):
    """Columna de serpiente emplumada (Kukulkán): cabeza abajo mirando a -Y, cuerpo vertical, cascabel arriba."""
    w, d, h = size("serpiente")
    parts = [box(M["stone"], w, d, 0.25)]
    parts.append(box(M["trim"], 1.1, 1.3, 0.8, 0, -0.1, 0.25))                                   # cabeza
    parts += [box(M["red"], 0.9, 0.12, 0.25, 0, -0.78, 0.4), box(M["paint"], 0.16, 0.06, 0.14, -0.28, -0.76, 0.85),
              box(M["paint"], 0.16, 0.06, 0.14, 0.28, -0.76, 0.85)]                               # fauces y ojos
    parts.append(cone(M["stone"], 0.5, 0.42, h - 1.85, 10, 0, 0.1, 1.05))                        # cuerpo
    for k in range(5):  # plumas en anillos
        parts.append(cyl(M["jade"], 0.52 - k * 0.015, 0.12, 10, 0, 0.1, 1.4 + k * 0.55))
    parts.append(box(M["trim"], w * 0.95, d * 0.9, 0.6, 0, 0, h - 0.8))                           # capitel (cascabel)
    parts.append(box(M["red"], w * 0.97, d * 0.92, 0.2, 0, 0, h - 0.2))
    return parts


def dintelmaya(c, M):
    """Dintel de piedra con banda de glifos rojos y jade (cruza el camino sobre dos columnas)."""
    w, d, h = size("dintelmaya")
    parts = [box(M["stone"], w, d, h * 0.7), box(M["red"], w, d * 1.0, h * 0.3, 0, 0, h * 0.7)]
    for k in range(10):
        x = -w / 2 + 0.6 + k * (w - 1.2) / 9
        parts += [box(M["trim"], 0.42, 0.05, 0.42, x, -d / 2, 0.25), box(M["jade"], 0.18, 0.04, 0.18, x, -d / 2 - 0.02, 0.37)]
    return parts


# ======================= Aztecas =======================
def chacmool(c, M):
    """Chac mool: figura recostada con la cabeza girada hacia -Y y el plato sobre el vientre."""
    w, d, h = size("chacmool")
    s = M["stone"]
    parts = [box(s, w, d, 0.2), box(s, 0.7, 0.8, 0.35, 0, 0.45, 0.2),                             # cadera
             box(s, 0.65, 0.5, 0.55, 0, -0.15, 0.3),                                             # torso inclinado
             box(s, 0.5, 0.45, 0.42, 0, -0.6, 0.62)]                                             # cabeza
    for sx in (-0.22, 0.22):
        parts += [box(s, 0.2, 0.2, 0.7, sx, 0.6, 0.35), box(s, 0.22, 0.6, 0.18, sx, 0.75, 0.2)]    # rodillas y piernas
    parts += [cyl(M["trim"], 0.24, 0.08, 14, 0, 0.0, 0.85), cyl(M["red"], 0.18, 0.04, 14, 0, 0.0, 0.93)]   # plato
    parts += [box(M["paint"], 0.1, 0.04, 0.08, -0.12, -0.83, 0.8), box(M["paint"], 0.1, 0.04, 0.08, 0.12, -0.83, 0.8)]
    return parts


def brasero(c, M):
    """Brasero de barro con la cara de Tláloc (anteojeras y colmillos) y fuego turquesa."""
    w, d, h = size("brasero")
    return [box(M["stone"], w, d, 0.25), cone(M["clay"], 0.45, 0.52, 1.0, 16, base_z=0.25),
            cyl(M["jade"], 0.16, 0.06, 12, -0.17, -0.5, 0.8, axis="Y"), cyl(M["jade"], 0.16, 0.06, 12, 0.17, -0.5, 0.8, axis="Y"),
            box(M["salt"], 0.06, 0.06, 0.18, -0.08, -0.52, 0.45), box(M["salt"], 0.06, 0.06, 0.18, 0.08, -0.52, 0.45),
            cone(M["clay"], 0.52, 0.6, 0.15, 16, base_z=1.25), cone(M["glow"], 0.5, 0.0, 0.2, 12, base_z=1.4)]


def piedrasol(c, M):
    """Piedra del Sol sobre su base: disco con anillos, rayos y la cara de Tonatiuh en el centro, mira a -Y."""
    w, d, h = size("piedrasol")
    r = w / 2 * 0.98
    z = h - r
    parts = [box(M["stone"], w * 0.8, d, 0.35)]
    disco = cyl(M["stone"], r, d * 0.6, 40, 0, 0, z, axis="Y")
    disco.location = (0, 0, z)
    parts.append(disco)
    for k, (rr, mat) in enumerate(((r * 0.85, "trim"), (r * 0.62, "stone"), (r * 0.42, "trim"), (r * 0.2, "red"))):
        a = cyl(M[mat], rr, 0.06, 40, 0, 0, z, axis="Y")
        a.location = (0, -d * 0.3 - 0.02 - k * 0.02, z)
        parts.append(a)
    for k in range(8):  # rayos
        ang = k * math.pi / 4
        rayo = box(M["jade"], 0.12, 0.06, r * 0.22, (r * 0.52) * math.sin(ang), -d * 0.3 - 0.03, z + (r * 0.52) * math.cos(ang) - r * 0.11)
        rayo.rotation_euler = (0, ang, 0)
        parts.append(rayo)
    parts += [box(M["paint"], 0.08, 0.04, 0.06, -0.1, -d * 0.3 - 0.12, z + 0.08), box(M["paint"], 0.08, 0.04, 0.06, 0.1, -d * 0.3 - 0.12, z + 0.08),
              box(M["red"], 0.12, 0.04, 0.16, 0, -d * 0.3 - 0.12, z - 0.15)]                     # cara y lengua
    return parts


def maguey(c, M):
    """Maguey (agave): roseta de hojas carnosas en macetón de piedra."""
    w, d, h = size("maguey")
    parts = [cyl(M["stone"], 0.5, 0.4, 14)]
    for k in range(12):
        ang = k * math.pi * 2 / 12
        largo = 1.0 + 0.2 * (k % 3)
        o = pr.frond(M["jade"] if k % 4 == 0 else M["leaf"], largo, 0, 0, 0.35, math.radians(35 + 12 * (k % 3)), ang, r=0.16)
        parts.append(o)
    return parts


def cabezaserpiente(c, M):
    """Cabeza de serpiente de piedra (como las de la base del Templo Mayor), fauces hacia -Y."""
    w, d, h = size("cabezaserpiente")
    s = M["stone"]
    parts = [box(s, w, d * 0.8, h * 0.75, 0, d * 0.1, 0), box(s, w * 0.9, d * 0.5, h * 0.25, 0, -d * 0.1, h * 0.75)]
    parts += [box(M["red"], w * 0.75, 0.1, 0.3, 0, -d * 0.31, 0.25),                                 # fauces
              box(M["salt"], 0.08, 0.08, 0.22, -0.3, -d * 0.31, 0.45), box(M["salt"], 0.08, 0.08, 0.22, 0.3, -d * 0.31, 0.45),   # colmillos
              box(M["jade"], 0.22, 0.06, 0.18, -0.35, -d * 0.31, 0.9), box(M["jade"], 0.22, 0.06, 0.18, 0.35, -d * 0.31, 0.9)]   # ojos
    for k in range(4):  # escamas/plumas sobre la cabeza
        parts.append(box(M["trim"], w * 0.85, 0.2, 0.1, 0, d * 0.25 - k * 0.3, h - 0.1))
    return parts


def aguila(c, M):
    """Guerrero águila de pie sobre pedestal: casco de pico, alas a los lados, mira a -Y."""
    w, d, h = size("aguila")
    s, t = M["trim"], M["stone"]
    parts = [box(t, w, d, 0.4), box(t, 0.5, 0.35, 1.2, 0, 0, 0.4),                                  # pedestal y piernas
             box(s, 0.62, 0.42, 0.9, 0, 0, 1.6), box(s, 0.42, 0.42, 0.42, 0, -0.02, 2.5)]           # torso y cabeza
    pico = cone(M["gold"], 0.2, 0.0, 0.42, 4, 0, -0.3, 2.62)
    pico.rotation_euler = (math.radians(-90), 0, 0)
    pico.location = (0, -0.22, 2.72)
    parts += [pico, box(M["gold"], 0.5, 0.5, 0.12, 0, 0, 2.92)]
    for sx in (-1, 1):
        ala = box(s, 0.12, 0.45, 1.2, sx * 0.42, 0.05, 1.45)
        ala.rotation_euler = (0, sx * 0.25, 0)
        parts += [ala, box(M["jade"], 0.05, 0.4, 0.2, sx * 0.5, 0.05, 1.5)]
    return parts


def dintelazteca(c, M):
    """Dintel de estuco blanco con franja roja y discos turquesa."""
    w, d, h = size("dintelazteca")
    parts = [box(M["trim"], w, d, h * 0.75), box(M["red"], w, d * 1.0, h * 0.25, 0, 0, h * 0.75)]
    for k in range(8):
        x = -w / 2 + 0.7 + k * (w - 1.4) / 7
        d0 = cyl(M["jade"], 0.22, 0.06, 16, x, -d / 2, 0.5, axis="Y")
        d0.location = (x, -d / 2 - 0.01, 0.52)
        parts.append(d0)
    return parts


# ======================= Incas =======================
def intihuatana(c, M):
    """Intihuatana: roca tallada en escalones con el gnomon vertical."""
    w, d, h = size("intihuatana")
    s = M["stone"]
    parts = [box(s, w, d, 0.5), box(s, w * 0.75, d * 0.8, 0.5, -0.1, 0.05, 0.5), box(s, w * 0.5, d * 0.55, 0.4, 0.1, 0.05, 1.0),
             box(M["trim"], 0.32, 0.32, h - 1.4, 0.1, 0.05, 1.4)]
    for o in parts[:3]:
        rocky(o, 0.03, 2)
    return parts


def qolqa(c, M):
    """Qolqa: depósito redondo de piedra con techo cónico de ichu y puerta pequeña hacia -Y."""
    w, d, h = size("qolqa")
    straw = kits.day_material(c + "_ichu", pr.REED)
    return [cyl(M["stone"], w / 2 * 0.82, h * 0.55, 18), cone(straw, w / 2 * 0.98, 0.05, h * 0.45, 18, base_z=h * 0.55),
            box(M["paint"], 0.45, 0.1, 0.8, 0, -w / 2 * 0.8, 0.1)]


def aribalos(c, M):
    """Aríbalos incas: cántaros de cuello largo con dibujos geométricos."""
    parts = []
    for x, y, s in ((-0.35, 0.1, 1.0), (0.4, -0.15, 0.8), (0.35, 0.35, 0.6)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=8, radius=0.32 * s, location=(x, y, 0.42 * s))
        cuerpo = bpy.context.active_object
        cuerpo.scale = (1, 1, 1.25)
        cuerpo.data.materials.append(M["clay"])
        parts += [cuerpo, cone(M["clay"], 0.12 * s, 0.1 * s, 0.35 * s, 10, x, y, 0.75 * s),
                  cone(M["clay"], 0.1 * s, 0.17 * s, 0.08 * s, 10, x, y, 1.1 * s), cyl(M["paint"], 0.322 * s, 0.05 * s, 14, x, y, 0.45 * s),
                  cyl(M["red"], 0.3 * s, 0.05 * s, 14, x, y, 0.55 * s)]
    return parts


def braseroinca(c, M):
    """Brasero de piedra con fuego dorado (el Inti)."""
    return [box(M["stone"], 0.8, 0.8, 0.25), cyl(M["stone"], 0.22, 0.75, 8, base_z=0.25),
            cone(M["trim"], 0.25, 0.48, 0.3, 8, base_z=1.0), cone(M["glow"], 0.4, 0.0, 0.2, 8, base_z=1.2)]


def llama(c, M):
    """Llama con manta de colores, mira a -Y."""
    w, d, h = size("llama")
    lana = pr.flat(c + "_lana", "#E8DCC8", 0.95)
    parts = [box(lana, 0.42, 1.0, 0.5, 0, 0.1, 0.75), box(lana, 0.2, 0.2, 0.75, 0, -0.38, 1.05),     # cuerpo y cuello
             box(lana, 0.18, 0.4, 0.2, 0, -0.5, 1.7), box(lana, 0.06, 0.06, 0.18, -0.06, -0.38, 1.85), box(lana, 0.06, 0.06, 0.18, 0.06, -0.38, 1.85)]
    for sx in (-0.15, 0.15):
        for sy in (-0.28, 0.45):
            parts.append(box(lana, 0.1, 0.1, 0.75, sx, sy, 0))
    parts += [box(M["red"], 0.46, 0.5, 0.06, 0, 0.1, 1.25), box(M["gold"], 0.47, 0.1, 0.07, 0, -0.05, 1.25), box(M["jade"], 0.47, 0.1, 0.07, 0, 0.25, 1.25)]
    return parts


def jambainca(c, M):
    """Jamba trapezoidal de sillares (se estrecha hacia arriba), con el filo dorado."""
    w, d, h = size("jambainca")
    return [cone(M["stone"], w / 2 * 1.38, w / 2 * 1.0, h, 4, twist=math.pi / 4), box(M["trim"], w * 0.6, d * 0.6, 0.2, 0, 0, h - 0.2)]


def dintelinca(c, M):
    """Dintel monolítico de andesita con un disco dorado del Inti en el centro."""
    w, d, h = size("dintelinca")
    sol = cyl(M["gold"], 0.38, 0.06, 20, 0, -d / 2, h / 2, axis="Y")
    sol.location = (0, -d / 2 - 0.01, h / 2)
    return [box(M["stone"], w, d, h), sol]


# ======================= Archivo =======================
def _libros(M, x, y, z0, n, w, d, rnd):
    parts, z = [], z0
    lomos = ("red", "jade", "clay", "gold", "paint")
    for _ in range(n):
        g = rnd.uniform(0.1, 0.18)
        libro = box(M[rnd.choice(lomos)], w * rnd.uniform(0.85, 1.0), d * rnd.uniform(0.85, 1.0), g, x, y, z)
        libro.rotation_euler = (0, 0, rnd.uniform(-0.25, 0.25))
        parts += [libro, box(M["salt"], w * 0.8, d * 0.88, g * 0.75, x + 0.03, y, z + g * 0.12)]
        z += g
    return parts


def pilalibros(c, M):
    rnd = random.Random(9)
    return _libros(M, -0.25, 0.1, 0, 9, 0.75, 0.55, rnd) + _libros(M, 0.35, -0.15, 0, 6, 0.6, 0.45, rnd)


def tintero(c, M):
    """Tintero gigante de vidrio oscuro con tinta violeta y una pluma clavada."""
    return [box(M["paint"], 0.9, 0.9, 0.12), cyl(M["paint"], 0.38, 0.55, 16, base_z=0.12), cyl(M["gold"], 0.2, 0.15, 16, base_z=0.67),
            cyl(M["glow"], 0.36, 0.04, 16, base_z=0.6),
            cone(M["salt"], 0.02, 0.12, 0.9, 6, 0.08, 0.05, 0.75), cone(M["salt"], 0.12, 0.0, 0.1, 6, 0.08, 0.05, 1.6)]


def candelabro(c, M):
    """Candelabro de bronce de tres velas con llama violeta."""
    parts = [cyl(M["gold"], 0.3, 0.08, 14), cyl(M["gold"], 0.05, 1.5, 8, base_z=0.08), box(M["gold"], 0.62, 0.06, 0.06, 0, 0, 1.55)]
    for x in (-0.28, 0.0, 0.28):
        zb = 1.6 + (0.12 if x == 0 else 0)
        parts += [cyl(M["salt"], 0.05, 0.3, 8, x, 0, zb), cone(M["glow"], 0.05, 0.0, 0.16, 6, x, 0, zb + 0.3)]
    return parts


def globo(c, M):
    """Globo terráqueo en su soporte de madera, con meridiano dorado."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=0.38, location=(0, 0, 1.45))
    esfera = bpy.context.active_object
    esfera.data.materials.append(M["jade"])
    bpy.ops.mesh.primitive_torus_add(major_radius=0.43, minor_radius=0.025, location=(0, 0, 1.45), rotation=(math.pi / 2, 0, 0.3))
    meridiano = bpy.context.active_object
    meridiano.data.materials.append(M["gold"])
    return [cyl(M["wood"], 0.4, 0.1, 14), cyl(M["wood"], 0.07, 0.95, 8, base_z=0.1), esfera, meridiano]


def baul(c, M):
    """Baúl de madera con flejes de bronce, abierto y lleno de pergaminos."""
    w, d, h = size("baul")
    parts = [box(M["wood"], w, d, h * 0.6), box(M["gold"], w * 1.01, 0.06, h * 0.62, 0, -d * 0.3, 0), box(M["gold"], w * 1.01, 0.06, h * 0.62, 0, d * 0.3, 0)]
    tapa = box(M["wood"], w, 0.08, h * 0.4, 0, d / 2 - 0.04, h * 0.6)
    parts.append(tapa)
    for k in range(6):  # pergaminos enrollados
        p = cyl(M["salt"], 0.08, w * 0.42, 8, -w * 0.25 + (k % 3) * w * 0.25, -d * 0.2 + (k // 3) * d * 0.3, h * 0.62, axis="Y")
        p.rotation_euler = (0, math.pi / 2, 0.2 * k)
        p.location = (-w * 0.2 + (k % 3) * w * 0.2, -d * 0.2 + (k // 3) * d * 0.3, h * 0.62)
        parts.append(p)
    return parts


def columnalibros(c, M):
    """Columna de libros gigantes apilados con un remate de madera."""
    w, d, h = size("columnalibros")
    rnd = random.Random(4)
    parts, z = [box(M["wood"], w, d, 0.3)], 0.3
    lomos = ("red", "jade", "clay", "gold", "paint")
    while z < h - 0.6:
        g = rnd.uniform(0.3, 0.5)
        libro = box(M[rnd.choice(lomos)], w * rnd.uniform(0.8, 0.95), d * rnd.uniform(0.75, 0.9), g, 0, 0, z)
        libro.rotation_euler = (0, 0, rnd.uniform(-0.2, 0.2))
        parts += [libro, box(M["salt"], w * 0.7, d * 0.7, g * 0.8, 0.04, 0, z + g * 0.1)]
        z += g
    parts.append(box(M["wood"], w, d, h - z, 0, 0, z))
    return parts


def dintellibro(c, M):
    """Dintel: un libro gigante cerrado con su cinta violeta colgando."""
    w, d, h = size("dintellibro")
    return [box(M["red"], w, d, h * 0.15), box(M["salt"], w * 0.97, d * 0.92, h * 0.7, 0.05, 0, h * 0.15),
            box(M["red"], w, d, h * 0.15, 0, 0, h * 0.85), box(M["red"], 0.3, d, h, -w / 2 + 0.15, 0, 0),
            box(M["glow"], 0.15, 0.03, h * 0.9, w * 0.2, -d / 2 - 0.02, 0.05)]


pr.BUILDERS.update({k: globals()[k] for k in (
    "incensario", "altarmaya", "jaguar", "vasijas", "serpiente", "dintelmaya",
    "chacmool", "brasero", "piedrasol", "maguey", "cabezaserpiente", "aguila", "dintelazteca",
    "intihuatana", "qolqa", "aribalos", "braseroinca", "llama", "jambainca", "dintelinca",
    "pilalibros", "tintero", "candelabro", "globo", "baul", "columnalibros", "dintellibro")})


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    cultura = a[a.index("--culture") + 1]
    if cultura not in ki.CARPETAS:
        raise SystemExit("cultura desconocida: " + cultura + " (mayas, aztecas, incas, archivo)")
    salida = a[a.index("--out") + 1] if "--out" in a else os.path.join(ki.REPO, "Assets", "Integrante3", "Art", ki.CARPETAS[cultura])
    blends = "" if "--no-blend" in a else os.path.join(ki.REPO, "Assets", "Integrante3", "Art", "BlenderSource~")
    px = int(a[a.index("--size") + 1]) if "--size" in a else pr.PROP_BAKE
    only = a[a.index("--only") + 1].split(",") if "--only" in a else ()
    print("PROPS_OK", pr.build(cultura, salida, blends, bake="--no-bake" not in a, size_px=px, only=only))
