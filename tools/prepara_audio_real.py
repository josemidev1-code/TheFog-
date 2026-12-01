"""THE FOG - grabaciones reales (CC0) para sustituir a los sonidos sintetizados.

Lee las descargas de AssetsDescargados/sonidos_cc0 (fuera del proyecto; su origen y licencia están en ORIGEN.md de esa
carpeta y en docs/entorno/ASSETS_EXTERNOS.md) y deja en Assets/Resources/Audio/Real/ los WAV que usa BosqueSonido.
El juego agrupa por nombre sin el número final («puerta_cerrar_1», «puerta_cerrar_2»...) y, si una grabación existe,
sustituye sola a la síntesis; si falta, suena lo de siempre. Borrar un archivo de Real/ devuelve el sonido antiguo.

Uso (Blender trae numpy y el módulo aud, que decodifica ogg/mp3/flac), desde la carpeta del proyecto:
  "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P tools/prepara_audio_real.py [-- <origen> <salida>]

Todo sale en WAV PCM 16 bit mono, a la frecuencia del original, con estos niveles (nadie de aquí puede oírlo, así que
se nivelan por medida para que la mezcla de BosqueSonido valga para todos):
  golpes (puerta, portazo, nudillos)      pico -3 dBFS
  pisadas, crujidos, ramas                pico -6 dBFS
  pestillo, cerrojo, interruptor, papel   pico -9 dBFS
  lechos en bucle                         -24 dBFS de media (como los antiguos)
  rachas y lejanos                        -22 / -26 dBFS de media
Al final imprime la tabla de lo que ha escrito y lo que no ha encontrado.
"""
import os
import sys
import wave

import numpy as np

try:
    import aud
except Exception:
    aud = None

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ORIGEN = args[0] if len(args) > 0 else os.path.normpath(os.path.join(RAIZ, "..", "..", "AssetsDescargados", "sonidos_cc0"))
SALIDA = args[1] if len(args) > 1 else os.path.join(RAIZ, "Assets", "Resources", "Audio", "Real")
KEN = "oga/RPGsounds_Kenney"
SFX = "oga/100-CC0-SFX_0"
MAD = "oga/100-CC0-wood-metal-SFX"
PAS = "oga/kddDifferentSteps_0"

hechos, faltan = [], []


def db(x):
    return 10.0 ** (x / 20.0)


def busca(rel):
    """Ruta del archivo de origen; lo busca también en subcarpetas (los zip traen la suya)."""
    ruta = os.path.join(ORIGEN, rel)
    if os.path.exists(ruta):
        return ruta
    carpeta, nombre = os.path.split(ruta)
    for c, _, ns in os.walk(carpeta):
        if nombre in ns:
            return os.path.join(c, nombre)
    return None


def carga(rel):
    ruta = busca(rel)
    if ruta is None:
        return None, 0
    if ruta.lower().endswith(".wav"):
        try:
            with wave.open(ruta, "rb") as w:
                n, ch, ancho, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
                crudo = w.readframes(n)
            if ancho == 2:
                d = np.frombuffer(crudo, dtype="<i2").astype(np.float32) / 32768.0
                return d.reshape(-1, ch).mean(axis=1), sr
        except Exception:
            pass
    if aud is None:
        return None, 0
    s = aud.Sound(ruta)
    sr = int(s.specs[0])
    d = np.asarray(s.data(), dtype=np.float32)
    return (d.mean(axis=1) if d.ndim > 1 else d), sr


def filtro(x, sr, alto=None, bajo=None, orden=4):
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1.0 / sr)
    g = np.ones_like(f)
    if alto:
        g *= 1.0 / np.sqrt(1.0 + (alto / np.maximum(f, 1e-6)) ** (2 * orden))
    if bajo:
        g *= 1.0 / np.sqrt(1.0 + (f / bajo) ** (2 * orden))
    return np.fft.irfft(X * g, n).astype(np.float32)


