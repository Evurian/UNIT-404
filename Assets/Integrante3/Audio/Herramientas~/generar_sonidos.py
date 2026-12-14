"""Generador de sonidos de los jefes 5-8 y del ambiente de los niveles (Integrante 3).

Misma idea que tools/generar_sonidos.py del Integrante 1 (sintesis por codigo, sin grabaciones),
pero con mas capas: ondas (seno, sierra, cuadrada), ruido filtrado con filtros que se mueven,
envolventes, distorsion, reduccion de bits (efecto "glitch"), eco y reverberacion.

Uso (desde cualquier carpeta):
    python generar_sonidos.py                 -> genera todos
    python generar_sonidos.py camazotz_chillido amb_8_archivo   -> solo esos
    python generar_sonidos.py --lista         -> lista los nombres

Salida: Assets/Integrante3/Audio/Jefes/*.wav y Assets/Integrante3/Audio/Ambiente/*.wav
(44,1 kHz, 16 bits, mono) + INDICE.md con la descripcion de cada uno
+ Herramientas~/escuchar.html para oirlos todos en el navegador.
Cada sonido usa su propia semilla, asi que regenerar uno no cambia los demas.
La carpeta termina en "~" para que Unity no importe este script.
"""
import os
import sys
import wave
import zlib

import numpy as np
from scipy.signal import lfilter

SR = 44100
RAIZ = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
rng = np.random.default_rng(404)


# ----------------------------------------------------------------- utilidades basicas
def n_(seg):
    return max(1, int(round(SR * seg)))


def linea(n, *puntos):
    """Curva por tramos: puntos (posicion 0..1, valor)."""
    xs, ys = zip(*puntos)
    return np.interp(np.linspace(0, 1, n), xs, ys)


def expo(n, a, b):
    """Recorrido exponencial de a a b (natural para frecuencias)."""
    return a * (b / a) ** np.linspace(0, 1, n)


def osc(f, n, forma="seno"):
    f = np.broadcast_to(np.asarray(f, float), (n,))
    ph = np.cumsum(f) / SR + rng.random()
    if forma == "seno":
        return np.sin(2 * np.pi * ph)
    if forma == "sierra":
        return 2 * (ph % 1) - 1
    if forma == "cuadrada":
        return np.where(ph % 1 < 0.5, 1.0, -1.0)
    return 4 * np.abs((ph % 1) - 0.5) - 1  # triangulo


def ruido(n):
    return rng.uniform(-1, 1, n)


def env(n, ataque=0.005, curva=4.0):
    """Entrada rapida y caida exponencial que llega a cero al final."""
    t = np.arange(n) / SR
    u = np.arange(n) / n
    a = np.clip(t / max(ataque, 1e-4), 0, 1)
    return a * np.exp(-curva * u) * (1 - u) ** 0.5


def lento(n, fc):
    """Modulacion aleatoria suave entre 0 y 1 (viento, rafagas...)."""
    r = pb(ruido(n + n_(1.0)), fc, 2)[n_(1.0):]
    return (r - r.min()) / (r.max() - r.min() + 1e-9)


def _polo(x, fc):
    x = np.asarray(x, float)
    if np.ndim(fc) == 0:
        a = 1 - np.exp(-2 * np.pi * fc / SR)
        return lfilter([a], [1, a - 1], x)
    a = 1 - np.exp(-2 * np.pi * np.asarray(fc, float) / SR)
    y = np.empty_like(x)
    zi = np.zeros(1)
    for i in range(0, len(x), 64):  # filtro que se mueve: por bloques de 64 muestras
        ai = a[i]
        y[i:i + 64], zi = lfilter([ai], [1, ai - 1], x[i:i + 64], zi=zi)
    return y


def pb(x, fc, polos=2):
    """Pasa bajos (fc fija o una curva de la misma longitud)."""
    for _ in range(polos):
        x = _polo(x, fc)
    return x


def pa(x, fc, polos=2):
    """Pasa altos."""
    for _ in range(polos):
        x = x - _polo(x, fc)
    return x


def banda(x, lo, hi):
    return pa(pb(x, hi), lo)


def mezcla(*xs):
    m = max(len(x) for x in xs)
    out = np.zeros(m)
    for x in xs:
        out[:len(x)] += x
    return out


def colocar(piezas, total=0.0):
    """piezas: (segundo de inicio, senal)."""
    m = max([n_(total)] + [n_(t) + len(s) for t, s in piezas])
    out = np.zeros(m)
    for t, s in piezas:
        i = n_(t) if t > 0 else 0
        out[i:i + len(s)] += s
    return out


def distorsion(x, k=2.0):
    return np.tanh(k * x) / np.tanh(k)


def bitcrush(x, bits=6, paso=4):
    q = 2 ** (bits - 1)
    y = np.round(x * q) / q
    return np.repeat(y[::paso], paso)[:len(x)]


def eco(x, retardo=0.15, fb=0.4, veces=4):
    d = n_(retardo)
    out = np.zeros(len(x) + d * veces)
    for k in range(veces + 1):
        out[k * d:k * d + len(x)] += x * fb ** k
    return out


