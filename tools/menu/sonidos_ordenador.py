#!/usr/bin/env python3
"""
THE FOG — sonidos del ordenador del menú (hilo menú 2, rehecho por el coordinador el 2/12/2026).

El ordenador del escritorio es un PC de 1987 como los que había en España: un Amstrad PC1512 (el compatible que más se
vendió en Europa; ratón de dos botones de serie, monitor CGA en color de 15,7 kHz con la fuente de alimentación dentro y
disquetera de 5¼"). Cada sonido se construye a partir de lo que hace físicamente el aparato, no con pitidos:

  tecla_N        teclado de recorrido completo y clic de muelle (la familia del IBM Model M de 1985): el muelle que se
                 dobla (chasquido seco + «ping» metálico de 3–6 kHz que se apaga), la tecla que toca fondo contra la
                 placa (plástico, 0,9–2,5 kHz) con el golpe sordo de la carcasa, y la subida 90–140 ms después.
  enter_N        la tecla INTRO ISO (la grande en forma de L de los teclados españoles): más masa, resonancias más bajas,
                 el alambre estabilizador que tintinea y un golpe más hondo.
  raton_clic_N   botón de ratón de bola de la época: microinterruptor (dos chasquidos casi pegados), la concha de plástico
                 hueca que resuena y la suelta 70–110 ms después, más flojita.
  raton_rodar_bucle   la bola de goma rodando sobre la alfombrilla: ruido grave y granuloso (el juego lo sube con la
                 velocidad del ratón; quieto, no suena).
  crt_encendido  el monitor al encenderse: el relé, el «ker-thunk» del desmagnetizado (zumbido de 50 Hz de la red
                 española que se apaga en ~0,8 s), el chasquido de la alta tensión y el pitido del fly-back (15,6 kHz) que
                 se asienta.
  crt_bucle      el monitor encendido: el pitido de 15,6 kHz muy bajo, el zumbido de 50/100 Hz del transformador y un
                 siseo de estática.
  disquetera     al empezar partida: la disquetera de 5¼" que arranca el motor, busca pista (traqueteo del cabezal) y lee.

Todo con semilla fija (se puede rehacer igual). Salida: Assets/Resources/Audio/Menu/Ordenador/*.wav (44,1 kHz, 16 bits,
mono). Uso: python3 tools/menu/sonidos_ordenador.py [carpeta_salida]
"""
import os
import sys
import wave

import numpy as np
from scipy import signal

SR = 44100
RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SALIDA = sys.argv[1] if len(sys.argv) > 1 else os.path.join(RAIZ, "Assets", "Resources", "Audio", "Menu", "Ordenador")


def t_(seg):
    return np.arange(int(seg * SR)) / SR


def modo(f, decae, dur, amp=1.0, fase=0.0, r=None):
    """Resonancia amortiguada (un modo de vibración): seno que se apaga con constante 'decae' (s)."""
    t = t_(dur)
    if r is not None:
        f = f * (1 + r.uniform(-0.03, 0.03))
        decae = decae * (1 + r.uniform(-0.15, 0.15))
    return amp * np.sin(2 * np.pi * f * t + fase) * np.exp(-t / decae)


def ruido_banda(r, dur, lo, hi, decae=None, orden=2):
    n = r.standard_normal(int(dur * SR))
    b, a = signal.butter(orden, [lo / (SR / 2), min(hi, SR / 2 - 100) / (SR / 2)], btype="band")
    x = signal.lfilter(b, a, n)
    if decae:
        x *= np.exp(-t_(dur) / decae)
    return x


def S(*xs):
    """Suma señales de distinta longitud (rellena con silencio)."""
    xs = [np.atleast_1d(np.asarray(v, dtype=float)) for v in xs]
    n = max(len(v) for v in xs)
    out = np.zeros(n)
    for v in xs:
        out[: len(v)] += v
    return out


def mezclar(destino, x, en):
    i = int(en * SR)
    j = min(len(destino), i + len(x))
    destino[i:j] += x[: j - i]


