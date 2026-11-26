"""Sintetiza el golpe de nudillos en la puerta del cuartel (Fred llama dos veces: el juego lo hace sonar dos veces).

  python tools/prepara_golpe_puerta.py

Escribe Assets/Resources/Audio/Sint/golpe_puerta.wav. Los pasos de Fred usan Audio/Pasos/ (grava y madera).
WAV PCM 16 bit, 22050 Hz, mono, como el resto de Audio/Sint (ver tools/prepara_audio.py). Solo necesita numpy.
"""
import os
import wave

import numpy as np

SR = 22050
AQUI = os.path.dirname(os.path.abspath(__file__))
DESTINO = os.path.join(AQUI, "..", "Assets", "Resources", "Audio", "Sint", "golpe_puerta.wav")


def golpe(seg=0.42, semilla=7):
    rng = np.random.default_rng(semilla)
    n = int(seg * SR)
    t = np.arange(n) / SR
    # Nudillo contra tabla maciza: chasquido muy corto + cuerpo de la hoja (dos modos graves) + caja del porche.
    chasquido = rng.standard_normal(n) * np.exp(-t / 0.0035)
    chasquido = np.convolve(chasquido, np.ones(4) / 4.0, mode="same")           # quita el siseo más agudo
    hoja = np.sin(2 * np.pi * 168.0 * t) * np.exp(-t / 0.045) + 0.6 * np.sin(2 * np.pi * 251.0 * t + 0.7) * np.exp(-t / 0.030)
    caja = 0.5 * np.sin(2 * np.pi * 92.0 * t) * np.exp(-t / 0.085)
    medio = 0.35 * np.sin(2 * np.pi * 610.0 * t) * np.exp(-t / 0.012)
    x = 0.55 * chasquido + hoja + caja + medio
    x *= np.minimum(1.0, t / 0.0012)                                              # ataque de 1,2 ms: sin clic digital
    cola = int(0.05 * SR)
    x[-cola:] *= np.linspace(1.0, 0.0, cola)
    return x / np.max(np.abs(x)) * 10 ** (-3.0 / 20.0)                            # pico a -3 dBFS


def escribe(ruta, x):
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    datos = (np.clip(x, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(datos.tobytes())
    print("escrito", os.path.normpath(ruta), "%.2f s" % (len(x) / SR))


if __name__ == "__main__":
    escribe(DESTINO, golpe())
