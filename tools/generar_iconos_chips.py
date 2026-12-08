# Dibuja los iconos de los chips (medallones estilo animacion de los anos 30) en Assets/Integrante1/Art/Chips.
# Uso: python tools/generar_iconos_chips.py   (requiere Pillow)
import math
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

SALIDA = os.path.join(os.path.dirname(__file__), "..", "Assets", "Integrante1", "Art", "Chips")
S = 1024          # lienzo de dibujo; se reduce a 256 para suavizar bordes
FINAL = 256
TINTA = (41, 28, 18, 255)
CREMA = (243, 229, 190, 255)
PERGAMINO = (219, 197, 148, 255)
LINEA = 22        # contorno de tinta


def p(x, y):
    """Coordenadas en una cuadricula de 100x100 centrada en el medallon."""
    return (S * (0.5 + (x - 50) / 100 * 0.74), S * (0.5 + (y - 50) / 100 * 0.74))


def forma(d, puntos, relleno=CREMA):
    pts = [p(*q) for q in puntos]
    d.polygon(pts, fill=relleno)
    d.line(pts + pts[:2], fill=TINTA, width=LINEA, joint="curve")


def disco(d, x, y, r, relleno=CREMA, linea=LINEA):
    (cx, cy), rr = p(x, y), S * r / 100 * 0.74
    d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=relleno, outline=TINTA if linea else None, width=linea)


def trazo(d, puntos, color=CREMA, ancho=44):
    pts = [p(*q) for q in puntos]
    for grosor, c in ((ancho + LINEA * 2, TINTA), (ancho, color)):
        d.line(pts, fill=c, width=grosor, joint="curve")
        for q in (pts[0], pts[-1]):
            d.ellipse((q[0] - grosor / 2, q[1] - grosor / 2, q[0] + grosor / 2, q[1] + grosor / 2), fill=c)


def estrella(cx, cy, r1, r2, n, giro=-90):
    return [(cx + (r1 if i % 2 == 0 else r2) * math.cos(math.radians(giro + i * 180 / n)),
             cy + (r1 if i % 2 == 0 else r2) * math.sin(math.radians(giro + i * 180 / n))) for i in range(n * 2)]


def arco(cx, cy, r, a0, a1, n=24):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


# ---------- Un dibujo por chip ----------

def pulso(d):
    for y, x in ((34, 8), (50, 2), (66, 8)):
        trazo(d, [(x, y), (x + 24, y)], ancho=26)
    disco(d, 64, 50, 24)
    disco(d, 70, 43, 7, PERGAMINO, 0)


def reparacion(d):
    corazon = arco(33, 36, 21, 135, 340) + arco(67, 36, 21, 200, 405) + [(50, 90)]
    forma(d, corazon)
    forma(d, [(43, 30), (57, 30), (57, 43), (70, 43), (70, 57), (57, 57), (57, 70), (43, 70), (43, 57), (30, 57), (30, 43), (43, 43)],
          (196, 62, 52, 255))


def embestida(d):
    for y in (30, 50, 70):
        trazo(d, [(0, y), (22, y)], ancho=24)
    forma(d, [(24, 36), (56, 36), (56, 16), (98, 50), (56, 84), (56, 64), (24, 64)])


def esquiva(d):
    # Silueta que queda atras, salto en arco y robot que reaparece
    disco(d, 20, 66, 17, (150, 190, 180, 255))
    trazo(d, arco(46, 56, 32, 200, 320), ancho=26)
    forma(d, [(60, 22), (82, 30), (64, 46)])
    disco(d, 74, 68, 22)
    disco(d, 67, 65, 5, TINTA, 0)
    disco(d, 82, 65, 5, TINTA, 0)


def ralenti(d):
    forma(d, [(24, 18), (76, 18), (74, 28), (54, 50), (74, 72), (76, 82), (24, 82), (26, 72), (46, 50), (26, 28)])
    forma(d, [(34, 29), (66, 29), (50, 46)], (240, 180, 70, 255))
    forma(d, [(33, 74), (50, 58), (67, 74)], (240, 180, 70, 255))
    trazo(d, [(18, 10), (82, 10)], ancho=40)
    trazo(d, [(18, 90), (82, 90)], ancho=40)


def cronoespada(d):
    forma(d, [(90, 8), (92, 28), (44, 76), (26, 58), (72, 10)])
    trazo(d, [(78, 22), (38, 62)], PERGAMINO, 18)
    trazo(d, [(18, 48), (54, 84)], (240, 180, 70, 255), 52)
    trazo(d, [(34, 68), (14, 88)], ancho=48)
    disco(d, 11, 91, 8, (240, 180, 70, 255))


def onda(d):
    disco(d, 50, 50, 14)
    for r in (28, 44):
        trazo(d, arco(50, 50, r, -50, 50), ancho=34)
        trazo(d, arco(50, 50, r, 130, 230), ancho=34)


def escudo(d):
    forma(d, [(50, 6), (86, 18), (82, 60), (50, 94), (18, 60), (14, 18)])
    forma(d, [(50, 18), (74, 27), (71, 56), (50, 79), (29, 56), (26, 27)], (150, 205, 215, 255))
    trazo(d, [(37, 48), (55, 30)], ancho=26)
    trazo(d, [(46, 61), (64, 43)], ancho=16)