def a_pico(x, nivel_db):
    m = float(np.abs(x).max())
    return x if m < 1e-9 else (x * (db(nivel_db) / m)).astype(np.float32)


def a_rms(x, nivel_db, techo_db=-1.0):
    techo = db(techo_db)
    for _ in range(4):
        r = float(np.sqrt((x.astype(np.float64) ** 2).mean()))
        if r < 1e-9:
            return x
        x = (x * (db(nivel_db) / r)).astype(np.float32)
        if float(np.abs(x).max()) <= techo:
            break
        x = (techo * np.tanh(x / techo)).astype(np.float32)
    return x


def envolvente(x, sr, ms=4):
    n = max(1, int(sr * ms / 1000))
    k = len(x) // n
    return np.sqrt((x[:k * n].reshape(k, n) ** 2).mean(axis=1)), n


def recorta(x, sr, umbral_db=-40.0, antes=0.006, cola=0.05):
    """Quita el silencio de delante y de detrás (respecto al pico del propio clip)."""
    e, n = envolvente(x, sr)
    if len(e) == 0 or e.max() < 1e-7:
        return x
    sobre = np.nonzero(e > e.max() * db(umbral_db))[0]
    a = max(0, sobre[0] * n - int(sr * antes))
    b = min(len(x), (sobre[-1] + 1) * n + int(sr * cola))
    return x[a:b]


def fundidos(x, sr, entra=0.003, sale=0.03):
    x = x.copy()
    a = max(1, min(len(x), int(sr * entra)))
    b = max(1, min(len(x), int(sr * sale)))
    x[:a] *= np.linspace(0, 1, a, dtype=np.float32)
    x[-b:] *= np.linspace(1, 0, b, dtype=np.float32) ** 2
    return x


def bucle(x, sr, cruce=3.0):
    """Funde el final sobre el principio (igual potencia): enlaza sin chasquido."""
    c = int(sr * cruce)
    n = len(x)
    a = np.linspace(0, 1, c, dtype=np.float32)
    y = x[:n - c].copy()
    y[:c] = x[:c] * np.sqrt(a) + x[n - c:] * np.sqrt(1 - a)
    return y


def trozos(x, sr, separa=0.12, umbral_db=-18.0, dura=0.45):
    """Parte una grabación de varios golpes en golpes sueltos (por los picos de su envolvente)."""
    e, n = envolvente(x, sr, 3)
    if len(e) == 0:
        return []
    th = e.max() * db(umbral_db)
    sep = max(1, int(separa * 1000 / 3))
    res = []
    for i in range(1, len(e) - 1):
        if e[i] > th and e[i] == e[max(0, i - sep):i + sep].max():
            a = max(0, i * n - int(sr * 0.012))
            res.append(x[a:min(len(x), a + int(sr * dura))])
    return res


