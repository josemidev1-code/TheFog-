# THE FOG - Hilo sonido: genera los sonidos "inquietantes" (pasos pesados con cola, crujidos de estructura, roce de ropa,
# respiracion y tarareo lejanos, goteo, extractores bajo la torre, golpes de puerta en dos tiempos, aire por la rendija...).
# No toca lo que genera tools/prepara_audio.py: todo sale en <carpeta>/Inquietante/...
#
# Uso (solo necesita numpy; vale el Python del sistema o el de Blender), desde la raiz del proyecto:
#   python tools/prepara_audio_inquietante.py Assets/Resources/Audio [manifiesto.json]
# Todo sale en WAV PCM 16 bit, 22050 Hz, mono (como el resto del juego). Semillas fijas: dos ejecuciones dan los mismos
# archivos byte a byte. No escribe .meta (Unity los crea al importar).
#
# Limite honrado: esto es sintesis. Sirve de capa y de maqueta, pero una grabacion buena (ver docs/hilos/sonido.md,
# "Que conviene grabar o sacar de bancos libres") sonara mas creible en pasos, ropa, respiracion y tarareo.
# Nadie lo ha oido al generarlo (una IA no oye): al final se imprimen duracion, pico, RMS y salto de bucle como unica revision.
import os, sys, wave, json
import numpy as np

args = sys.argv[1:]
if not args:
    print("Uso: python tools/prepara_audio_inquietante.py <Assets/Resources/Audio> [manifiesto.json]")
    sys.exit(2)
SALIDA = os.path.join(args[0], "Inquietante")
SR = 22050
manifiesto = {}

# ---------------------------------------------------------------- utilidades (mismas convenciones que prepara_audio.py)

def db(x):
    return 10.0 ** (x / 20.0)

def rng_de(semilla):
    return np.random.default_rng(semilla)

def ruido(n, semilla):
    return rng_de(semilla).standard_normal(n).astype(np.float32)

def t_de(seg):
    n = int(round(SR * seg))
    return n, np.arange(n, dtype=np.float32) / SR

def filtro(x, alto=None, bajo=None, orden=4):
    """Paso alto / paso bajo tipo Butterworth aplicado en frecuencia (circular: no rompe los bucles)."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    g = np.ones_like(f)
    if alto:
        g *= 1.0 / np.sqrt(1.0 + (alto / np.maximum(f, 1e-6)) ** (2 * orden))
    if bajo:
        g *= 1.0 / np.sqrt(1.0 + (f / bajo) ** (2 * orden))
    return np.fft.irfft(X * g, n).astype(np.float32)

def banda(x, fc, q):
    """Paso banda estrecho (campana en frecuencia) centrado en fc con ancho fc/q."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    g = 1.0 / (1.0 + ((f - fc) / (fc / q * 0.5)) ** 2)
    return np.fft.irfft(X * g, n).astype(np.float32)

def rms_de(x):
    return float(np.sqrt((np.asarray(x, dtype=np.float64) ** 2).mean()))

def pico(x, nivel):
    m = float(np.abs(x).max())
    return x if m < 1e-9 else (x * (nivel / m)).astype(np.float32)

def a_rms(x, nivel_db, techo_db=-1.0):
    x = np.asarray(x, dtype=np.float32)
    techo = db(techo_db)
    for _ in range(4):
        r = rms_de(x)
        if r < 1e-9:
            return x
        x = (x * (db(nivel_db) / r)).astype(np.float32)
        if float(np.abs(x).max()) <= techo:
            break
        x = (techo * np.tanh(x / techo)).astype(np.float32)
    return x

def fundidos(x, entra=0.003, sale=0.04):
    x = np.asarray(x, dtype=np.float32).copy()
    a = max(1, int(SR * entra)); b = max(1, min(len(x), int(SR * sale)))
    x[:a] *= np.linspace(0, 1, a, dtype=np.float32)
    x[-b:] *= np.linspace(1, 0, b, dtype=np.float32) ** 2
    return x

def cierra(x):
    """Gira un bucle circular para que empiece donde menos se nota la costura (igual que prepara_audio.py)."""
    m = np.asarray(x, dtype=np.float32)
    ant = np.roll(m, 1)
    coste = np.abs(m - ant) + 0.25 * (np.abs(m) + np.abs(ant))
    return np.roll(m, -int(np.argmin(coste)))

def convolucion(x, ir):
    n = len(x) + len(ir) - 1
    k = 1 << int(np.ceil(np.log2(n)))
    return np.fft.irfft(np.fft.rfft(x, k) * np.fft.rfft(ir, k), k)[:n].astype(np.float32)

def sala(seg, semilla, brillo=3000.0):
    """Respuesta al impulso sencilla: ruido que cae 60 dB en 'seg' y se oscurece con el tiempo."""
    n, t = t_de(seg)
    ir = ruido(n, semilla) * np.exp(-6.9 * t / seg)
    ir = filtro(ir, alto=60, bajo=brillo, orden=2)
    ir[0] = 0.0
    return ir / max(rms_de(ir) * np.sqrt(n), 1e-9)