def sala(x, r, cantidad=0.18):
    """El cuarto: dos reflejos de la mesa y la pared y una cola corta y apagada (una habitación pequeña de madera)."""
    y = x.copy()
    for retardo, g in ((0.0037, 0.32), (0.0071, 0.18), (0.0123, 0.1)):
        d = int(retardo * SR)
        y[d:] += g * cantidad * 3 * x[: len(x) - d]
    cola = r.standard_normal(int(0.16 * SR)) * np.exp(-t_(0.16) / 0.045)
    b, a = signal.butter(2, 2500 / (SR / 2))
    cola = signal.lfilter(b, a, cola)
    y = y + cantidad * signal.fftconvolve(x, cola)[: len(x)] * 0.02
    return y


def normalizar(x, pico):
    m = np.max(np.abs(x)) or 1.0
    return x / m * pico


def guardar(nombre, x, pico=0.7, cola=0.02):
    x = np.concatenate([x, np.zeros(int(cola * SR))])
    x = normalizar(x, pico)
    # Fundido corto al final para que no chasquee.
    if cola > 0:
        f = min(len(x), int(0.01 * SR))
        x[-f:] *= np.linspace(1, 0, f)
    os.makedirs(SALIDA, exist_ok=True)
    ruta = os.path.join(SALIDA, nombre + ".wav")
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    return ruta


def chasquido(r, dur=0.004, lo=1800, hi=12000, decae=0.0009):
    return ruido_banda(r, dur, lo, hi, decae, orden=2)


# --------------------------------------------------------------------------------------------- teclado


def tecla(r, grande=False):
    dur = 0.32
    x = np.zeros(int(dur * SR))
    # 1. El muelle que se dobla: chasquido seco y el «ping» del muelle.
    mezclar(x, chasquido(r) * 0.9, 0.0)
    ping = S(*[modo(f, d, 0.12, a, r=r) for f, d, a in ((3150, 0.035, 0.10), (4720, 0.028, 0.07), (6180, 0.02, 0.05))])
    mezclar(x, ping * (1.3 if grande else 1.0), 0.0004)
    # 2. La tecla toca fondo contra la placa (8–12 ms después): plástico + golpe de la carcasa.
    fondo = r.uniform(0.008, 0.012) + (0.003 if grande else 0)
    if grande:
        plast = [(640, 0.016, 0.9), (1120, 0.012, 0.7), (1880, 0.009, 0.45), (2700, 0.006, 0.25)]
        caja = modo(165, 0.03, 0.12, 0.8, r=r)
    else:
        plast = [(930, 0.012, 0.8), (1580, 0.009, 0.6), (2420, 0.007, 0.4), (3400, 0.005, 0.2)]
        caja = modo(215, 0.022, 0.1, 0.5, r=r)
    golpe = S(*[modo(f, d, 0.08, a, r=r) for f, d, a in plast], ruido_banda(r, 0.03, 700, 4200, 0.004) * 0.9, caja)
    mezclar(x, golpe * (1.25 if grande else 1.0), fondo)
    if grande:
        # El alambre estabilizador de la INTRO: un tintineo metálico corto y algo de traqueteo.
        alambre = S(modo(2830, 0.03, 0.1, 0.12, r=r), modo(4410, 0.02, 0.1, 0.06, r=r))
        mezclar(x, alambre, fondo + 0.002)
        mezclar(x, ruido_banda(r, 0.012, 2000, 6000, 0.003) * 0.25, fondo + 0.006)
    # 3. La subida: el muelle se endereza y la tecla choca arriba (más flojo, algo más agudo).
    sube = r.uniform(0.095, 0.14) + (0.02 if grande else 0)
    mezclar(x, chasquido(r, decae=0.0006) * 0.35, sube)
    arriba = S(*[modo(f * 1.12, d, 0.06, a * 0.45, r=r) for f, d, a in plast[:3]], modo(3300, 0.02, 0.06, 0.04, r=r))
    mezclar(x, arriba, sube + 0.002)
    return sala(x, r, 0.2)