def escribe(nombre, x, sr):
    os.makedirs(SALIDA, exist_ok=True)
    d = np.clip(x, -1, 1)
    with wave.open(os.path.join(SALIDA, nombre + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(int(sr))
        w.writeframes((d * 32767.0).astype("<i2").tobytes())
    hechos.append((nombre, len(d) / float(sr), 20 * np.log10(max(float(np.abs(d).max()), 1e-9)),
                   20 * np.log10(max(float(np.sqrt((d.astype(np.float64) ** 2).mean())), 1e-9))))


def golpes(clave, fuentes, pico_db, sale=0.03, alto=None, bajo=None, umbral=-40.0, cola=0.05):
    """Una variante por archivo de origen: recortada, con sus fundidos y a su pico."""
    k = 0
    for rel in fuentes:
        x, sr = carga(rel)
        if x is None:
            faltan.append("%s <- %s" % (clave, rel))
            continue
        if alto or bajo:
            x = filtro(x, sr, alto=alto, bajo=bajo)
        x = recorta(x, sr, umbral, cola=cola)
        if len(x) < sr * 0.02:
            faltan.append("%s <- %s (vacío)" % (clave, rel))
            continue
        k += 1
        escribe("%s_%d" % (clave, k), a_pico(fundidos(x, sr, 0.002, sale), pico_db), sr)
    return k


def lecho(clave, rel, desde, dura, rms_db, cruce=3.0, alto=40.0, bajo=None):
    x, sr = carga(rel)
    if x is None:
        faltan.append("%s <- %s" % (clave, rel))
        return
    x = x[int(desde * sr):int((desde + dura) * sr)]
    if len(x) < sr * (cruce * 2 + 1):
        faltan.append("%s <- %s (corto)" % (clave, rel))
        return
    x = filtro(x, sr, alto=alto, bajo=bajo)
    escribe(clave, a_rms(bucle(x, sr, cruce), rms_db), sr)


def tramo(clave, k, rel, desde, dura, rms_db, entra=1.5, sale=2.5, alto=60.0, bajo=None):
    x, sr = carga(rel)
    if x is None:
        faltan.append("%s <- %s" % (clave, rel))
        return
    x = x[int(desde * sr):int((desde + dura) * sr)]
    if len(x) < sr * 0.5:
        faltan.append("%s <- %s (corto)" % (clave, rel))
        return
    x = filtro(x, sr, alto=alto, bajo=bajo)
    escribe("%s_%d" % (clave, k), fundidos(a_rms(x, rms_db, -3.0), sr, entra, sale), sr)


def mas_fuertes(rel, dura, cuantos, margen=4.0):
    """Los comienzos (s) de los «cuantos» tramos de «dura» segundos con más energía, sin pisarse."""
    x, sr = carga(rel)
    if x is None:
        return []
    e, n = envolvente(x, sr, 250)
    w = max(1, int(dura / 0.25))
    if len(e) <= w:
        return [0.0]
    suma = np.convolve(e ** 2, np.ones(w), mode="valid")
    res = []
    for _ in range(cuantos):
        i = int(np.argmax(suma))
        if suma[i] <= 0:
            break
        res.append(i * 0.25)
        a, b = max(0, i - int((dura + margen) / 0.25)), min(len(suma), i + int((dura + margen) / 0.25))
        suma[a:b] = 0
    return sorted(res)


# ---------------------------------------------------------------- pisadas
# Suelo de madera del cuartel y de la cabina: las tres de madera del paquete de pasos y las más graves de Kenney.
golpes("paso_madera", [PAS + "/wood01.ogg", PAS + "/wood02.ogg", PAS + "/wood03.ogg", KEN + "/footstep02.ogg", KEN + "/footstep04.ogg",
                       KEN + "/footstep05.ogg", KEN + "/footstep06.ogg", KEN + "/footstep09.ogg"], -6.0, sale=0.05, alto=45.0)
# Suelo del monte (sustituye a las pisadas «sobre hojas» del pack antiguo, que eran un soplo de ruido blanco).
golpes("paso_tierra", [KEN + "/footstep00.ogg", KEN + "/footstep01.ogg", KEN + "/footstep03.ogg", KEN + "/footstep07.ogg",
                       KEN + "/footstep08.ogg"], -6.0, sale=0.05, alto=60.0, bajo=4500.0)

# ---------------------------------------------------------------- puertas
golpes("puerta_pestillo", [SFX + "/door_open.ogg", KEN + "/metalLatch.ogg", MAD + "/door_open_01.ogg"], -9.0, sale=0.04)
golpes("puerta_cerrar", [SFX + "/door_close_03.ogg", SFX + "/door_close_04.ogg", MAD + "/wood_close_01.ogg", MAD + "/wood_close_02.ogg",
                         KEN + "/doorClose_4.ogg"], -3.0, sale=0.06)
golpes("portazo", [SFX + "/slam_02.ogg", SFX + "/slam_03.ogg", MAD + "/wood_slam_04.ogg"], -3.0, sale=0.08)
golpes("cerrojo", [MAD + "/lock_open_01.ogg", KEN + "/metalClick.ogg"], -9.0, sale=0.05)

# Nudillos en la puerta: los golpes sueltos de una llamada real a una puerta (Wikimedia Commons, dominio público);
# si no salen al menos tres limpios, golpes de madera del paquete de efectos.
x, sr = carga("commons/Knocking_on_wood_or_door.ogg")
sueltos = []
if x is not None:
    sueltos = [t for t in trozos(filtro(x, sr, alto=60.0), sr) if len(t) > sr * 0.08][:6]
if len(sueltos) >= 3:
    for k, t in enumerate(sueltos):
        escribe("nudillos_%d" % (k + 1), a_pico(fundidos(recorta(t, sr, -36.0, cola=0.08), sr, 0.002, 0.08), -3.0), sr)
else:
    golpes("nudillos", [MAD + "/wood_hit_05.ogg", MAD + "/wood_hit_07.ogg", MAD + "/wood_hit_08.ogg", SFX + "/wooden_01.ogg"], -3.0, sale=0.06)

# ---------------------------------------------------------------- la casa y el monte
golpes("madera_cruje", [KEN + "/creak1.ogg", KEN + "/creak2.ogg", KEN + "/creak3.ogg"], -6.0, sale=0.08)
golpes("rama", [MAD + "/wood_cracking_01.ogg", MAD + "/wood_cracking_02.ogg", MAD + "/wood_cracking_03.ogg", MAD + "/wood_cracking_04.ogg"], -6.0, sale=0.05)
golpes("arbol_cruje", ["oga/tree_creak.flac"], -6.0, sale=0.3, alto=80.0, umbral=-34.0, cola=0.2)
golpes("interruptor", [SFX + "/switch_01.ogg"], -9.0)
golpes("papel", [SFX + "/paper_01.ogg", SFX + "/paper_02.ogg", KEN + "/bookFlip2.ogg"], -9.0, sale=0.05)

# El perro, a lo lejos: sin graves de viento ni agudos (la distancia se los come).
tramo("perro_lejano", 1, "oga/dog_barking.wav", 0.0, 8.5, -26.0, entra=0.2, sale=1.0, alto=180.0, bajo=2200.0)
tramo("perro_lejano", 2, "oga/dog_barking_mono.wav", 0.0, 2.04, -26.0, entra=0.05, sale=0.4, alto=180.0, bajo=2200.0)

# ---------------------------------------------------------------- viento
# Lecho de fuera: viento continuo y suave (60 s, cinco tomas; se usa la primera) en bucle de 57 s.
lecho("viento_bosque_bucle", "oga/wind1.wav", 0.0, 60.0, -24.0, cruce=3.0, alto=50.0)
# Lecho de dentro: otra toma, sin agudos (lo que deja pasar la pared), en bucle de 41 s.
lecho("viento_interior_bucle", "oga/wind4.wav", 8.0, 44.0, -24.0, cruce=3.0, alto=40.0, bajo=600.0)
# Rachas sueltas: los tres tramos más fuertes de un viento que aúlla (Wikimedia Commons, CC0).
for k, t0 in enumerate(mas_fuertes("commons/Howling_wind.ogg", 9.0, 3)):
    tramo("racha", k + 1, "commons/Howling_wind.ogg", t0, 9.0, -22.0, entra=2.0, sale=3.0, alto=70.0, bajo=5000.0)

print("\nESCRITO en %s" % SALIDA)
print("%-28s %7s %7s %7s" % ("archivo", "seg", "pico", "rms"))
for n, s, p, r in hechos:
    print("%-28s %7.2f %7.1f %7.1f" % (n, s, p, r))
print("\n%d archivos." % len(hechos))
if faltan:
    print("NO ENCONTRADO (el juego usa el sonido antiguo en su lugar):")
    for f in faltan:
        print("  " + f)
