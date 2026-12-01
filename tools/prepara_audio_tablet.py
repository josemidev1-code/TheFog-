"""Los tres sonidos de la tablet de cámaras, sintetizados y nivelados (27/11/2026).

    tablet_zumbido.wav  vibra dos veces, como un aparato con motor apoyado en madera: avisa de que algo ha cambiado.
    tablet_aviso.wav    dos tonos cortos: parte anotado, o aviso con la tablet en la mano.
    tablet_error.wav    dos tonos graves: «sin confirmar».

Salen en Assets/Resources/Audio/Sint/. BosqueSonido los carga de ahí; si no existen usa el sonido de respaldo de
siempre, y una grabación de verdad en Audio/Real/ con el mismo nombre (tablet_zumbido…) los sustituye sin tocar código.

Niveles (mismos que el resto de efectos de interfaz, medidos con tools/mide_audio.py): pico por debajo de -9 dBFS y
nivel medio entre -24 y -27 dBFS, para que queden por debajo de los pasos y del viento.

Uso:  python tools/prepara_audio_tablet.py     (necesita numpy)
"""
import os
import wave

import numpy as np

SR = 44100
RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SALIDA = os.path.join(RAIZ, "Assets", "Resources", "Audio", "Sint")


def db(x):
    return 10.0 ** (x / 20.0)


def rms(x):
    return float(np.sqrt(np.mean(x * x))) if len(x) else 0.0


def nivela(x, rms_db, pico_db):
    """Lleva el nivel medio a rms_db sin pasar el pico de pico_db."""
    x = x * (db(rms_db) / max(rms(x), 1e-9))
    p = float(np.abs(x).max())
    if p > db(pico_db):
        x = x * (db(pico_db) / p)
    return x


def envolvente(n, entra, sale):
    """Subida y caída suaves (en segundos) para que no haya chasquidos."""
    e = np.ones(n)
    a, b = max(1, int(entra * SR)), max(1, int(sale * SR))
    e[:a] = np.linspace(0.0, 1.0, a) ** 2
    e[-b:] *= np.linspace(1.0, 0.0, b) ** 2
    return e


def paso_bajo(x, corte):
    """Un polo: quita filo."""
    k = 1.0 - np.exp(-2.0 * np.pi * corte / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += k * (v - acc)
        y[i] = acc
    return y


def silencio(seg):
    return np.zeros(int(seg * SR))


def pulso_de_vibracion(seg, semilla):
    """Motor de vibración sobre madera: tono grave con armónicos, traqueteo a 31 Hz y un poco de carcasa."""
    n = int(seg * SR)
    t = np.arange(n) / SR
    rnd = np.random.default_rng(semilla)
    f0 = 158.0 * (1.0 + 0.012 * np.sin(2 * np.pi * 3.1 * t))            # el motor no gira del todo parejo
    fase = 2 * np.pi * np.cumsum(f0) / SR
    motor = np.sin(fase) + 0.55 * np.sin(2 * fase + 0.4) + 0.32 * np.sin(3 * fase + 1.1) + 0.18 * np.sin(5 * fase)
    traqueteo = 0.62 + 0.38 * np.sign(np.sin(2 * np.pi * 31.0 * t)) * np.abs(np.sin(2 * np.pi * 31.0 * t)) ** 0.5
    carcasa = paso_bajo(rnd.standard_normal(n), 2600.0) * 0.22 * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 31.0 * t)))
    return (motor * traqueteo + carcasa) * envolvente(n, 0.018, 0.045)


def tono(frec, seg, armonicos=(1.0,), cae=18.0):
    n = int(seg * SR)
    t = np.arange(n) / SR
    x = sum(a * np.sin(2 * np.pi * frec * (i + 1) * t) for i, a in enumerate(armonicos))
    return x * np.exp(-cae * t) * envolvente(n, 0.004, 0.02)


def escribe(nombre, x):
    os.makedirs(SALIDA, exist_ok=True)
    ruta = os.path.join(SALIDA, nombre)
    d = np.clip(x, -1.0, 1.0)
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((d * 32767.0).astype("<i2").tobytes())
    print("%-20s %.2f s  pico %5.1f dBFS  medio %5.1f dBFS" % (nombre, len(d) / SR, 20 * np.log10(max(float(np.abs(d).max()), 1e-9)), 20 * np.log10(max(rms(d), 1e-9))))


def main():
    # Zumbido: brrr · brrr (0,30 s, pausa de 0,16 s, 0,30 s).
    zumbido = np.concatenate([pulso_de_vibracion(0.30, 3), silencio(0.16), pulso_de_vibracion(0.30, 7), silencio(0.04)])
    escribe("tablet_zumbido.wav", nivela(paso_bajo(zumbido, 5200.0), -24.0, -9.0))

    # Aviso: dos tonos cortos, el segundo una quinta por encima. Electrónica de los ochenta: casi senoidal.
    aviso = np.concatenate([tono(988.0, 0.11, (1.0, 0.18)), silencio(0.05), tono(1480.0, 0.16, (1.0, 0.14), cae=14.0), silencio(0.03)])
    escribe("tablet_aviso.wav", nivela(aviso, -27.0, -9.0))

    # Error: dos tonos graves e iguales, algo más ásperos.
    error = np.concatenate([tono(233.0, 0.13, (1.0, 0.45, 0.25), cae=9.0), silencio(0.06), tono(233.0, 0.17, (1.0, 0.45, 0.25), cae=8.0), silencio(0.03)])
    escribe("tablet_error.wav", nivela(paso_bajo(error, 3200.0), -27.0, -9.0))


if __name__ == "__main__":
    main()