# --------------------------------------------------------------------------------------------- ratón


def raton_clic(r):
    dur = 0.24
    x = np.zeros(int(dur * SR))
    concha = [(2250, 0.007, 0.6), (3650, 0.005, 0.45), (5600, 0.0035, 0.3), (1150, 0.009, 0.3)]
    # Pulsar: el microinterruptor hace dos chasquidos casi pegados.
    for k, en in enumerate((0.0, r.uniform(0.0003, 0.0007))):
        mezclar(x, chasquido(r, 0.003, 2500, 14000, 0.0004) * (1.0 if k == 0 else 0.6), en)
    mezclar(x, S(*[modo(f, d, 0.05, a, r=r) for f, d, a in concha], modo(320, 0.012, 0.05, 0.25, r=r)), 0.0002)
    # Soltar: más flojo y un pelo más agudo.
    suelta = r.uniform(0.07, 0.11)
    mezclar(x, chasquido(r, 0.003, 3000, 14000, 0.0003) * 0.55, suelta)
    mezclar(x, S(*[modo(f * 1.08, d, 0.04, a * 0.45, r=r) for f, d, a in concha]), suelta + 0.0002)
    return sala(x, r, 0.14)


def raton_rodar(r, dur=2.0):
    # La bola de goma sobre la alfombrilla: grave, sordo y granuloso, con los rodillos que traquetean un poco.
    n = int(dur * SR)
    base = signal.lfilter(*signal.butter(4, 420 / (SR / 2)), r.standard_normal(n))
    base = signal.lfilter(*signal.butter(2, 70 / (SR / 2), btype="high"), base)
    lento = signal.lfilter(*signal.butter(1, 9 / (SR / 2)), r.standard_normal(n))
    base *= 0.75 + 0.25 * lento / (np.max(np.abs(lento)) or 1)
    granos = (r.random(n) < 0.0025).astype(float) * r.uniform(0.3, 1.0, n)
    granos = signal.lfilter(*signal.butter(2, [500 / (SR / 2), 1800 / (SR / 2)], btype="band"), granos) * 6.0
    x = base / (np.max(np.abs(base)) or 1) + granos * 0.35
    # Bucle sin costura: mezcla cruzada del final con el principio.
    f = int(0.25 * SR)
    x[:f] = x[:f] * np.linspace(0, 1, f) + x[-f:] * np.linspace(1, 0, f)
    return x[:-f]


# --------------------------------------------------------------------------------------------- monitor CRT


def crt_encendido(r):
    dur = 2.4
    t = t_(dur)
    x = np.zeros(len(t))
    # El relé del interruptor.
    mezclar(x, S(chasquido(r, 0.004, 1500, 9000, 0.0008) * 0.6, modo(1400, 0.008, 0.05, 0.3, r=r)), 0.0)
    # El desmagnetizado: la bobina a 50 Hz de la red con sus armónicos, fuerte al principio y apagándose en ~0,8 s,
    # con el «thunk» grave del arranque.
    env = np.exp(-np.maximum(t - 0.03, 0) / 0.28) * (t > 0.03)
    zumbido = sum(a * np.sin(2 * np.pi * f * t) for f, a in ((50, 1.0), (100, 0.8), (150, 0.45), (200, 0.3), (250, 0.18), (300, 0.12)))
    zumbido = np.tanh(zumbido * 1.6) * env
    x += zumbido * 0.55
    mezclar(x, S(modo(62, 0.09, 0.4, 0.9, r=r), ruido_banda(r, 0.06, 60, 400, 0.02) * 0.6), 0.03)
    # La alta tensión que sube: un chasquido de estática y un crepitar breve sobre el cristal.
    mezclar(x, chasquido(r, 0.02, 2000, 16000, 0.003) * 0.35, 0.42)
    crep = ruido_banda(r, 0.5, 3000, 15000, orden=2) * (r.random(int(0.5 * SR)) < 0.01) * 0.6
    mezclar(x, crep * np.exp(-t_(0.5) / 0.15), 0.44)
    # El fly-back del CGA (15,7 kHz; PAL en monitores europeos baratos, 15,6) que se asienta y queda muy bajo.
    fb = 15625 + 300 * np.exp(-np.maximum(t - 0.4, 0) / 0.25)
    fase = 2 * np.pi * np.cumsum(fb) / SR
    x += np.sin(fase) * 0.035 * np.clip((t - 0.4) / 0.1, 0, 1) * (0.5 + 0.5 * np.exp(-np.maximum(t - 0.5, 0) / 0.6))
    return sala(x, r, 0.12)


