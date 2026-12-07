"""Kits de los niveles 5 a 8 (Integrante 3) con la skill unit404-niveles-blender del Integrante 4, SIN editarla:
importa su kits.py, añade las culturas mayas, aztecas, incas y archivo a sus tablas (PALETTE, STYLE, DAY) en memoria
y llama a su build(). Mismas piezas, mismos tamaños nominales, mismo horneado y misma exportación FBX.

Uso (Blender en segundo plano, una cultura cada vez):
  blender -b --python Assets/Integrante3/Art/Herramientas~/kits_integrante3.py -- --culture mayas
          [--size 2048] [--only platform,stairs] [--no-bake]
Salida: Assets/Integrante3/Art/<Cultura>/ (FBX + mapas) y Assets/Integrante3/Art/BlenderSource~/<cultura>_kit.blend
"""
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(AQUI, "..", "..", "..", ".."))
SKILL = os.path.join(REPO, ".claude", "skills", "unit404-niveles-blender", "scripts")
sys.path.insert(0, SKILL)
import kits  # noqa: E402  (skill del Integrante 4)

CARPETAS = {"mayas": "Mayas", "aztecas": "Aztecas", "incas": "Incas", "archivo": "Archivo"}

# (color base, acento emisivo): el acento brilla en las grietas de la arena, igual que en los niveles 1-4
kits.PALETTE.update({
    "mayas": ("#6E6A55", "#33D17A"),     # jade
    "aztecas": ("#5A2E28", "#21C7E0"),   # turquesa
    "incas": ("#5F5D56", "#FFC233"),     # oro
    "archivo": ("#2E2230", "#9B7BFF"),   # violeta de la tinta de El Olvido
})

kits.STYLE.update({
    "mayas": dict(dark=0.22, cracks=2.2, blocks=0.55, mask=(0.48, 0.68), shaft_sides=4, capital="block", merlons=False, roof=False, sail=False, flutes=0),
    "aztecas": dict(dark=0.24, cracks=2.3, blocks=0.6, mask=(0.5, 0.7), shaft_sides=8, capital="block", merlons=True, roof=False, sail=True, flutes=0),
    "incas": dict(dark=0.2, cracks=2.0, blocks=0.7, mask=(0.5, 0.7), shaft_sides=6, capital="block", merlons=False, roof=False, sail=False, flutes=0),
    "archivo": dict(dark=0.3, cracks=2.6, blocks=0.5, mask=(0.5, 0.7), shaft_sides=12, capital="bracket", merlons=False, roof=False, sail=True, flutes=0),
})

# Materiales de día del recorrido (mismo formato que DAY en kits.py)
kits.DAY.update({
    "mayas": dict(  # caliza tallada + estuco rojo con bandas de jade
        stone=dict(kind="brick", c=("#CFC6AE", "#B8AE95", "#8F8670", 0.9, 0.45), rough=0.9, bump=0.5),
        trim=dict(kind="ashlar", c=("#9E3B2C", "#8A3125", "#6E271D", 0.6), rough=0.7, bump=0.2, bands=("#2F8F6B", 1.4, 0.12))),
    "aztecas": dict(  # tezontle rojo volcánico + estuco blanco con bandas turquesa
        stone=dict(kind="brick", c=("#7A3B30", "#64302A", "#3E2420", 0.45, 0.3), rough=0.95, bump=0.7),
        trim=dict(kind="ashlar", c=("#E8E2D4", "#D8D0BE", "#B5AC98", 0.7), rough=0.7, bump=0.2, bands=("#1E9FB0", 1.5, 0.13))),
    "incas": dict(  # andesita gris en bloques grandes + remates de piedra ocre (el oro queda para el acento)
        stone=dict(kind="brick", c=("#8C8A80", "#77756C", "#55534C", 1.1, 0.7), rough=0.85, bump=0.8),
        trim=dict(kind="ashlar", c=("#8E7A58", "#7C6A4C", "#5E5038", 0.6), rough=0.8, bump=0.35)),
    "archivo": dict(  # tablones de madera oscura de las estanterías + pergamino con líneas de tinta
        stone=dict(kind="brick", c=("#4A3424", "#3B2A1D", "#22170F", 1.6, 0.25), rough=0.7, bump=0.4),
        trim=dict(kind="ashlar", c=("#E2D6B8", "#D2C4A0", "#A8977A", 0.5), rough=0.85, bump=0.15, bands=("#1A1626", 2.0, 0.08))),
})

if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    cultura = a[a.index("--culture") + 1]
    if cultura not in CARPETAS:
        raise SystemExit("cultura desconocida: " + cultura + " (mayas, aztecas, incas, archivo)")
    salida = os.path.join(REPO, "Assets", "Integrante3", "Art", CARPETAS[cultura])
    blends = os.path.join(REPO, "Assets", "Integrante3", "Art", "BlenderSource~")
    size = int(a[a.index("--size") + 1]) if "--size" in a else kits.BAKE_SIZE
    kits.ONLY = a[a.index("--only") + 1].split(",") if "--only" in a else []
    print("KIT_OK", kits.build(cultura, salida, blends, bake="--no-bake" not in a, size=size))
