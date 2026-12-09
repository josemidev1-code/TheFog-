#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Prepara la música de tensión y ambiente del juego (Hilo música 2, docs/hilos/musica-tension.md).

Baja las grabaciones CC0 de la tabla FUENTES (Freesound: la escucha previa en alta calidad, que no pide cuenta),
corta el trozo que se usa, lo limpia, lo deja en bucle o con fundidos, lo nivela y lo guarda en
Assets/Resources/Audio/Musica/ con el nombre que espera Assets/Resources/Sonido/musica.json.

    python3 tools/musica/preparar_musica.py                 # todo
    python3 tools/musica/preparar_musica.py --solo zona_mina acento_grave_1
    python3 tools/musica/preparar_musica.py --fuentes /ruta/con/los/originales

Hace falta ffmpeg (con libvorbis), numpy y scipy. Las descargas se guardan en --fuentes (por defecto, una carpeta
temporal) con el nombre <clave>.ogg; si en esa carpeta hay un <clave>.wav o <clave>.flac (el original bajado de
Freesound con cuenta), se usa ese en vez de la escucha previa.

Todo lo de aquí es CC0 (dominio público): se puede usar en un juego comercial y no obliga a nombrar a nadie.
Aun así, cada fuente está apuntada en tools/audio/FUENTES.md. Nada de esto se ha oído: los cortes y los niveles
salen de medir la señal. Los niveles finales se ajustan en musica.json, no aquí.
"""
import argparse
import os
import subprocess
import sys
import tempfile
from fractions import Fraction

import numpy as np
from scipy import ndimage, signal

SR = 44100

# clave: (autor, título, página, descarga)
FUENTES = {
    "178607": ("Trebblofang", "horror_background_atmosphere.flac",
               "https://freesound.org/people/Trebblofang/sounds/178607/",
               "https://cdn.freesound.org/previews/178/178607_925943-hq.ogg"),
    "322976": ("be-steele", "Piano Morte 1",
               "https://freesound.org/people/be-steele/sounds/322976/",
               "https://cdn.freesound.org/previews/322/322976_589889-hq.ogg"),
    "524852": ("burning-mir", "extremely terrifying drone",
               "https://freesound.org/people/burning-mir/sounds/524852/",
               "https://cdn.freesound.org/previews/524/524852_2098884-hq.ogg"),
    "342647": ("unfa", "Touching Piano Improvisation",
               "https://freesound.org/people/unfa/sounds/342647/",
               "https://cdn.freesound.org/previews/342/342647_1038806-hq.ogg"),
    "610532": ("szegvari", "Dark Sad Mood Orchestra Strings Piano Choir Cinematic Music Atmo Ambient Surround.wav",
               "https://freesound.org/people/szegvari/sounds/610532/",
               "https://cdn.freesound.org/previews/610/610532_2282212-hq.ogg"),
    "592545": ("szegvari", "Abadoned Cave Strings Sad Mood Atmo Background.wav",
               "https://freesound.org/people/szegvari/sounds/592545/",
               "https://cdn.freesound.org/previews/592/592545_2282212-hq.ogg"),
    "108247": ("BugInTheSYS", "Heartbeat.wav",
               "https://freesound.org/people/BugInTheSYS/sounds/108247/",
               "https://cdn.freesound.org/previews/108/108247_1871535-hq.ogg"),
    "347865": ("MrFossy", "Risset Horror.wav",
               "https://freesound.org/people/MrFossy/sounds/347865/",
               "https://cdn.freesound.org/previews/347/347865_129727-hq.ogg"),
    "470643": ("Aleks41", "Dark_Ambient.wav",
               "https://freesound.org/people/Aleks41/sounds/470643/",
               "https://cdn.freesound.org/previews/470/470643_6556800-hq.ogg"),
    "214161": ("RaspberryTickle", "Suspense Creepy Ominous Ambience",
               "https://freesound.org/people/RaspberryTickle/sounds/214161/",
               "https://cdn.freesound.org/previews/214/214161_3795287-hq.ogg"),
    "322979": ("be-steele", "Resonant Metallic Drone",
               "https://freesound.org/people/be-steele/sounds/322979/",
               "https://cdn.freesound.org/previews/322/322979_589889-hq.ogg"),
    "164272": ("Dredile", "Dark Ambience - Abandoned Fields",
               "https://freesound.org/people/Dredile/sounds/164272/",
               "https://cdn.freesound.org/previews/164/164272_1046667-hq.ogg"),
    "593511": ("szegvari", "Dark Ghostly Mine Fatory Atmo Atmosphere.wav",
               "https://freesound.org/people/szegvari/sounds/593511/",
               "https://cdn.freesound.org/previews/593/593511_2282212-hq.ogg"),
    "231562": ("Werra", "Dark Piano Tension",
               "https://freesound.org/people/Werra/sounds/231562/",
               "https://cdn.freesound.org/previews/231/231562_525427-hq.ogg"),
    "190500": ("RutgerMuller", "Upright Piano [B] Dark Low Random.wav",
               "https://freesound.org/people/RutgerMuller/sounds/190500/",
               "https://cdn.freesound.org/previews/190/190500_179538-hq.ogg"),
    "378249": ("CawawaC", "Asoada eerie movement creaking waterphone.wav",
               "https://freesound.org/people/CawawaC/sounds/378249/",
               "https://cdn.freesound.org/previews/378/378249_3795104-hq.ogg"),
    "333064": ("ceich93", "BowedCymbal_1.wav",
               "https://freesound.org/people/ceich93/sounds/333064/",
               "https://cdn.freesound.org/previews/333/333064_4457609-hq.ogg"),
    "219836": ("rubberduckie", "Cymbal Swell 3.wav",
               "https://freesound.org/people/rubberduckie/sounds/219836/",
               "https://cdn.freesound.org/previews/219/219836_1610257-hq.ogg"),
    "39664": ("markgia", "Cymbal Swish Short.wav",
              "https://freesound.org/people/markgia/sounds/39664/",
              "https://cdn.freesound.org/previews/39/39664_409133-hq.ogg"),
    "405612": ("DeVern", "Celliliililililili.wav",
               "https://freesound.org/people/DeVern/sounds/405612/",
               "https://cdn.freesound.org/previews/405/405612_2866779-hq.ogg"),
    "519083": ("Gammelsmurfen778", "Wailing Violins",
               "https://freesound.org/people/Gammelsmurfen778/sounds/519083/",
               "https://cdn.freesound.org/previews/519/519083_8947290-hq.ogg"),
}

CARPETA_FUENTES = os.path.join(tempfile.gettempdir(), "thefog_musica_fuentes")
CARPETA_SALIDA = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                               "..", "..", "Assets", "Resources", "Audio", "Musica"))


# ------------------------------------------------------------------ leer y guardar

def ruta_fuente(clave):
    """El original (wav, flac, aiff) si alguien lo ha dejado en la carpeta; si no, la escucha previa, que se baja."""
    for ext in (".wav", ".flac", ".aiff", ".aif"):
        p = os.path.join(CARPETA_FUENTES, clave + ext)
        if os.path.exists(p):
            return p
    p = os.path.join(CARPETA_FUENTES, clave + ".ogg")
    if not os.path.exists(p) or os.path.getsize(p) < 10000:
        os.makedirs(CARPETA_FUENTES, exist_ok=True)
        url = FUENTES[clave][3]
        print("   bajando", url)
        subprocess.run(["curl", "-fsSL", "--retry", "4", "--retry-delay", "3", "-A", "Mozilla/5.0", "-o", p, url],
                       check=True)
    return p


def leer(clave):
    """La grabación entera, en estéreo a 44,1 kHz, como matriz (muestras, 2) de -1 a 1."""
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", ruta_fuente(clave), "-ac", "2", "-ar", str(SR),
                        "-f", "f32le", "-"], capture_output=True, check=True)
    return np.frombuffer(r.stdout, dtype=np.float32).astype(np.float64).reshape(-1, 2)


def guardar(nombre, x, calidad=4):
    os.makedirs(CARPETA_SALIDA, exist_ok=True)
    destino = os.path.join(CARPETA_SALIDA, nombre + ".ogg")
    datos = np.clip(x, -1.0, 1.0).astype(np.float32).tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(calidad), "-map_metadata", "-1", "-bitexact", destino],
                   input=datos, check=True)
    print("%-18s %6.1f s   media %6.1f dBFS   pico %5.1f dBFS   %5d kB" % (
        nombre, len(x) / SR, db(rms(x)), db(np.abs(x).max()), os.path.getsize(destino) // 1024))


# ------------------------------------------------------------------ medir

def db(v):
    return 20 * np.log10(max(float(v), 1e-12))


def lin(d):
    return 10 ** (d / 20.0)


def rms(x):
    return float(np.sqrt(np.mean(x ** 2)))


def energia(x, ventana):
    """Media cuadrática por muestra (las dos pistas juntas) con una ventana de «ventana» segundos."""
    n = max(1, int(ventana * SR))
    return np.sqrt(ndimage.uniform_filter1d(np.mean(x ** 2, axis=1), size=n, mode="nearest") + 1e-20)


def punto_tranquilo(x, t, margen=3.0, ventana=0.4):
    """El instante más callado a ±margen de t: ahí se corta sin partir una nota."""
    e = energia(x, ventana)
    a = max(0, int((t - margen) * SR))
    b = min(len(e), int((t + margen) * SR))
    return (a + int(np.argmin(e[a:b]))) / SR


def golpes(x, separacion=0.25):
    """Instantes (segundos) en los que arranca cada golpe de una grabación de golpes sueltos (el latido)."""
    e = energia(x, 0.02)
    umbral = np.percentile(e, 90) * 0.5
    paso = int(0.005 * SR)
    r, i = [], 0
    while i < len(e):
        if e[i] > umbral:
            r.append(i / SR)
            i += int(separacion * SR)
        else:
            i += paso
    return r


# ------------------------------------------------------------------ tratar

def trozo(x, desde, hasta=None):
    return x[int(desde * SR): None if hasta is None else int(hasta * SR)].copy()


def filtro(x, tipo, hz, orden=2):
    sos = signal.butter(orden, hz / (SR / 2), btype=tipo, output="sos")
    return signal.sosfiltfilt(sos, x, axis=0)


def paso_alto(x, hz=30):
    return filtro(x, "high", hz)


def paso_bajo(x, hz):
    return filtro(x, "low", hz)


def estante_graves(x, hz, decibelios):
    """Sube o baja lo que hay por debajo de «hz». Varias pistas son casi todo subgrave: en unos altavoces
    pequeños no se oirían, y en unos grandes taparían todo lo demás."""
    graves = filtro(x, "low", hz, orden=1)
    return x + (lin(decibelios) - 1.0) * graves


def nivelar(x, ventana=6.0, razon=0.5, tope=8.0):
    """Acerca los pasajes flojos y los fuertes (razon 0 = nada, 1 = todo igual), despacio, sin bombear.
    La música va muy baja en el juego: lo flojo de una pista con mucha dinámica no se oiría."""
    e = energia(x, ventana)
    referencia = np.median(e)
    g = np.clip((referencia / e) ** razon, lin(-tope), lin(tope))
    g = ndimage.uniform_filter1d(g, size=int(ventana * SR / 2), mode="nearest")
    return x * g[:, None]


def rampa(n, sube):
    c = 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, n))
    return c if sube else c[::-1]


def fundidos(x, entra=0.0, sale=0.0):
    x = x.copy()
    a, b = int(entra * SR), int(sale * SR)
    if a:
        x[:a] *= rampa(a, True)[:, None]
    if b:
        x[-b:] *= rampa(b, False)[:, None]
    return x


def bucle(x, cruce):
    """Deja el trozo en bucle: la cola (los últimos «cruce» segundos) se funde con el arranque, a potencia
    constante, y el archivo acaba justo donde la cola empezaba. Al repetirse no hay salto."""
    c = int(cruce * SR)
    y = x[:-c].copy()
    t = np.linspace(0, np.pi / 2, c)
    y[:c] = x[:c] * np.sin(t)[:, None] + x[-c:] * np.cos(t)[:, None]
    return y


def encadenar(a, b, cruce):
    """a y luego b, fundidas durante «cruce» segundos."""
    c = int(cruce * SR)
    t = np.linspace(0, np.pi / 2, c)
    medio = a[-c:] * np.cos(t)[:, None] + b[:c] * np.sin(t)[:, None]
    return np.concatenate([a[:-c], medio, b[c:]])


def invertir(x):
    return x[::-1].copy()


def velocidad(x, factor):
    """Como una cinta más lenta (factor < 1): dura más y suena más grave."""
    f = Fraction(1.0 / factor).limit_denominator(200)
    return signal.resample_poly(x, f.numerator, f.denominator, axis=0)


def saturar(x, cuanto):
    """Saturación suave: añade armónicos a un sonido que es solo grave para que se note en altavoces pequeños."""
    x = x / max(np.abs(x).max(), 1e-9)
    return np.tanh(cuanto * x) / np.tanh(cuanto)


def limitar(x, techo=-1.0):
    """Limitador con anticipación: baja solo los picos que pasan del techo, sin recortar la onda."""
    t = lin(techo)
    n = int(0.008 * SR) | 1
    pico = ndimage.maximum_filter1d(np.abs(x).max(axis=1), size=n, mode="nearest")
    g = np.minimum(1.0, t / np.maximum(pico, 1e-9))
    g = ndimage.minimum_filter1d(g, size=n, mode="nearest")
    g = ndimage.uniform_filter1d(g, size=n, mode="nearest")
    return np.clip(x * g[:, None], -t, t)


def a_nivel(x, media=None, ventana=None, techo=-1.0):
    """Lleva la media a «media» dBFS (de todo el trozo o, con «ventana», la del segundo más fuerte) y limita."""
    medida = rms(x) if ventana is None else float(energia(x, ventana).max())
    return limitar(x * lin(media) / max(medida, 1e-9), techo)


# ------------------------------------------------------------------ las pistas
# Niveles: las pistas largas quedan a −17 dBFS de media (los pianos, con mucho pico, a −20); los lechos de zona,
# a −20; las capas, a −16 y −20; los acentos, a −15 dBFS en su segundo más fuerte. Lo que de verdad suena lo
# decide musica.json (volumenGeneral, capasVolumen, zonasVolumen y el volumen de cada acento).

def juego_noche():
    # Coro y música de cámara granulados: un fondo con tensión, sin melodía. Tres minutos en bucle.
    x = trozo(leer("178607"), 12, 200)
    x = estante_graves(paso_alto(x, 35), 110, -6)
    x = bucle(nivelar(x, razon=0.4), 8)
    return a_nivel(x, -17)


def juego_dia():
    # Piano preparado y desafinado, notas sueltas. Algo más de dos minutos y medio en bucle.
    x = leer("322976")
    a = punto_tranquilo(x, 52)
    b = punto_tranquilo(x, 222)
    x = paso_alto(trozo(x, a, b), 35)
    x = bucle(nivelar(x, razon=0.3), 6)
    return a_nivel(x, -20)


def juego_peligro():
    # Un zumbido denso que no resuelve. Entra flojo y crece: se nivela un poco para que el bucle no dé un escalón.
    x = trozo(leer("524852"), 0.5, 88)
    x = estante_graves(paso_alto(x, 35), 110, -5)
    x = bucle(nivelar(x, razon=0.6), 8)
    return a_nivel(x, -17)


def final_bueno():
    # Piano vertical centenario, improvisado: empieza casi callado, crece y vuelve a la calma. Suena una vez.
    x = leer("342647")
    b = punto_tranquilo(x, 133, margen=4)
    x = paso_alto(trozo(x, 0, b + 6), 35)
    x = fundidos(nivelar(x, razon=0.3), 1.5, 7)
    return a_nivel(x, -20)


def final_malo():
    # Dos piezas del mismo autor encadenadas: cuerdas, piano y coro tristes, y unas cuerdas en una cueva.
    a = paso_alto(trozo(leer("610532"), 0, 71), 35)
    b = paso_alto(trozo(leer("592545"), 0, 95), 35)
    b *= rms(a) / rms(b)
    x = encadenar(a, b, 7)
    x = fundidos(nivelar(x, razon=0.3), 2, 10)
    return a_nivel(x, -18)


def capa_pulso():
    # Un corazón de verdad grabado con un micrófono dinámico. Se cortan 24 latidos justos para que el bucle no cojee.
    x = leer("108247")
    g = golpes(x)
    pares = [t for i, t in enumerate(g) if i == 0 or t - g[i - 1] > 0.6]      # el primer golpe de cada latido
    a = pares[3] - 0.14
    b = pares[3 + 24] - 0.14
    x = trozo(x, a, b + 0.06)
    x = bucle(x, 0.06)
    # La grabación es todo subgrave (por debajo de 120 Hz): se satura y se le suben los armónicos que salen,
    # hasta 700 Hz, para que el latido se note también en unos altavoces pequeños.
    s = saturar(paso_alto(x, 30), 6.0)
    x = paso_alto(s + 4.0 * paso_bajo(filtro(s, "high", 110), 700), 30)
    return a_nivel(x, -16)


def capa_filo():
    # Un tono de Risset pasado por granulador y eco: agudo, disonante, como un violín que no acaba la nota.
    x = trozo(leer("347865"), 2, 58)
    x = paso_alto(x, 180)
    x = bucle(x, 5)
    return a_nivel(x, -20)


def zona(clave, desde, hasta, graves=None, razon=0.4, alto=35):
    x = paso_alto(trozo(leer(clave), desde, hasta), alto)
    if graves:
        x = estante_graves(x, graves[0], graves[1])
    x = bucle(nivelar(x, razon=razon), 8)
    return a_nivel(x, -20)


def zona_cabana():
    return zona("470643", 40, 152, graves=(120, -8))


def zona_bosque():
    return zona("214161", 18, 142)


def zona_torre():
    return zona("322979", 10, 134)


def zona_pueblo():
    return zona("164272", 5, 101, graves=(160, -15), alto=75)


def zona_mina():
    return zona("593511", 4, 128, razon=0.5)


def sin_silencio_inicial(x, umbral=-50.0):
    """Quita el silencio del principio (hasta 20 ms antes de que el sonido pase de «umbral» dB bajo su máximo)."""
    e = energia(x, 0.01)
    i = int(np.argmax(e > e.max() * lin(umbral)))
    return x[max(0, i - int(0.02 * SR)):]


def acento(x, entra, sale):
    return a_nivel(fundidos(paso_alto(x, 35), entra, sale), -15, ventana=1.0)


def acento_grave_1():
    # Un golpe en las teclas graves del piano. El autor lo subió al revés; aquí se vuelve a poner del derecho.
    x = sin_silencio_inicial(invertir(leer("231562")), -30)
    return acento(trozo(x, 0, 10), 0.03, 5)


def acento_grave_2():
    # Dos notas graves de un piano vertical, la segunda a los dos segundos, y su cola.
    return acento(trozo(leer("190500"), 0, 9), 0.01, 3.5)


def acento_frio_1():
    # Un roce brillante, como un waterphone o una copa frotada.
    return acento(trozo(leer("378249"), 0, 9.5), 0.15, 2.5)


def acento_frio_2():
    # Un platillo frotado con arco.
    return acento(trozo(leer("333064"), 0, 11), 0.3, 3.5)


def acento_resaca_1():
    # Un platillo con mazas blandas que crece y se va, a poco más de media velocidad y sin el brillo de arriba:
    # una ola oscura en vez de un platillo.
    x = velocidad(trozo(leer("219836"), 2.5, 9.6), 0.6)
    return acento(paso_bajo(x, 2500), 1.0, 4.0)


def acento_resaca_2():
    # Otro platillo, con el ataque fundido y a dos tercios de velocidad.
    x = velocidad(trozo(leer("39664"), 0.3, 8.3), 0.66)
    return acento(x, 0.5, 4.5)


def acento_cuerda_1():
    # Un trémolo corto de violonchelo grabado para un corto.
    return acento(trozo(leer("405612"), 0, 7.6), 0.05, 2.0)


def acento_cuerda_2():
    # Ocho segundos de violines que gimen, con entrada lenta.
    return acento(trozo(leer("519083"), 1.0, 9.6), 1.0, 3.0)


PISTAS = [juego_dia, juego_noche, juego_peligro, final_bueno, final_malo,
          capa_pulso, capa_filo,
          zona_cabana, zona_bosque, zona_torre, zona_pueblo, zona_mina,
          acento_grave_1, acento_grave_2, acento_frio_1, acento_frio_2,
          acento_resaca_1, acento_resaca_2, acento_cuerda_1, acento_cuerda_2]


def main():
    global CARPETA_FUENTES, CARPETA_SALIDA
    p = argparse.ArgumentParser(description="Prepara la música de tensión y ambiente de THE FOG.")
    p.add_argument("--fuentes", default=CARPETA_FUENTES, help="carpeta con las grabaciones bajadas (o donde bajarlas)")
    p.add_argument("--salida", default=CARPETA_SALIDA, help="carpeta donde se guardan los .ogg")
    p.add_argument("--solo", nargs="*", default=None, help="solo estas pistas (por su nombre)")
    a = p.parse_args()
    CARPETA_FUENTES, CARPETA_SALIDA = a.fuentes, a.salida
    hechas = 0
    for f in PISTAS:
        if a.solo and f.__name__ not in a.solo:
            continue
        guardar(f.__name__, f())
        hechas += 1
    print("%d pistas en %s" % (hechas, CARPETA_SALIDA))
    return 0 if hechas else 1


if __name__ == "__main__":
    sys.exit(main())
