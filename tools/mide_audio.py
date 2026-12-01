"""Mide los sonidos del juego: duración, pico, nivel medio y cuánto se parecen a ruido blanco.

Una IA no oye. Esto sustituye al oído por números para poder mezclar con criterio:
  pico   dBFS del valor más alto.
  rms    nivel medio en dBFS (lo que de verdad «se oye» de fuerte).
  ruido  planitud espectral de 0 a 1 entre 150 Hz y 8 kHz (1 = ruido blanco puro, 0 = tono limpio).
  agudo  parte de la energía por encima de 3 kHz (lo que suena a siseo).
  centro centro de gravedad del espectro, en Hz.

Uso (con el Python del sistema o con el de Blender; necesita numpy):
    python tools/mide_audio.py [carpeta_o_archivo ...] [--csv salida.csv]
Sin argumentos mide Assets/Resources/Audio. Los .ogg y .mp3 solo se miden con el Python de Blender
(módulo aud):  blender -b --factory-startup -P tools/mide_audio.py -- [argumentos]
"""
import os
import sys
import wave

import numpy as np

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFECTO = os.path.join(RAIZ, "Assets", "Resources", "Audio")


def leer(ruta):
    """Devuelve (muestras mono float -1..1, frecuencia) o (None, motivo)."""
    ext = os.path.splitext(ruta)[1].lower()
    if ext == ".wav":
        try:
            with wave.open(ruta, "rb") as w:
                n, canales, ancho, fs = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
                crudo = w.readframes(n)
        except Exception as x:  # formato que wave no entiende (flotante, ADPCM)
            return None, "wave no lo lee: %s" % x
        if ancho == 2:
            d = np.frombuffer(crudo, dtype="<i2").astype(np.float64) / 32768.0
        elif ancho == 1:
            d = (np.frombuffer(crudo, dtype=np.uint8).astype(np.float64) - 128.0) / 128.0
        elif ancho == 3:
            b = np.frombuffer(crudo, dtype=np.uint8).reshape(-1, 3).astype(np.int32)
            d = ((b[:, 0] | (b[:, 1] << 8) | (b[:, 2] << 16)) << 8 >> 8).astype(np.float64) / 8388608.0
        elif ancho == 4:
            d = np.frombuffer(crudo, dtype="<i4").astype(np.float64) / 2147483648.0
        else:
            return None, "ancho de muestra %d" % ancho
        if canales > 1:
            d = d[: len(d) // canales * canales].reshape(-1, canales).mean(axis=1)
        return d, fs
    try:
        import aud  # solo dentro de Blender
    except Exception:
        return None, "hace falta el Python de Blender para " + ext
    try:
        s = aud.Sound(ruta)
        fs = int(s.specs[0])
        d = np.asarray(s.data(), dtype=np.float64)
        if d.ndim > 1:
            d = d.mean(axis=1)
        return d, fs
    except Exception as x:
        return None, "aud no lo lee: %s" % x


def db(v):
    return -120.0 if v <= 1e-9 else 20.0 * np.log10(v)


def medir(ruta):
    d, fs = leer(ruta)
    if d is None:
        return None, fs
    if len(d) < 64:
        return None, "vacío"
    pico = float(np.max(np.abs(d)))
    rms = float(np.sqrt(np.mean(d * d)))
    # Espectro medio por ventanas (Welch a mano): así un clip largo no pesa más que uno corto.
    n = 4096 if len(d) >= 8192 else 1024 if len(d) >= 2048 else 256
    paso = n // 2
    ventana = np.hanning(n)
    acumulado = np.zeros(n // 2 + 1)
    trozos = 0
    for i in range(0, max(1, len(d) - n + 1), paso):
        t = d[i:i + n]
        if len(t) < n:
            t = np.pad(t, (0, n - len(t)))
        acumulado += np.abs(np.fft.rfft(t * ventana)) ** 2
        trozos += 1
    p = acumulado / max(1, trozos)
    f = np.fft.rfftfreq(n, 1.0 / fs)
    total = float(p.sum()) + 1e-20
    banda = (f >= 150.0) & (f <= min(8000.0, fs * 0.45))
    pb = p[banda] + 1e-20
    planitud = float(np.exp(np.mean(np.log(pb))) / np.mean(pb))
    agudo = float(p[f >= 3000.0].sum() / total)
    grave = float(p[f < 150.0].sum() / total)
    centro = float((f * p).sum() / total)
    return {
        "s": len(d) / float(fs), "fs": fs, "pico": db(pico), "rms": db(rms),
        "ruido": planitud, "agudo": agudo, "grave": grave, "centro": centro,
    }, None


def archivos(entradas):
    for e in entradas:
        if os.path.isdir(e):
            for carpeta, _, nombres in os.walk(e):
                for n in sorted(nombres):
                    if os.path.splitext(n)[1].lower() in (".wav", ".ogg", ".mp3", ".flac"):
                        yield os.path.join(carpeta, n)
        elif os.path.isfile(e):
            yield e


def main():
    args = sys.argv[1:]
    if "--" in args:  # dentro de Blender, lo nuestro va detrás de «--»
        args = args[args.index("--") + 1:]
    elif args and os.path.basename(sys.argv[0]).lower().startswith("blender"):
        args = []
    csv = None
    if "--csv" in args:
        k = args.index("--csv")
        csv = args[k + 1]
        del args[k:k + 2]
    entradas = args or [DEFECTO]
    filas = []
    print("%-52s %6s %6s %6s %6s %5s %5s %6s" % ("archivo", "seg", "pico", "rms", "ruido", "agudo", "grave", "centro"))
    for ruta in archivos(entradas):
        m, motivo = medir(ruta)
        rel = os.path.relpath(ruta, entradas[0] if os.path.isdir(entradas[0]) else os.path.dirname(ruta)).replace("\\", "/")
        if m is None:
            print("%-52s  (sin medir: %s)" % (rel[-52:], motivo))
            continue
        print("%-52s %6.2f %6.1f %6.1f %6.2f %5.2f %5.2f %6.0f" % (rel[-52:], m["s"], m["pico"], m["rms"], m["ruido"], m["agudo"], m["grave"], m["centro"]))
        filas.append((rel, m))
    if csv:
        with open(csv, "w", encoding="utf-8") as f:
            f.write("archivo;segundos;fs;pico_dbfs;rms_dbfs;ruido;agudo;grave;centro_hz\n")
            for rel, m in filas:
                f.write("%s;%.3f;%d;%.2f;%.2f;%.3f;%.3f;%.3f;%.0f\n" % (rel, m["s"], m["fs"], m["pico"], m["rms"], m["ruido"], m["agudo"], m["grave"], m["centro"]))
        print("CSV:", csv)


if __name__ == "__main__":
    main()