def reverb(x, seg=1.5, cantidad=0.3, brillo=3500):
    n = n_(seg)
    t = np.arange(n) / SR
    ir = pb(ruido(n), brillo, 1) * np.exp(-6.9 * t / seg)
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    m = len(x) + n - 1
    N = 1 << (m - 1).bit_length()
    mojado = np.fft.irfft(np.fft.rfft(x, N) * np.fft.rfft(ir, N), N)[:m]
    return np.pad(x, (0, n - 1)) * (1 - cantidad) + mojado * cantidad


def normalizar(x, pico=0.89):
    x = x - np.mean(x)
    return x * (pico / (np.max(np.abs(x)) + 1e-9))


def bucle(x, cruce=2.0):
    """Une el final con el principio para que el sonido se repita sin corte."""
    c = n_(cruce)
    cuerpo = x[:-c].copy()
    u = np.linspace(0, 1, c)
    cuerpo[:c] = cuerpo[:c] * np.sqrt(u) + x[-c:] * np.sqrt(1 - u)
    return cuerpo


def recortar_cola(x, umbral=0.002):
    idx = np.nonzero(np.abs(x) > umbral * np.max(np.abs(x)))[0]
    x = x[:idx[-1] + 1] if len(idx) else x
    f = min(len(x), n_(0.01))
    x[-f:] *= np.linspace(1, 0, f)
    return x


# --------------------------------------------------------------- piezas reutilizables
def golpe_grave(seg=0.3, f0=80, f1=35, ruido_amt=0.5, brillo=400):
    n = n_(seg)
    return osc(expo(n, f0, f1), n) * env(n, 0.002, 6) + pb(ruido(n), brillo) * env(n, 0.001, 15) * ruido_amt


def chirrido(seg, f0, f1, forma="seno"):
    n = n_(seg)
    return osc(expo(n, f0, f1), n, forma) * env(n, 0.002, 5)


def burbujas(total, cantidad, fmin=250, fmax=900, peso=None):
    piezas = []
    for _ in range(cantidad):
        t = rng.random() * total if peso is None else peso()
        f = rng.uniform(fmin, fmax)
        d = rng.uniform(0.03, 0.07)
        piezas.append((t, chirrido(d, f, f * 1.7) * rng.uniform(0.2, 0.7)))
    return colocar(piezas, total)


def crepitar(n, densidad=0.004):
    c = (rng.random(n) < densidad) * rng.uniform(-1, 1, n)
    return pa(c, 1500) * 3


def rugido(seg=1.8, grave=1.0):
    n = n_(seg)
    f0 = linea(n, (0, 60), (0.2, 95), (0.7, 80), (1, 50)) * grave
    voz = osc(f0, n, "sierra")
    aspero = pb(ruido(n), 70, 1)
    voz = voz * (1 + 0.9 * aspero / (np.max(np.abs(aspero)) + 1e-9))
    x = banda(voz, 250, 900) + banda(voz, 1000, 2500) * 0.3 + banda(ruido(n), 200, 1500) * 0.25
    x = x * linea(n, (0, 0), (0.12, 1), (0.75, 0.8), (1, 0))
    return distorsion(normalizar(x), 3)


# ======================================================================= JEFES: comun
def jefe_aparece():
    n = n_(3.0)
    sub = osc(expo(n, 90, 38), n) * env(n, 0.02, 2.5)
    retumbo = pb(ruido(n), linea(n, (0, 150), (0.3, 900), (1, 120))) * linea(n, (0, 0), (0.15, 1), (1, 0)) * 0.5
    sierra = pb(osc(55, n, "sierra"), linea(n, (0, 200), (0.25, 1800), (1, 150))) * env(n, 0.3, 2) * 0.6
    return reverb(distorsion(mezcla(sub, retumbo, sierra), 1.5), 2.5, 0.35)


def jefe_cambio_fase():
    n = n_(1.0)
    subida = pb(osc(expo(n, 80, 900), n, "sierra"), 4000) + pa(ruido(n), expo(n, 300, 4000)) * 0.4
    subida = bitcrush(subida, 6, 3) * linea(n, (0, 0), (0.95, 1), (1, 0))
    m = n_(1.4)
    boom = osc(expo(m, 120, 38), m) * env(m, 0.002, 4) + pb(ruido(m), 900) * env(m, 0.001, 8) * 0.8
    return reverb(distorsion(colocar([(0, subida * 0.6), (0.98, boom)]), 2), 2.0, 0.3)


def jefe_dano():
    x = golpe_grave(0.35, 200, 60, 0.7, 2500)
    return reverb(distorsion(x, 3), 0.4, 0.15)


def jefe_aturdido():
    """Aturdido por la Onda de eco: quejido grave y ronco que se apaga, sin notas musicales (nada de "mareo" de RPG)."""
    n = n_(1.1)
    quejido = rugido(1.1, 1.6) * linea(n, (0, 0), (0.08, 1), (0.5, 0.6), (1, 0))
    aire = pb(ruido(n), linea(n, (0, 900), (1, 250))) * linea(n, (0, 0), (0.05, 1), (1, 0)) * 0.3
    return reverb(mezcla(quejido, aire), 0.8, 0.2)