def crt_bucle(r, dur=6.0):
    t = t_(dur)
    hum = 0.5 * np.sin(2 * np.pi * 50 * t) + 0.35 * np.sin(2 * np.pi * 100 * t) + 0.12 * np.sin(2 * np.pi * 150 * t)
    fb = np.sin(2 * np.pi * 15625 * t) * 0.05
    sis = ruido_banda(r, dur, 2500, 12000) * 0.08
    x = hum * 0.6 + fb + sis
    return x  # 50, 100, 150 Hz y 15625 Hz caben enteros en 6 s: el bucle no tiene costura.


# --------------------------------------------------------------------------------------------- disquetera


def disquetera(r):
    dur = 1.9
    t = t_(dur)
    x = np.zeros(len(t))
    # El motor que arranca (zumbido que sube de tono y se queda).
    fm = 70 + 30 * np.clip(t / 0.25, 0, 1)
    fase = 2 * np.pi * np.cumsum(fm) / SR
    motor = (np.sin(fase) + 0.4 * np.sin(2 * fase) + 0.2 * np.sin(3 * fase)) * 0.18
    motor *= np.clip(t / 0.08, 0, 1) * np.clip((dur - 0.15 - t) / 0.15, 0, 1)
    x += motor + ruido_banda(r, dur, 200, 2000) * 0.05 * np.clip(t / 0.1, 0, 1) * np.clip((dur - 0.15 - t) / 0.15, 0, 1)
    # El cabezal: la vuelta a la pista 0 (ráfaga de pasos) y unas cuantas búsquedas.
    def paso(fuerza=1.0):
        return S(chasquido(r, 0.006, 800, 7000, 0.0012) * 0.7, modo(520, 0.01, 0.04, 0.5, r=r), modo(1250, 0.006, 0.04, 0.3, r=r)) * fuerza
    en = 0.18
    for _ in range(12):
        mezclar(x, paso(0.8), en)
        en += 0.012
    en += 0.12
    for grupo in range(3):
        for _ in range(int(r.integers(2, 7))):
            mezclar(x, paso(0.6), en)
            en += r.uniform(0.006, 0.009)
        en += r.uniform(0.14, 0.3)
    # El brazo de carga que baja la cabeza sobre el disco (golpe sordo).
    mezclar(x, S(modo(140, 0.03, 0.12, 0.7, r=r), ruido_banda(r, 0.02, 200, 1500, 0.006) * 0.5), 0.14)
    return sala(x, r, 0.15)


def main():
    r = np.random.default_rng(1987)
    hechos = []
    for i in range(1, 7):
        hechos.append(guardar("tecla_%d" % i, tecla(r), 0.62))
    for i in range(1, 4):
        hechos.append(guardar("enter_%d" % i, tecla(r, grande=True), 0.72))
    for i in range(1, 5):
        hechos.append(guardar("raton_clic_%d" % i, raton_clic(r), 0.55))
    hechos.append(guardar("raton_rodar_bucle", raton_rodar(r), 0.5, cola=0))
    hechos.append(guardar("crt_encendido", crt_encendido(r), 0.7))
    hechos.append(guardar("crt_bucle", crt_bucle(r), 0.5, cola=0))
    hechos.append(guardar("disquetera", disquetera(r), 0.6))
    for h in hechos:
        print(os.path.relpath(h, RAIZ))


if __name__ == "__main__":
    main()