def llamarada(d):
    forma(d, [(52, 4), (62, 26), (74, 36), (80, 24), (88, 54), (82, 78), (66, 92), (40, 94), (20, 80), (14, 58),
              (24, 34), (32, 50), (40, 40), (38, 20)])
    forma(d, [(52, 40), (66, 60), (68, 76), (58, 87), (44, 87), (34, 76), (36, 62), (46, 66)], (240, 170, 50, 255))


def pulso_triple(d):
    for x, y in ((74, 14), (86, 50), (74, 86)):
        trazo(d, [(16, 50), (x - 16, 50 + (y - 50) * 0.7)], ancho=22)
        disco(d, x, y, 14)
    disco(d, 14, 50, 12, (240, 180, 70, 255))


def iman(d):
    herradura = arco(50, 52, 38, 0, 180) + [(12, 14), (32, 14)] + arco(50, 52, 18, 180, 0) + [(68, 14), (88, 14)]
    forma(d, herradura)
    forma(d, [(12, 14), (32, 14), (32, 32), (12, 32)], (196, 62, 52, 255))
    forma(d, [(68, 14), (88, 14), (88, 32), (68, 32)], (196, 62, 52, 255))


def vision(d):
    for a in range(-150, -20, 30):
        trazo(d, [(50 + 34 * math.cos(math.radians(a)), 56 + 34 * math.sin(math.radians(a))),
                  (50 + 46 * math.cos(math.radians(a)), 56 + 46 * math.sin(math.radians(a)))], ancho=20)
    forma(d, arco(50, 96, 58, 222, 318) + arco(50, 20, 58, 42, 138))
    disco(d, 50, 58, 16, (70, 130, 140, 255))
    disco(d, 50, 58, 7, TINTA, 0)
    disco(d, 55, 52, 4, CREMA, 0)


def bateria(d):
    forma(d, [(40, 6), (60, 6), (60, 16), (40, 16)], PERGAMINO)
    forma(d, [(26, 16), (74, 16), (74, 94), (26, 94)])
    forma(d, [(56, 26), (34, 58), (48, 58), (42, 86), (68, 48), (52, 48)], (240, 180, 70, 255))


CHIPS = {
    "Pulso": (pulso, (62, 132, 160)),
    "Reparacion": (reparacion, (201, 90, 80)),
    "Embestida": (embestida, (214, 122, 46)),
    "EsquivaFase": (esquiva, (74, 140, 120)),
    "RalentiCronal": (ralenti, (112, 92, 150)),
    "Cronoespada": (cronoespada, (150, 60, 90)),
    "OndaEco": (onda, (76, 100, 160)),
    "EscudoEspejo": (escudo, (84, 116, 128)),
    "Llamarada": (llamarada, (168, 56, 44)),
    "PulsoTriple": (pulso_triple, (46, 110, 130)),
    "Iman": (iman, (120, 128, 66)),
    "Vision": (vision, (190, 140, 50)),
    "Bateria": (bateria, (96, 134, 70)),
    "Vacio": (None, (74, 56, 40)),
}


def medallon(nombre, dibujo, color):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for margen, c in ((6, TINTA), (30, PERGAMINO), (70, TINTA), (86, color + (255,))):
        d.ellipse((margen, margen, S - margen, S - margen), fill=c)

    # Luz arriba y sombra abajo, como pintura sobre papel
    mascara = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mascara).ellipse((86, 86, S - 86, S - 86), fill=255)
    for caja, tono, alfa in (((150, 40, S - 150, 520), (255, 244, 214), 60), ((60, 640, S - 60, 1200), TINTA[:3], 80)):
        capa = Image.new("L", (S, S), 0)
        ImageDraw.Draw(capa).ellipse(caja, fill=alfa)
        capa = ImageChops.multiply(capa.filter(ImageFilter.GaussianBlur(50)), mascara)
        img.paste(Image.new("RGBA", (S, S), tono + (255,)), (0, 0), capa)

    if dibujo:
        figura = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        dibujo(ImageDraw.Draw(figura))
        sombra = Image.new("RGBA", (S, S), TINTA[:3] + (0,))
        sombra.putalpha(figura.getchannel("A").point(lambda a: a * 110 // 255))
        img.alpha_composite(ImageChops.offset(sombra, 22, 26))
        img.alpha_composite(figura)

    img = img.resize((FINAL, FINAL), Image.LANCZOS)
    rnd = random.Random(nombre)   # grano de papel, siempre igual
    pix = img.load()
    for y in range(FINAL):
        for x in range(FINAL):
            r, g, b, a = pix[x, y]
            n = rnd.randint(-9, 9)
            pix[x, y] = (max(0, min(255, r + n)), max(0, min(255, g + n)), max(0, min(255, b + n)), a)
    return img


if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    hoja = Image.new("RGBA", (FINAL * 7, FINAL * 2), (60, 45, 32, 255))
    for i, (nombre, (dibujo, color)) in enumerate(CHIPS.items()):
        icono = medallon(nombre, dibujo, color)
        icono.save(os.path.join(SALIDA, "chip_" + nombre + ".png"))
        hoja.alpha_composite(icono, (FINAL * (i % 7), FINAL * (i // 7)))
    # Aro dorado que marca la ranura o el chip elegido
    aro = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(aro)
    d.ellipse((4, 4, S - 4, S - 4), outline=TINTA, width=96)
    d.ellipse((22, 22, S - 22, S - 22), outline=(240, 180, 70, 255), width=60)
    aro.resize((FINAL, FINAL), Image.LANCZOS).save(os.path.join(SALIDA, "chip_Aro.png"))
    if os.environ.get("HOJA"):
        hoja.save(os.environ["HOJA"])