def jefe_aviso():
    n = n_(0.13)
    ping = lambda f: pb(osc(f, n, "cuadrada"), 3000) * env(n, 0.002, 5)
    return reverb(colocar([(0, ping(1320)), (0.17, ping(1760))]), 0.6, 0.2)


def jefe_muerte():
    n = n_(3.2)
    voz = pb(osc(expo(n, 400, 30), n, "sierra"), linea(n, (0, 3000), (1, 200)))
    voz = voz * (1 - linea(n, (0, 0), (1, 1))) + bitcrush(voz, 4, 8) * linea(n, (0, 0), (1, 1))
    voz *= linea(n, (0, 0), (0.05, 1), (0.85, 0.7), (1, 0))
    retumbo = pb(ruido(n), 200) * linea(n, (0, 0), (0.2, 1), (1, 0)) * 0.8
    x = mezcla(voz, retumbo)
    trozo = x[n_(2.0):n_(2.06)]
    tartamudeo = [(3.0 + k * 0.07, trozo * 0.8 ** k) for k in range(7)]
    return reverb(colocar([(0, x)] + tartamudeo), 3.0, 0.4)


# ================================================================ Nivel 5: Camazotz
def camazotz_chillido():
    n = n_(1.0)
    f = linea(n, (0, 1600), (0.15, 2600), (0.6, 2300), (1, 1500)) * (1 + 0.06 * osc(32, n))
    x = banda(osc(f, n, "sierra"), 1200, 6000) + banda(ruido(n), 2500, 7000) * 0.5
    x = distorsion(normalizar(x) * env(n, 0.02, 3), 2)
    return reverb(eco(x, 0.09, 0.3, 3), 1.2, 0.25)


def camazotz_dolor():
    """Grito de dolor al estrellarse tras fallar la picada: chillido que sube, se quiebra y cae, con cuerpo grave."""
    n = n_(1.0)
    f = linea(n, (0, 2400), (0.08, 3300), (0.3, 2700), (1, 1100)) * (1 + 0.08 * osc(17, n))
    grito = banda(osc(f, n, "sierra"), 1000, 6500) + banda(ruido(n), 2000, 6000) * 0.35
    grito = normalizar(grito) * linea(n, (0, 0), (0.04, 1), (0.35, 0.85), (1, 0))
    cuerpo = rugido(1.0, 3.5) * 0.45
    return reverb(eco(distorsion(mezcla(grito, cuerpo), 2.5), 0.08, 0.25, 2), 1.0, 0.25)


def camazotz_aleteo():
    def aleta():
        n = n_(0.16)
        return pb(ruido(n), linea(n, (0, 600), (1, 150))) * env(n, 0.01, 5) + osc(expo(n, 110, 60), n) * env(n, 0.005, 6) * 0.5
    return reverb(colocar([(i * 0.2, aleta()) for i in range(4)]), 0.6, 0.15)


def camazotz_picada():
    n = n_(1.4)
    forma = linea(n, (0, 0), (0.6, 1), (1, 0))
    viento = pa(pb(ruido(n), linea(n, (0, 400), (0.6, 4500), (1, 600))), 200) * forma
    zumbido = osc(expo(n, 1100, 350), n) * forma * 0.2
    return mezcla(viento, zumbido)


def camazotz_enjambre():
    total = 3.0
    n = n_(total)
    aleteo = pb(ruido(n), 1500) * ((0.5 + 0.5 * osc(22, n)) ** 2) * linea(n, (0, 0), (0.2, 1), (0.8, 1), (1, 0)) * 0.5
    chirridos = []
    for _ in range(60):
        f = rng.uniform(4000, 7000)
        chirridos.append((rng.uniform(0.1, 2.7), chirrido(rng.uniform(0.03, 0.06), f, f * 0.7) * rng.uniform(0.2, 0.6)))
    return reverb(mezcla(aleteo, colocar(chirridos, total)), 1.0, 0.3)


def camazotz_murcielago():
    return reverb(colocar([(t, chirrido(0.05, 6000, 3500)) for t in (0, 0.09, 0.2)]), 0.5, 0.2)


# ============================================================ Nivel 6: Tezcatlipoca
def tezca_rayo_humo():
    n = n_(1.0)
    forma = linea(n, (0, 0), (0.15, 1), (1, 0))
    humo = pb(ruido(n), linea(n, (0, 300), (0.3, 3000), (1, 500))) * forma
    tono = pb(osc(220 + 30 * osc(5, n), n, "sierra"), 800) * forma * 0.4
    brillo = osc(1760, n) * forma * 0.08
    return reverb(mezcla(humo, tono, brillo), 1.5, 0.35)


def tezca_espejo():
    n = n_(1.6)
    x = np.zeros(n)
    for i, (r, a) in enumerate(((1, 1), (2.76, 0.6), (5.40, 0.35), (8.93, 0.2))):
        f = 1100 * r
        x += (osc(f, n) + osc(f + 1.5, n)) * 0.5 * a * env(n, 0.001, 3 + 2 * i)
    return reverb(x, 2.0, 0.4)