def lejos(x, semilla, mezcla=0.35, seg=1.6, brillo=2200.0):
    """Coloca un sonido 'lejos': seco mas apagado y una cola difusa. Devuelve len(x) + cola."""
    seco = filtro(x, bajo=brillo * 1.4, orden=2)
    cola = convolucion(x, sala(seg, semilla, brillo))
    y = np.zeros(len(cola), np.float32)
    y[:len(seco)] += seco * (1.0 - mezcla)
    y += cola * mezcla * (rms_de(seco) / max(rms_de(cola[:len(seco)]), 1e-9))
    return y

def modos(n, t, t0, lista, semilla=0, fuerza=1.0):
    """Suma de modos amortiguados (frecuencia, amplitud, segundos de caida a -26 dB). Sintesis modal de un cuerpo golpeado."""
    u = np.clip(t - t0, 0, None); on = (t >= t0)
    rng = rng_de(semilla)
    y = np.zeros(n, np.float32)
    for f, a, T in lista:
        y += a * np.sin(2 * np.pi * f * u + rng.uniform(0, 6.28)) * np.exp(-3.0 * u / T)
    return fuerza * on * y

def escribe(rel, x, bucle=False):
    ruta = os.path.join(SALIDA, rel)
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    d = np.clip(np.nan_to_num(np.asarray(x, dtype=np.float32)), -1, 1)
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((d * 32767.0).astype("<i2").tobytes())
    manifiesto["Inquietante/" + rel.replace("\\", "/")] = {
        "s": round(len(d) / SR, 3),
        "pico_db": round(float(20 * np.log10(max(float(np.abs(d).max()), 1e-9))), 1),
        "rms_db": round(float(20 * np.log10(max(rms_de(d), 1e-9))), 1),
        "salto_bucle": round(float(abs(d[0] - d[-1])), 4) if bucle else None,
        "kb": os.path.getsize(ruta) // 1024}

P3 = db(-3.0); P6 = db(-6.0); P9 = db(-9.0)

# ---------------------------------------------------------------- 1) pisadas pesadas con cola (capa bajo la pisada grabada)

def pisada_madera(semilla):
    """Tabla de cuartel: talon + punta (60-95 ms despues), cuerpo grave de la tarima, modos de la tabla y una cola sorda."""
    rng = rng_de(semilla)
    n, t = t_de(0.75)
    talon = filtro(ruido(n, semilla) * np.exp(-t / 0.004), alto=80, bajo=1800, orden=2) * 1.2
    dt = rng.uniform(0.06, 0.095)
    punta = np.roll(filtro(ruido(n, semilla + 1) * np.exp(-t / 0.003), alto=200, bajo=3000, orden=2), int(dt * SR)) * rng.uniform(0.35, 0.6)
    punta[:int(dt * SR)] = 0
    base = rng.uniform(0.92, 1.08)
    cuerpo = modos(n, t, 0.0, [(78 * base, 1.0, 0.18), (112 * base, 0.7, 0.14), (176 * base, 0.45, 0.10)], semilla)
    tabla = modos(n, t, 0.0, [(f * base, a, T) for f, a, T in ((241, 0.35, 0.09), (389, 0.25, 0.07), (577, 0.16, 0.05), (812, 0.08, 0.04))], semilla + 2)
    tabla += modos(n, t, dt, [(f * base * 1.03, a * 0.5, T) for f, a, T in ((241, 0.35, 0.08), (389, 0.25, 0.06))], semilla + 3)
    x = talon + punta + 0.9 * cuerpo + tabla
    # El clavo que cede: un chirrido minimo y grave en una de cada tres (no en todas: se nota el patron).
    if rng.random() < 0.35:
        t0 = rng.uniform(0.09, 0.16)
        x += 0.12 * crujido_madera_senal(n, t, t0, rng.uniform(0.12, 0.22), semilla + 4, grave=True)
    x = fundidos(filtro(x, alto=45, bajo=5000, orden=2), 0.001, 0.25)
    return pico(lejos(x, semilla + 5, mezcla=0.22, seg=0.9, brillo=2600)[:int(0.95 * SR)], P3)

def pisada_metal(semilla):
    """Peldano de chapa de la torre: golpe, modos inarmonicos de placa que tardan en morir y un 'bum' hueco de la estructura."""
    rng = rng_de(semilla)
    n, t = t_de(1.4)
    golpe = filtro(ruido(n, semilla) * np.exp(-t / 0.003), alto=300, bajo=7000, orden=2)
    b = rng.uniform(0.94, 1.06)
    placa = modos(n, t, 0.0, [(f * b, a, T) for f, a, T in ((436, 0.6, 0.55), (1123, 0.45, 0.45), (1871, 0.30, 0.38), (2647, 0.20, 0.30),
                                                             (3511, 0.10, 0.22), (713, 0.35, 0.70))], semilla + 1)
    hueco = modos(n, t, 0.004, [(92 * b, 1.0, 0.45), (137 * b, 0.5, 0.35)], semilla + 2)
    dt = rng.uniform(0.07, 0.1)
    punta = modos(n, t, dt, [(f * b * 1.01, a, T) for f, a, T in ((436, 0.25, 0.4), (1123, 0.2, 0.3))], semilla + 3)
    x = 0.8 * golpe + placa * 0.55 + hueco * 0.9 + punta
    # Tornillo flojo que vibra: zumbido a 30-40 Hz modulando la placa en 1 de cada 2.
    if rng.random() < 0.5:
        x *= 1.0 + 0.25 * np.sin(2 * np.pi * rng.uniform(28, 41) * t) * np.exp(-t / 0.3)
    x = fundidos(filtro(x, alto=60, bajo=7500, orden=2), 0.001, 0.4)
    return pico(lejos(x, semilla + 4, mezcla=0.3, seg=1.6, brillo=4000)[:int(1.7 * SR)], P3)

def pisada_grava(semilla):
    """Bota en grava humeda: un golpe grave y muchas piedrecillas (granos) que se asientan durante 0,3 s."""
    rng = rng_de(semilla)
    n, t = t_de(0.6)
    g = np.zeros(n, np.float32)
    for _ in range(int(rng.integers(70, 110))):
        p = int(abs(rng.normal(0.05, 0.07)) * SR) + int(rng.uniform(0, 0.02) * SR)
        if p >= n - 200: continue
        L = int(rng.uniform(0.001, 0.004) * SR)
        g[p:p + L] += rng.standard_normal(L).astype(np.float32) * rng.uniform(0.1, 1.0) * np.exp(-np.arange(L) / (L / 3.0))
    g = filtro(g, alto=900, bajo=7000, orden=2)
    grave = modos(n, t, 0.0, [(70, 1.0, 0.09), (115, 0.5, 0.07)], semilla) + filtro(ruido(n, semilla + 1) * np.exp(-t / 0.02), bajo=400, orden=2) * 0.8
    x = fundidos(g / max(float(np.abs(g).max()), 1e-9) + 0.7 * grave / max(float(np.abs(grave).max()), 1e-9), 0.001, 0.15)
    return pico(lejos(x, semilla + 2, mezcla=0.18, seg=1.2, brillo=2000)[:int(0.8 * SR)], P3)

def pisada_barro(semilla):
    """Hojas mojadas y barro (bosque): crujido blando de hoja, chapoteo grave y un despegue humedo al levantar el pie."""
    rng = rng_de(semilla)
    n, t = t_de(0.7)
    hoja = filtro(ruido(n, semilla), alto=1500, bajo=6000, orden=2) * np.exp(-((t - 0.04) / 0.05) ** 2) * 0.6
    chap = filtro(ruido(n, semilla + 1), alto=120, bajo=900, orden=2) * np.exp(-t / 0.04)
    burb = np.zeros(n, np.float32)
    for _ in range(int(rng.integers(3, 7))):                 # burbujas: tonos cortos que suben (agua entre las hojas)
        p = int(rng.uniform(0.02, 0.18) * SR); L = int(rng.uniform(0.015, 0.04) * SR); u = np.arange(L) / SR
        f0 = rng.uniform(300, 700)
        burb[p:p + L] += np.sin(2 * np.pi * (f0 * u + 6 * f0 * u * u)) * np.hanning(L) * rng.uniform(0.2, 0.6)
    t1 = rng.uniform(0.32, 0.42)                              # despegue: succion
    desp = filtro(ruido(n, semilla + 2), alto=400, bajo=2500, orden=2) * np.exp(-((t - t1) / 0.03) ** 2) * 0.35
    x = fundidos(hoja + chap / max(float(np.abs(chap).max()), 1e-9) * 0.8 + burb + desp, 0.001, 0.12)
    return pico(lejos(x, semilla + 3, mezcla=0.15, seg=1.0, brillo=1800)[:int(0.85 * SR)], P3)

def pisada_hormigon(semilla):
    """Losa / piedra de la calle: tacon duro, arenilla que rasca y un golpe grave corto. Para Valdara, la cola la pone la sala."""
    rng = rng_de(semilla)
    n, t = t_de(0.55)
    tacon = filtro(ruido(n, semilla) * np.exp(-t / 0.002), alto=600, bajo=8000, orden=2) * 1.3
    tacon += modos(n, t, 0.0, [(1650 * rng.uniform(0.9, 1.1), 0.3, 0.03), (2900, 0.15, 0.02)], semilla)
    dt = rng.uniform(0.07, 0.1)
    rasca = filtro(ruido(n, semilla + 1), alto=1500, bajo=6000, orden=2) * np.exp(-((t - dt - 0.03) / 0.025) ** 2) * 0.25
    grave = modos(n, t, 0.0, [(95, 0.8, 0.05), (160, 0.4, 0.04)], semilla + 2)
    punta = np.roll(tacon, int(dt * SR)) * 0.4; punta[:int(dt * SR)] = 0
    x = fundidos(tacon + punta + rasca + grave, 0.001, 0.1)
    return pico(lejos(x, semilla + 3, mezcla=0.25, seg=1.4, brillo=3500)[:int(0.8 * SR)], P3)

def arrastre(semilla):
    """El pie malo que se arrastra (pasos cojos): roce largo con la suela, irregular, que acaba en un toque flojo."""
    rng = rng_de(semilla)
    L = rng.uniform(0.38, 0.55)
    n, t = t_de(L + 0.25)
    env = np.clip(t / 0.06, 0, 1) * np.clip((L - t) / 0.08, 0, 1)
    tiembla = 1.0 + 0.5 * filtro(ruido(n, semilla), bajo=25, orden=2) * 8.0     # la suela se engancha y suelta
    roce = filtro(ruido(n, semilla + 1), alto=500, bajo=4000, orden=2) * env * np.clip(tiembla, 0.2, 2.0)
    toque = modos(n, t, L - 0.02, [(85, 0.8, 0.06), (140, 0.4, 0.05)], semilla + 2) + filtro(ruido(n, semilla + 3) * np.exp(-np.clip(t - L + 0.02, 0, None) / 0.004) * (t >= L - 0.02), alto=150, bajo=2000, orden=2)
    x = fundidos(roce / max(float(np.abs(roce).max()), 1e-9) * 0.7 + 0.6 * toque, 0.01, 0.1)
    return pico(lejos(x, semilla + 4, mezcla=0.2, seg=1.0, brillo=2500), P6)

# ---------------------------------------------------------------- 2) crujidos de estructura

def crujido_madera_senal(n, t, t0, dur, semilla, grave=False):
    """Stick-slip: la madera roza a tirones. Un tren de impulsos cuya frecuencia sube y baja pasa por los modos de la tabla."""
    rng = rng_de(semilla)
    u = np.clip(t - t0, 0, None); on = (t >= t0) & (u < dur)
    f_ini, f_pico = (rng.uniform(25, 45), rng.uniform(70, 140)) if grave else (rng.uniform(40, 80), rng.uniform(140, 320))
    forma = np.clip(np.sin(np.pi * np.clip(u / dur, 0, 1)), 0, None) ** 0.7
    finst = f_ini + (f_pico - f_ini) * forma * (1.0 + 0.15 * np.sin(2 * np.pi * rng.uniform(3, 7) * u))
    fase = np.cumsum(finst * on) / SR
    imp = (np.diff(np.floor(fase), prepend=0) > 0).astype(np.float32) * forma * on
    imp *= (0.6 + 0.4 * rng.random(n)).astype(np.float32)
    cuerpo = np.zeros(n, np.float32)
    fs = (180, 330, 520, 760, 1150) if not grave else (110, 190, 300, 450)
    for i, f in enumerate(fs):
        cuerpo += banda(imp, f * rng.uniform(0.92, 1.08), 9.0) * (1.0 / (1 + i * 0.6))
    return cuerpo / max(float(np.abs(cuerpo).max()), 1e-9)

def crujido_madera(semilla):
    rng = rng_de(semilla)
    dur = rng.uniform(0.5, 1.3)
    n, t = t_de(dur + 0.9)
    x = crujido_madera_senal(n, t, 0.02, dur, semilla, grave=rng.random() < 0.4)
    if rng.random() < 0.5:                                    # a veces cede dos veces (la segunda, mas corta y floja)
        x += 0.5 * crujido_madera_senal(n, t, 0.05 + dur * rng.uniform(0.6, 0.9), dur * 0.4, semilla + 9)
    x = fundidos(filtro(x, alto=70, bajo=4500, orden=2), 0.01, 0.3)
    return pico(lejos(x, semilla + 1, mezcla=0.3, seg=1.0, brillo=2500), P6)

def crujido_metal(semilla):
    """La estructura de la torre: gemido lento de chapa que se dilata (stick-slip grave por modos metalicos) y un 'tic' termico."""
    rng = rng_de(semilla)
    dur = rng.uniform(0.9, 2.2)
    n, t = t_de(dur + 1.6)
    u = np.clip(t - 0.02, 0, None); on = (u < dur) & (t >= 0.02)
    forma = np.clip(np.sin(np.pi * np.clip(u / dur, 0, 1)), 0, None) ** 1.2
    finst = rng.uniform(18, 30) + rng.uniform(30, 70) * forma
    fase = np.cumsum(finst * on) / SR
    imp = (np.diff(np.floor(fase), prepend=0) > 0).astype(np.float32) * forma * on
    g = np.zeros(n, np.float32)
    for f, a in ((310, 1.0), (587, 0.8), (944, 0.55), (1410, 0.35), (2210, 0.2)):
        g += banda(imp, f * rng.uniform(0.95, 1.05), 40.0) * a          # Q alto: el metal canta
    x = g / max(float(np.abs(g).max()), 1e-9)
    tic = modos(n, t, dur * rng.uniform(0.5, 1.0) + 0.1, [(2650, 0.35, 0.25), (4100, 0.2, 0.15), (1230, 0.25, 0.4)], semilla + 1)
    x = fundidos(filtro(x + tic, alto=90, bajo=6000, orden=2), 0.02, 0.5)
    return pico(lejos(x, semilla + 2, mezcla=0.35, seg=1.8, brillo=3500), P6)

# ---------------------------------------------------------------- 3) ropa

def roce_ropa(semilla, humeda=False):
    """Roce de chaqueta al andar (seca: lona/pana; humeda: tela empapada que se pega y se despega)."""
    rng = rng_de(semilla)
    L = rng.uniform(0.16, 0.32)
    n, t = t_de(L + 0.08)
    env = np.exp(-((t - L * 0.45) / (L * 0.32)) ** 2)
    if not humeda:
        x = filtro(ruido(n, semilla), alto=900, bajo=6500, orden=2) * env
        x *= 1.0 + 0.6 * (filtro(ruido(n, semilla + 1), bajo=60, orden=2) * 10).clip(-1, 1)      # fibras que rozan a golpes
    else:
        x = filtro(ruido(n, semilla), alto=250, bajo=2200, orden=2) * env
        for _ in range(int(rng.integers(2, 5))):              # despegues humedos: chasquiditos graves
            p = int(rng.uniform(0.0, L) * SR); m = int(0.012 * SR)
            if p + m < n:
                x[p:p + m] += filtro(ruido(m, semilla + p), alto=300, bajo=1500, orden=2) * np.hanning(m) * 2.0
        x = x * (1.0 + 0.4 * np.sin(2 * np.pi * rng.uniform(9, 15) * t))
    return pico(fundidos(x, 0.01, 0.05), P9 if not humeda else P6)

# ---------------------------------------------------------------- 4) cuerpos lejanos: respiracion, tarareo

def respiracion(seg, semilla, ciclos, aspera=0.3):
    """Alguien respira detras de la puerta: inspiracion (ruido con formantes de 'a' cerrada) y espiracion mas larga y grave."""
    rng = rng_de(semilla)
    n, t = t_de(seg)
    y = np.zeros(n, np.float32)
    per = seg / ciclos
    for c in range(ciclos):
        t0 = c * per + rng.uniform(0, 0.1)
        ins = per * rng.uniform(0.28, 0.36); pausa = per * 0.06; esp = per * rng.uniform(0.38, 0.46)
        e_in = np.clip((t - t0) / ins, 0, 1); e_in = np.sin(np.pi * e_in) * ((t >= t0) & (t < t0 + ins))
        t1 = t0 + ins + pausa
        e_es = np.clip((t - t1) / esp, 0, 1); e_es = (np.clip(np.sin(np.pi * e_es), 0, None) ** 0.6) * ((t >= t1) & (t < t1 + esp))
        r = ruido(n, semilla + c)
        aire_in = banda(r, 1400 * rng.uniform(0.9, 1.1), 2.5) + 0.6 * banda(r, 2600, 3.0)
        aire_es = banda(r, 650 * rng.uniform(0.9, 1.1), 2.0) + 0.5 * banda(r, 1150, 3.0)
        y += aire_in * e_in * 0.8 + aire_es * e_es
    if aspera > 0:                                            # flema: aspereza que tiembla (la exposicion)
        y *= 1.0 + aspera * np.clip(filtro(ruido(n, semilla + 99), alto=20, bajo=45, orden=2) * 12, -1, 1)
    return y

def tarareo(seg, semilla, desafina=0.0):
    """Tarareo con la boca cerrada ('mmm'), grave, la misma frase de cinco notas que no acaba de resolver.
    desafina: centimos de error que van creciendo a lo largo de la frase."""
    rng = rng_de(semilla)
    n, t = t_de(seg)
    # La frase (siempre la misma: los infectados repiten). Re2-Fa2-Mi2-Re2-Do#2 ... en segundos: (inicio, semitonos desde Re2, duracion)
    frase = ((0.15, 0, 0.9), (1.1, 3, 0.7), (1.85, 2, 1.0), (2.95, 0, 0.8), (3.8, -1, 1.6))
    f_re = 73.42
    f0 = np.full(n, f_re, np.float64); amp = np.zeros(n)
    rep = 0.0
    while rep < seg - 0.5:
        for i, (a, st, d) in enumerate(frase):
            ini = rep + a
            if ini >= seg: break
            err = desafina * (i / 4.0) * (1 if rng.random() < 0.7 else -1)
            m = (t >= ini) & (t < min(seg, ini + d))
            f0[m] = f_re * 2 ** ((st + err / 100.0) / 12.0)
            u = t[m] - ini
            amp[m] = np.clip(u / 0.12, 0, 1) * np.clip((d - u) / 0.2, 0, 1) * rng.uniform(0.75, 1.0)
        rep += 6.2
    k = int(0.06 * SR); f0 = np.convolve(f0, np.ones(k) / k, mode="same")        # portamento entre notas
    amp = np.convolve(amp, np.ones(k) / k, mode="same")
    f0 *= 1.0 + 0.008 * np.sin(2 * np.pi * 4.6 * t) + 0.004 * filtro(ruido(n, semilla), bajo=3, orden=2) * 20
    fase = 2 * np.pi * np.cumsum(f0) / SR
    y = np.zeros(n)
    for h in range(1, 24):                                    # nasal 'mmm': fundamental fuerte, resonancias en 250 y 2500 Hz, sin brillo
        fh = h * f0
        g = 1.0 / h ** 1.2 * (1.0 + 1.5 * np.exp(-((fh - 250) / 90) ** 2) + 0.4 * np.exp(-((fh - 2500) / 300) ** 2))
        g[fh > 3500] = 0
        y += g * np.sin(h * fase)
    y = y * amp + 0.03 * filtro(ruido(n, semilla + 1), alto=200, bajo=1500, orden=2) * amp     # aire por la nariz
    return y.astype(np.float32)

# ---------------------------------------------------------------- 5) agua, aire, maquinas, puertas, pueblo

def gota(semilla, n, t, t0, fuerza=1.0):
    """Gota sobre agua: 'plic' (seno que sube rapido de tono) + chasquido de entrada."""
    rng = rng_de(semilla)
    f0 = rng.uniform(900, 1700)
    u = np.clip(t - t0, 0, None); on = (t >= t0)
    f = f0 * (1.0 + 1.8 * (1 - np.exp(-u / 0.012)))
    burbuja = np.sin(2 * np.pi * np.cumsum(f * on) / SR) * np.exp(-u / 0.025) * on
    chas = filtro(ruido(n, semilla + 1) * np.exp(-u / 0.0015) * on, alto=2000, orden=2) * 0.3
    return fuerza * (burbuja + chas)

def extractores(seg=8.0):
    """Ventiladores bajo la torre aspirando las galerias: paso de pala a 31,5 Hz (se nota en el cuerpo con subwoofer),
    armonicos para altavoces pequenos, batido lento entre dos motores y aire por el conducto. Todo multiplo de 1/8 Hz: cierra solo."""
    n, t = t_de(seg)
    q = 1.0 / seg
    def F(f): return round(f / q) * q
    tonal = (1.0 * np.sin(2 * np.pi * F(31.5) * t) + 0.85 * np.sin(2 * np.pi * F(31.75) * t + 1.0)     # dos motores casi iguales: batido de 0,25 Hz
             + 0.55 * np.sin(2 * np.pi * F(63.0) * t + 0.4) + 0.35 * np.sin(2 * np.pi * F(94.5) * t + 2.0)
             + 0.22 * np.sin(2 * np.pi * F(126.0) * t + 0.7) + 0.10 * np.sin(2 * np.pi * F(189.0) * t + 1.3))
    tonal *= 0.85 + 0.15 * np.sin(2 * np.pi * F(0.5) * t)
    aire = filtro(ruido(n, 501), alto=150, bajo=600, orden=3)
    aire = aire / rms_de(aire) * rms_de(tonal) * db(-14.0) * (1.0 + 0.3 * np.sin(2 * np.pi * F(0.25) * t + 0.5))
    chapa = filtro(ruido(n, 502), alto=1800, bajo=2600, orden=4)                  # rejilla que vibra, casi nada
    chapa = chapa / rms_de(chapa) * rms_de(tonal) * db(-34.0)
    return cierra(a_rms((tonal + aire + chapa).astype(np.float32), -22.0))

def golpe_nudillos(n, t, t0, semilla, fuerza=1.0, sordo=1.0):
    """Nudillos en puerta de madera maciza: chasquido corto + cuerpo de la hoja (modos 120-500 Hz)."""
    rng = rng_de(semilla)
    u = np.clip(t - t0, 0, None); on = (t >= t0)
    chas = filtro(ruido(n, semilla) * np.exp(-u / 0.002) * on, alto=400, bajo=3500 * sordo, orden=2)
    hoja = modos(n, t, t0, [(f * rng.uniform(0.97, 1.03), a, T) for f, a, T in ((128, 1.0, 0.14), (197, 0.7, 0.11), (311, 0.45, 0.08), (488, 0.25, 0.05))], semilla + 1)
    return fuerza * (0.7 * chas + hoja)

def golpes_dos_tiempos(semilla, separacion, fuerzas, sordo=1.0, lejos_mezcla=0.2):
    """Los dos golpes de Fred (separados 0,43 s en su animacion): siempre los mismos, para que el jugador los reconozca."""
    n, t = t_de(separacion + 1.0)
    x = golpe_nudillos(n, t, 0.01, semilla, fuerzas[0], sordo) + golpe_nudillos(n, t, 0.01 + separacion, semilla + 7, fuerzas[1], sordo)
    x = filtro(x, alto=60, bajo=5000 * sordo, orden=2)
    return pico(fundidos(lejos(x, semilla + 3, mezcla=lejos_mezcla, seg=1.1, brillo=2500 * sordo), 0.001, 0.3), P3)

def rendija(seg=8.0):
    """Aire que entra por debajo de la puerta: silbido estrecho que oscila (900-1300 Hz) y un soplo grave. Bucle."""
    n, t = t_de(seg)
    q = 1.0 / seg
    r = ruido(n, 601)
    lento = 0.5 + 0.5 * np.sin(2 * np.pi * 1 * q * t) * np.sin(2 * np.pi * 3 * q * t + 1.0)
    silbido = np.zeros(n, np.float32)
    for k, fc in enumerate((940.0, 1130.0, 1290.0)):          # tres bandas que se turnan (la rendija no es regular)
        silbido += banda(r, fc, 30.0) * (0.5 + 0.5 * np.sin(2 * np.pi * (2 + k) * q * t + k * 2.1)) ** 2
    soplo = filtro(ruido(n, 602), alto=80, bajo=400, orden=2)
    x = silbido / rms_de(silbido) * 0.6 * lento + soplo / rms_de(soplo) * 0.5 * (0.6 + 0.4 * lento)
    return cierra(a_rms(x.astype(np.float32), -26.0))

def persiana(semilla):
    """Persiana de lamas de madera que baja de golpe medio metro: traqueteo de lamas y un golpe seco al trabarse."""
    rng = rng_de(semilla)
    n, t = t_de(1.6)
    x = np.zeros(n, np.float32)
    tt = 0.02; paso = 0.035
    for i in range(int(rng.integers(9, 15))):
        x += golpe_nudillos(n, t, tt, semilla + i, rng.uniform(0.15, 0.35), sordo=1.3) * 0.6
        tt += paso * rng.uniform(0.8, 1.2); paso *= 0.97
    x += golpe_nudillos(n, t, tt + 0.03, semilla + 50, 1.0, sordo=0.8)
    x += 0.3 * crujido_madera_senal(n, t, tt + 0.2, 0.35, semilla + 51)
    x = filtro(x, alto=80, bajo=5000, orden=2)
    return pico(fundidos(lejos(x, semilla + 52, mezcla=0.35, seg=1.6, brillo=2500), 0.001, 0.4), P6)

def campana(semilla):
    """El viento mueve la campana sin tocarla: un golpe flojo del badajo, parciales de campana (hum, fundamental, tercera menor, quinta, octava)."""
    n, t = t_de(6.0)
    f = 196.0
    x = modos(n, t, 0.02, [(f * 0.5, 0.6, 5.5), (f, 0.8, 4.0), (f * 1.2, 0.5, 3.0), (f * 1.5, 0.3, 2.2), (f * 2.0, 0.4, 2.5), (f * 2.51, 0.15, 1.4),
                           (f * 2.0 * 1.004, 0.3, 2.5)], semilla)                 # octava desdoblada: batido lento, campana vieja
    x += filtro(ruido(n, semilla + 1) * np.exp(-t / 0.003), alto=1000, bajo=5000, orden=2) * 0.2
    return pico(fundidos(lejos(filtro(x, bajo=2500, orden=2), semilla + 2, mezcla=0.45, seg=3.0, brillo=1800), 0.001, 1.0), db(-8.0))

# ---------------------------------------------------------------- generacion

def genera():
    for i in range(6):
        escribe("Pasos/madera_pesada_%d.wav" % (i + 1), pisada_madera(1000 + i * 13))
        escribe("Pasos/metal_pesada_%d.wav" % (i + 1), pisada_metal(1100 + i * 13))
        escribe("Pasos/grava_pesada_%d.wav" % (i + 1), pisada_grava(1200 + i * 13))
        escribe("Pasos/hojas_pesada_%d.wav" % (i + 1), pisada_barro(1300 + i * 13))
        escribe("Pasos/hormigon_pesada_%d.wav" % (i + 1), pisada_hormigon(1400 + i * 13))
    for i in range(4):
        escribe("Pasos/arrastre_%d.wav" % (i + 1), arrastre(1500 + i * 13))
    for i in range(6):
        escribe("Crujidos/madera_%d.wav" % (i + 1), crujido_madera(2000 + i * 17))
        escribe("Crujidos/metal_%d.wav" % (i + 1), crujido_metal(2100 + i * 17))
    for i in range(8):
        escribe("Ropa/roce_%d.wav" % (i + 1), roce_ropa(3000 + i * 7))
    for i in range(6):
        escribe("Ropa/ropa_humeda_%d.wav" % (i + 1), roce_ropa(3100 + i * 7, humeda=True))

    # Respiracion lejana: tres sueltas (un ciclo largo, detras de una puerta) y un bucle de 8 s (dos ciclos).
    for i in range(3):
        r = respiracion(4.2, 4000 + i * 11, 1, aspera=0.25 + 0.2 * i)
        r = filtro(r, alto=200, bajo=3000, orden=2)
        escribe("Cuerpos/respiracion_%d.wav" % (i + 1), pico(fundidos(lejos(r, 4050 + i, mezcla=0.3, seg=1.2, brillo=2200)[:int(4.6 * SR)], 0.05, 0.4), P9))
    rb = filtro(respiracion(8.0, 4100, 2, aspera=0.35), alto=200, bajo=3000, orden=2)
    escribe("Cuerpos/respiracion_bucle.wav", cierra(a_rms(rb, -30.0)), bucle=True)

    # Tarareo lejano: la misma frase; el 2 algo mas desafinado; el 3 muy lejano (al fondo de una calle con niebla).
    for i, (des, mezcla, brillo) in enumerate(((18.0, 0.35, 1600.0), (38.0, 0.4, 1400.0), (25.0, 0.6, 900.0))):
        x = filtro(tarareo(7.0, 4200 + i, desafina=des), alto=55, bajo=1800, orden=2)
        escribe("Cuerpos/tarareo_%d.wav" % (i + 1), pico(fundidos(lejos(x, 4250 + i, mezcla=mezcla, seg=2.2, brillo=brillo)[:int(8.2 * SR)], 0.2, 1.0), db(-10.0)))

    # Goteo: seis gotas sueltas y un bucle de 12 s irregular (nunca a ritmo fijo: el oido busca el patron y no lo encuentra).
    for i in range(6):
        n, t = t_de(0.5)
        escribe("Agua/gota_%d.wav" % (i + 1), pico(fundidos(lejos(gota(5000 + i, n, t, 0.005), 5050 + i, mezcla=0.4, seg=0.9, brillo=4000)[:int(0.9 * SR)], 0.001, 0.2), P9))
    n, t = t_de(12.0)
    rng = rng_de(5100)
    g = np.zeros(n, np.float32); tt = 0.3
    while tt < 11.5:
        g += gota(5100 + int(tt * 100), n, t, tt, rng.uniform(0.3, 1.0))
        tt += rng.choice([rng.uniform(0.45, 0.8), rng.uniform(1.2, 2.6)])
    g = lejos(g, 5101, mezcla=0.45, seg=1.0, brillo=3500)
    gb = g[:n].copy(); gb[:len(g) - n] += g[n:]                 # la cola del final cae sobre el principio: bucle sin corte
    fondo = filtro(ruido(n, 5102), alto=60, bajo=300, orden=2)
    escribe("Agua/goteo_bucle.wav", cierra(a_rms(gb + fondo / rms_de(fondo) * rms_de(gb) * db(-24.0), -30.0)), bucle=True)

    # Maquinas y aire.
    escribe("Maquinas/extractores_bucle.wav", extractores(), bucle=True)
    escribe("Aire/niebla_rendija_bucle.wav", rendija(), bucle=True)

    # Puertas: golpes en dos tiempos (0,43 s, como la animacion de Fred). 1 = el de Fred; 2 = mas fuerte; 3 = lejano, otra puerta.
    escribe("Puertas/golpe_doble_1.wav", golpes_dos_tiempos(6000, 0.43, (1.0, 0.85)))
    escribe("Puertas/golpe_doble_2.wav", golpes_dos_tiempos(6010, 0.43, (1.0, 1.0), sordo=0.9))
    escribe("Puertas/golpe_doble_3.wav", golpes_dos_tiempos(6020, 0.43, (0.8, 0.7), sordo=0.6, lejos_mezcla=0.5))

    # Pueblo (para los puntos con nombre del mapa).
    for i in range(2):
        escribe("Pueblo/persiana_%d.wav" % (i + 1), persiana(7000 + i * 9))
    escribe("Pueblo/campana_viento.wav", campana(7100))

# ---------------------------------------------------------------- comprobacion con numeros

def comprueba():
    pegas = []
    for rel, v in sorted(manifiesto.items()):
        if v["pico_db"] > -0.5:
            pegas.append("PICO %s: %.1f dBFS" % (rel, v["pico_db"]))
        if v["salto_bucle"] is not None and v["salto_bucle"] > 0.05:
            pegas.append("BUCLE %s: salto %.4f" % (rel, v["salto_bucle"]))
        if v["rms_db"] < -60:
            pegas.append("CASI MUDO %s: RMS %.1f dBFS" % (rel, v["rms_db"]))
    return pegas

genera()
if len(args) > 1:
    json.dump(manifiesto, open(args[1], "w", encoding="utf-8"), indent=1)
total = 0
for k in sorted(manifiesto):
    total += manifiesto[k]["kb"]
    print(k, manifiesto[k])
print("ARCHIVOS", len(manifiesto), "TOTAL_KB", total)
pegas = comprueba()
print("COMPROBACION:", "todo en norma" if not pegas else "%d cosas que mirar" % len(pegas))
for p in pegas:
    print("  " + p)