def tezca_garras():
    def zarpazo():
        n = n_(0.14)
        return pa(ruido(n), linea(n, (0, 2000), (1, 6000))) * env(n, 0.005, 8)
    return reverb(colocar([(i * 0.12, zarpazo()) for i in range(3)]), 0.5, 0.15)


def tezca_rugido():
    return reverb(rugido(1.8), 1.2, 0.25)


def tezca_transformacion():
    n = n_(1.8)
    oleada = pb(ruido(n), linea(n, (0, 200), (1, 2500))) * linea(n, (0, 0), (1, 1)) ** 2
    subida = pb(osc(expo(n, 100, 400), n, "sierra"), 1500) * linea(n, (0, 0), (1, 1)) ** 2 * 0.4
    return reverb(colocar([(0, mezcla(oleada, subida)), (1.6, rugido(1.2, 0.9))]), 1.5, 0.3)


# ==================================================================== Nivel 7: Supay
def supay_bola_fuego():
    n = n_(1.0)
    forma = linea(n, (0, 0), (0.2, 1), (1, 0))
    llama = pb(ruido(n), linea(n, (0, 400), (0.3, 2200), (1, 600))) * forma
    grave = pb(ruido(n), 150) * forma * 0.8
    return distorsion(mezcla(llama, grave, crepitar(n) * forma), 1.5)


def supay_rafaga():
    n = n_(1.8)
    forma = linea(n, (0, 0), (0.1, 1), (0.8, 0.9), (1, 0))
    rugido_llama = pb(ruido(n), 900) * (0.6 + 0.4 * lento(n, 6)) * forma
    sub = osc(70, n) * forma * 0.3
    return distorsion(mezcla(rugido_llama, sub, crepitar(n, 0.008) * forma), 1.5)


def supay_embestida():
    pasos = [(t, golpe_grave(0.3)) for t in (0, 0.38, 0.66, 0.86, 1.0)]
    n = n_(1.3)
    viento = pb(ruido(n), linea(n, (0, 200), (1, 1500))) * linea(n, (0, 0), (1, 1)) ** 2 * 0.5
    return reverb(colocar(pasos + [(0, viento)]), 0.8, 0.2)


def supay_temblor():
    n = n_(3.0)
    retumbo = pb(ruido(n), 90, 3) * (0.5 + 0.5 * lento(n, 4))
    sub = osc(32 + 3 * osc(0.7, n), n) * 0.5
    piedritas = colocar([(rng.uniform(0.2, 2.6), pa(ruido(n_(0.02)), 2000) * 0.15) for _ in range(12)], 3.0)
    x = normalizar(mezcla(normalizar(retumbo), sub)) * linea(n, (0, 0), (0.15, 1), (0.8, 1), (1, 0))
    return distorsion(mezcla(x, piedritas), 2)


def supay_roca():
    n = n_(0.8)
    impacto = pb(ruido(n), 1500) * env(n, 0.001, 10) + osc(expo(n, 140, 50), n) * env(n, 0.001, 7)
    restos = [(rng.uniform(0.05, 0.5), pa(ruido(n_(0.02)), 2000) * env(n_(0.02), 0.001, 4) * 0.3) for _ in range(6)]
    return reverb(colocar([(0, impacto)] + restos), 0.6, 0.2)


def supay_amaru():
    n = n_(1.4)
    siseo = pa(ruido(n), 3500) * linea(n, (0, 0), (0.3, 1), (0.85, 0.7), (1, 0)) * (0.8 + 0.2 * osc(9, n))
    presencia = pb(osc(110, n, "sierra"), 400) * linea(n, (0, 0), (0.3, 1), (1, 0)) * 0.15
    return mezcla(siseo, presencia)


def supay_crecer():
    n = n_(2.0)
    crece = linea(n, (0, 0), (0.9, 1), (1, 0))
    dron = pb(osc(expo(n, 50, 110), n, "sierra") + osc(expo(n, 75, 165), n, "sierra") * 0.6, linea(n, (0, 300), (1, 2000)))
    retumbo = pb(ruido(n), 200) * 0.6
    return reverb(distorsion(mezcla(dron, retumbo) * crece, 2), 1.5, 0.3)


# =============================================================== Nivel 8: El Olvido
def olvido_borrado():
    piezas, t = [], 0.0
    while t < 1.1:
        d = rng.uniform(0.02, 0.08)
        n = n_(d)
        if rng.random() < 0.8:
            s = osc(rng.uniform(200, 1200), n, "cuadrada")
            s = bitcrush(s * env(n, 0.001, 1), int(rng.integers(3, 7)), int(rng.integers(2, 13)))
            piezas.append((t, s * (1 - t / 1.2)))
        t += d
    n = n_(1.2)
    soplo = pa(ruido(n), linea(n, (0, 4000), (1, 400))) * linea(n, (0, 1), (1, 0)) ** 2 * 0.3
    return eco(colocar(piezas + [(0, soplo)]), 0.05, 0.35, 4)


def olvido_tinta_ola():
    total = 2.2
    n = n_(total)
    forma = linea(n, (0, 0), (0.35, 1), (1, 0))
    agua = pb(ruido(n), linea(n, (0, 300), (0.35, 1800), (1, 250))) * forma
    oscuro = pb(osc(55, n, "sierra"), 300) * forma * 0.3
    bur = burbujas(total, 70, peso=lambda: abs(rng.normal(0.8, 0.5)) % total) * 0.6
    return reverb(mezcla(agua, oscuro, bur), 1.5, 0.3)


def olvido_geiser():
    total = 1.6
    n = n_(total)
    forma = linea(n, (0, 0.2), (0.3, 1), (1, 0))
    chorro = pa(pb(ruido(n), linea(n, (0, 300), (0.35, 5000), (1, 1500))), 100) * forma
    sub = osc(expo(n, 60, 40), n) * forma * 0.5
    bur = burbujas(total, 90, 300, 1200, peso=lambda: rng.uniform(0.3, 1.3)) * 0.5
    return reverb(mezcla(chorro, sub, bur), 1.2, 0.25)


def olvido_latido():
    n = n_(1.0)
    zumbido = (osc(110, n) + osc(165, n) * 0.5) * linea(n, (0, 0), (0.1, 1), (1, 0)) * 0.15
    golpes = [(0, golpe_grave(0.25, 70, 38, 0.2)), (0.28, golpe_grave(0.25, 66, 36, 0.2) * 0.7)]
    return reverb(colocar(golpes + [(0, zumbido)]), 1.5, 0.3)


def olvido_paginas():
    piezas = []
    for _ in range(25):
        d = rng.uniform(0.03, 0.08)
        piezas.append((abs(rng.normal(0, 0.5)) % 1.4, pa(ruido(n_(d)), 1500) * env(n_(d), 0.003, 4) * rng.uniform(0.3, 1)))
    n = n_(1.4)
    soplo = pb(ruido(n), 1200) * linea(n, (0, 1), (1, 0)) * 0.25
    return reverb(colocar(piezas + [(0, soplo)]), 0.5, 0.15)


def olvido_tormenta():
    total = 3.5
    n = n_(total)
    tt = np.arange(n) / SR
    remolino = banda(ruido(n), 150, 600 + 400 * np.sin(2 * np.pi * 1.2 * tt)) * (0.4 + 0.6 * lento(n, 1.5))
    remolino *= linea(n, (0, 0), (0.1, 1), (0.85, 1), (1, 0))
    m = n_(2.0)
    trueno = pa(ruido(m), 800) * env(m, 0.001, 25) + pb(ruido(m), 150) * env(m, 0.01, 3) * 1.5
    chispas = [(rng.uniform(0.3, 3.0), bitcrush(osc(rng.uniform(800, 2500), n_(0.04), "cuadrada") * 0.2, 3, 6)) for _ in range(8)]
    return reverb(colocar([(0, normalizar(remolino) * 0.6), (1.2, trueno)] + chispas), 2.0, 0.3)


def olvido_rayo():
    """Rayo que cae: chasquido seco con dos rebotes eléctricos, un zumbido digital y el trueno que retumba."""
    total = 2.6
    m = n_(0.14)
    chasquido = lambda amp: pa(ruido(m), 1200) * env(m, 0.0005, 30) * amp
    z = n_(0.12)
    zap = bitcrush(osc(expo(z, 3200, 250), z, "cuadrada") * env(z, 0.001, 5), 5, 3) * 0.35
    n = n_(total)
    trueno = pb(ruido(n), 220) * (0.55 + 0.45 * lento(n, 7)) * env(n, 0.03, 3.5) * 1.6
    boom = osc(expo(n, 55, 32), n) * env(n, 0.01, 5) * 0.6
    x = colocar([(0, chasquido(1.0)), (0.035, chasquido(0.7)), (0.08, chasquido(0.5)), (0, zap), (0.02, trueno), (0.02, boom)])
    return reverb(distorsion(x, 1.8), 1.6, 0.3)


def _voz_olvido(seg, grave, chirrido_amt=0.25, glitch=0.3):
    """Voz de El Olvido: dos rugidos desafinados (grave y medio), un chirrido agudo encima y bits que se rompen."""
    n = n_(seg)
    v = mezcla(rugido(seg, grave), rugido(seg, grave * 2.3) * 0.5)[:n]
    f = linea(n, (0, 900), (0.2, 1500), (0.7, 1300), (1, 700)) * (1 + 0.05 * osc(23, n))
    chirrido_ = banda(osc(f, n, "sierra"), 1200, 5000) * linea(n, (0, 0), (0.15, 1), (0.8, 0.8), (1, 0)) * chirrido_amt
    sub = osc(expo(n, 45, 30), n) * linea(n, (0, 0), (0.1, 1), (1, 0)) * 0.4
    x = normalizar(mezcla(v, chirrido_, sub))
    roto = bitcrush(x, 5, 6)
    return x * (1 - glitch * linea(n, (0, 0), (1, 1))) + roto * glitch * linea(n, (0, 0), (1, 1))


def olvido_rugido():
    """Rugido largo (aparece, cambia de fase, surge la forma real)."""
    return reverb(distorsion(_voz_olvido(2.6, 0.7), 2), 2.5, 0.4)


def olvido_grito():
    """Grito corto al atacar."""
    return reverb(distorsion(_voz_olvido(1.3, 1.3, 0.35, 0.4), 2), 1.5, 0.3)


def olvido_presencia():
    """Bucle de 10 s de la forma real (fase 3): dron que respira, latido lento, susurros y una disonancia que tiembla."""
    total = 10.0 + 2.0
    n = n_(total)
    tt = np.arange(n) / SR
    dron = pb(osc(36.7, n, "sierra") + osc(55, n, "sierra") * 0.6, 220) * (0.7 + 0.3 * np.sin(2 * np.pi * tt / 5)) * 0.6
    ciclo = (tt % 5) / 5                                   # una respiración cada 5 s
    aire = np.interp(ciclo, [0, 0.35, 0.45, 0.85, 1], [0, 1, 0.3, 0.8, 0])
    respira = banda(ruido(n), 250, 1100) * aire * 0.35
    susurros = banda(ruido(n), 2200, 6000) * lento(n, 6) ** 3 * 0.25
    latidos = colocar([(t, golpe_grave(0.3, 60, 34, 0.2) * a) for k in range(int(total / 2.5) + 1)
                       for t, a in ((k * 2.5, 0.7), (k * 2.5 + 0.3, 0.5))], total)
    disonancia = (osc(110, n) + osc(116.5, n)) * (0.6 + 0.4 * osc(0.2, n)) * 0.06
    x = mezcla(dron, respira, susurros, reverb(latidos, 2.0, 0.4)[:n], disonancia)
    return normalizar(bucle(x, 2.0), 0.89)


def olvido_marea():
    total = 3.0
    n = n_(total)
    forma = linea(n, (0, 0), (0.5, 1), (1, 0))
    agua = pb(ruido(n), linea(n, (0, 200), (0.4, 1200), (0.6, 1500), (1, 200))) * forma
    dron = pb(osc(41.2, n, "sierra") + osc(61.7, n, "sierra") * 0.5, 250) * forma * 0.4
    bur = burbujas(total, 80, peso=lambda: rng.uniform(0.6, 2.4)) * 0.4
    return reverb(mezcla(agua, dron, bur), 2.0, 0.3)


# ======================================================= AMBIENTE (bucles de 12 s)
LARGO, CRUCE = 12.0, 2.0


def _amb(x, pico=0.55):
    return normalizar(bucle(x[:n_(LARGO + CRUCE)], CRUCE), pico)


def amb_5_mayas():
    total = LARGO + CRUCE
    n = n_(total)
    viento = pb(ruido(n), 500) * (0.3 + 0.7 * lento(n, 0.3)) * 0.6
    insecto1 = osc(4800, n) * (0.5 + 0.5 * osc(28, n)) ** 4 * lento(n, 0.4) ** 3 * 0.12
    insecto2 = osc(3900, n) * (0.5 + 0.5 * osc(19, n)) ** 4 * lento(n, 0.3) ** 3 * 0.10
    aves = []
    for _ in range(6):
        t0 = rng.uniform(0.5, total - 1)
        for k in range(int(rng.integers(2, 4))):
            aves.append((t0 + k * 0.12, chirrido(0.08, 2200, 3200) * 0.15))
    dron = (osc(55, n) * 0.15 + osc(82.5, n) * 0.1)
    return _amb(mezcla(viento, insecto1, insecto2, reverb(colocar(aves, total), 1.5, 0.4), dron))


def amb_6_aztecas():
    total = LARGO + CRUCE
    n = n_(total)
    viento = pa(pb(ruido(n), 1200), 200) * lento(n, 0.25) * 0.5
    dron = pb(osc(49, n, "sierra") + osc(73.5, n, "sierra") * 0.7, 250) * 0.35
    tambores = colocar([(t, golpe_grave(0.4, 90, 45, 0.3) * 0.35) for t in (1.0, 4.0, 7.0, 10.0, 13.0)], total)
    brasero = crepitar(n, 0.0015) * 0.15
    return _amb(mezcla(viento, dron, reverb(tambores, 2.5, 0.6), brasero))


def amb_7_incas():
    total = LARGO + CRUCE
    n = n_(total)
    fc = 700 + 500 * lento(n, 0.2)
    silbido = pa(pb(ruido(n), fc * 1.1), fc * 0.9) * (0.3 + 0.7 * lento(n, 0.3)) * 1.5
    viento = pb(ruido(n), 300) * lento(n, 0.2) * 0.6
    dron = (osc(65.4, n) + osc(98, n) * 0.6 + osc(98.4, n) * 0.4) * 0.12
    return _amb(mezcla(silbido, viento, dron))


def amb_8_archivo():
    total = LARGO + CRUCE
    n = n_(total)
    dron = (osc(41.2, n) + osc(41.6, n) + osc(123.5, n) * 0.3) * (0.7 + 0.3 * osc(1 / 6, n)) * 0.25
    zumbido = pb(ruido(n), 400) * 0.15
    tics, t = [], 0.3
    while t < total - 0.5:
        tics.append((t, bitcrush(osc(rng.uniform(2000, 4000), n_(0.03), "cuadrada") * env(n_(0.03), 0.001, 4), 4, 4) * 0.12))
        t += rng.uniform(0.4, 1.5)
    hojas = [(rng.uniform(0.5, total - 1), pa(ruido(n_(0.06)), 1500) * env(n_(0.06), 0.003, 4) * 0.12) for _ in range(10)]
    gotas = [(rng.uniform(0.5, total - 1), chirrido(0.05, 400, 700) * 0.15) for _ in range(6)]
    return _amb(mezcla(dron, zumbido, reverb(colocar(tics + hojas + gotas, total), 3.0, 0.5)))


def amb_arena_jefe():
    total = LARGO + CRUCE
    n = n_(total)
    periodo = LARGO / 14
    pulso = colocar([(k * periodo, golpe_grave(0.3, 60, 35, 0.1) * 0.5) for k in range(int(total / periodo) + 1)], total)
    dron = pb(osc(55, n, "sierra") + osc(58.3, n, "sierra"), 400) * 0.3
    cuerda = (osc(880, n) + osc(932, n)) * (0.6 + 0.4 * osc(0.25, n)) * 0.03
    return _amb(mezcla(reverb(pulso, 1.5, 0.3), dron, cuerda))


# ======================================================================== catalogo
SONIDOS = {
    # nombre: (funcion, carpeta, descripcion)
    "jefe_aparece": (jefe_aparece, "Jefes", "Comun: el jefe entra en la arena (retumbo grave que crece)."),
    "jefe_cambio_fase": (jefe_cambio_fase, "Jefes", "Comun: subida glitch y golpe al pasar de fase."),
    "jefe_dano": (jefe_dano, "Jefes", "Comun: el jefe recibe un golpe."),
    "jefe_aturdido": (jefe_aturdido, "Jefes", "Comun: el jefe queda aturdido por la Onda de eco (quejido grave)."),
    "jefe_aviso": (jefe_aviso, "Jefes", "Comun: aviso antes de un ataque fuerte (dos pitidos)."),
    "jefe_muerte": (jefe_muerte, "Jefes", "Comun: derrota del jefe (cae de tono, se rompe en bits y tartamudea)."),
    "camazotz_chillido": (camazotz_chillido, "Jefes", "Camazotz: chillido de murcielago gigante."),
    "camazotz_dolor": (camazotz_dolor, "Jefes", "Camazotz: grito de dolor al estrellarse tras fallar la picada."),
    "camazotz_aleteo": (camazotz_aleteo, "Jefes", "Camazotz: aleteo (4 batidas)."),
    "camazotz_picada": (camazotz_picada, "Jefes", "Camazotz: picada (viento que pasa)."),
    "camazotz_enjambre": (camazotz_enjambre, "Jefes", "Camazotz: enjambre de murcielagos."),
    "camazotz_murcielago": (camazotz_murcielago, "Jefes", "Camazotz: un murcielago pequeno."),
    "tezca_rayo_humo": (tezca_rayo_humo, "Jefes", "Tezcatlipoca: rayo de humo."),
    "tezca_espejo": (tezca_espejo, "Jefes", "Tezcatlipoca: espejo que aparece o rebota un rayo (cristal)."),
    "tezca_garras": (tezca_garras, "Jefes", "Tezcatlipoca jaguar: tres zarpazos."),
    "tezca_rugido": (tezca_rugido, "Jefes", "Tezcatlipoca jaguar: rugido."),
    "tezca_transformacion": (tezca_transformacion, "Jefes", "Tezcatlipoca: se transforma en jaguar (humo que sube + rugido)."),
    "supay_bola_fuego": (supay_bola_fuego, "Jefes", "Supay: bola de fuego."),
    "supay_rafaga": (supay_rafaga, "Jefes", "Supay: rafaga de fuego larga."),
    "supay_embestida": (supay_embestida, "Jefes", "Supay: embestida (pisadas que aceleran)."),
    "supay_temblor": (supay_temblor, "Jefes", "Supay: hundimiento / temblor de tierra."),
    "supay_roca": (supay_roca, "Jefes", "Supay: roca que cae (lluvia de rocas)."),
    "supay_amaru": (supay_amaru, "Jefes", "Supay: aparece un amaru (siseo de serpiente)."),
    "supay_crecer": (supay_crecer, "Jefes", "Supay: crece al cambiar de fase."),
    "olvido_borrado": (olvido_borrado, "Jefes", "El Olvido: borrado glitch (HUD que se borra)."),
    "olvido_tinta_ola": (olvido_tinta_ola, "Jefes", "El Olvido: ola de tinta."),
    "olvido_geiser": (olvido_geiser, "Jefes", "El Olvido: geiser de tinta."),
    "olvido_latido": (olvido_latido, "Jefes", "El Olvido: latido del nucleo de la forma real."),
    "olvido_paginas": (olvido_paginas, "Jefes", "El Olvido: paginas que vuelan."),
    "olvido_tormenta": (olvido_tormenta, "Jefes", "El Olvido: tormenta (remolino + trueno + chispas digitales)."),
    "olvido_rayo": (olvido_rayo, "Jefes", "El Olvido: un rayo de la tormenta (chasquido + trueno)."),
    "olvido_rugido": (olvido_rugido, "Jefes", "El Olvido: rugido largo (cambio de fase, surge la forma real)."),
    "olvido_grito": (olvido_grito, "Jefes", "El Olvido: grito corto al atacar."),
    "olvido_presencia": (olvido_presencia, "Jefes", "El Olvido: bucle de 10 s de la forma real (fase 3): respira, late y susurra."),
    "olvido_marea": (olvido_marea, "Jefes", "El Olvido: marea de tinta de lado a lado."),
    "amb_5_mayas": (amb_5_mayas, "Ambiente", "Bucle 12 s: selva maya (viento, insectos, aves, dron calido)."),
    "amb_6_aztecas": (amb_6_aztecas, "Ambiente", "Bucle 12 s: aztecas (viento seco, tambor lejano, brasero)."),
    "amb_7_incas": (amb_7_incas, "Ambiente", "Bucle 12 s: Andes (viento que silba, dron frio)."),
    "amb_8_archivo": (amb_8_archivo, "Ambiente", "Bucle 12 s: el Archivo (dron oscuro, tics digitales, hojas, gotas de tinta)."),
    "amb_arena_jefe": (amb_arena_jefe, "Ambiente", "Bucle 12 s: tension en la arena del jefe (pulso + dron disonante)."),
}


def guardar(ruta, x):
    datos = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(datos)


def escribir_indice():
    lineas = ["# Sonidos generados (Integrante 3)", "",
              "Generados con `Herramientas~/generar_sonidos.py` (sintesis por codigo, sin grabaciones).", ""]
    for carpeta in ("Jefes", "Ambiente"):
        lineas += [f"## {carpeta}", "", "| Archivo | Que es | Duracion |", "|---|---|---|"]
        for nombre, (_, c, desc) in SONIDOS.items():
            ruta = os.path.join(RAIZ, c, nombre + ".wav")
            if c == carpeta and os.path.exists(ruta):
                with wave.open(ruta) as w:
                    dur = w.getnframes() / w.getframerate()
                lineas.append(f"| `{c}/{nombre}.wav` | {desc} | {dur:.1f} s |")
        lineas.append("")
    with open(os.path.join(RAIZ, "INDICE.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lineas))
    escribir_escucha()


def escribir_escucha():
    """Pagina para escuchar todo en el navegador (doble clic en escuchar.html)."""
    filas = []
    for nombre, (_, c, desc) in SONIDOS.items():
        if os.path.exists(os.path.join(RAIZ, c, nombre + ".wav")):
            bucle_attr = " loop" if c == "Ambiente" else ""
            filas.append(f'<div class="f"><b>{nombre}</b><span>{desc}</span>'
                         f'<audio controls preload="none"{bucle_attr} src="../{c}/{nombre}.wav"></audio></div>')
    html = ("<!DOCTYPE html><html lang='es'><meta charset='utf-8'><title>Sonidos Integrante 3</title><style>"
            "body{background:#0d0d12;color:#ddd;font:14px system-ui;max-width:900px;margin:30px auto}"
            ".f{display:grid;grid-template-columns:200px 1fr 300px;gap:12px;align-items:center;"
            "padding:6px 0;border-bottom:1px solid #222}span{color:#999}</style>"
            "<h1>Sonidos de jefes y ambiente</h1><p>Al darle play a uno se detiene el anterior.</p>"
            + "".join(filas) +
            "<script>document.addEventListener('play',e=>{document.querySelectorAll('audio')"
            ".forEach(a=>{if(a!==e.target)a.pause()})},true)</script></html>")
    with open(os.path.join(RAIZ, "Herramientas~", "escuchar.html"), "w", encoding="utf-8") as f:
        f.write(html)


def main(args):
    global rng
    if "--lista" in args:
        print("\n".join(SONIDOS))
        return
    desconocidos = [a for a in args if a not in SONIDOS]
    if desconocidos:
        sys.exit("No existen: " + ", ".join(desconocidos) + " (usa --lista)")
    for nombre in args or SONIDOS:
        fn, carpeta, _ = SONIDOS[nombre]
        rng = np.random.default_rng(zlib.crc32(nombre.encode()))
        x = fn()
        if carpeta == "Jefes" and not nombre.endswith("_presencia"):   # los bucles no se recortan
            x = recortar_cola(normalizar(x))
        os.makedirs(os.path.join(RAIZ, carpeta), exist_ok=True)
        ruta = os.path.join(RAIZ, carpeta, nombre + ".wav")
        guardar(ruta, x)
        print(f"escrito {carpeta}/{nombre}.wav  ({len(x) / SR:.1f} s)")
    escribir_indice()


if __name__ == "__main__":
    main(sys.argv[1:])
