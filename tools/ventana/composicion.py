#!/usr/bin/env python3
"""
LA VENTANA — composición coherente con el mapa (hilo ventana).

Saca de los constructores del bosque lo que se ve desde la ventana de la cabaña y lo proyecta con perspectiva real sobre
el plano de la imagen (320 × 180, la resolución de pintura; las PNG se escalan ×3 a 960 × 540).

  · Pose de la ventana: BosqueAsentamiento (casa en CasaPos, girada para que la puerta mire al cruce de senderos;
    «ventana_cortinas» en local (-0,8; 0,955; 2,145), pared z+). Cámara: la fórmula de EngancheVistas2.CamaraVentana
    (local.x, 1,52 m, local.z, 0,32 m fuera del cristal; girada hacia la furgoneta, recortado a ±45° × 0,85; 5° hacia
    abajo; FotoEscena: FOV vertical 58°, 16:9). Se conserva esa fórmula para que la imagen pintada encaje con la foto
    real que sustituye.
  · Lo que hay en el cono: torre, postes del tendido, sendero y ramal, claro, pozo, carro, cajas, lomas del terreno
    (Elevation de BosqueBuilder) y el bosque (Densidad, Arboles).

Aproximaciones (apuntadas en el JSON, «aproximado»: true):
  · Mathf.PerlinNoise de Unity no está documentado bit a bit: aquí va un Perlin mejorado 2D normalizado a 0..1. Las
    lomas y las manchas de bosque salen con la forma correcta pero no idénticas.
  · Los árboles los coloca UnityEngine.Random (InitState 1987), que no se puede reproducir fuera de Unity: el bosque de
    la composición es estadístico (misma rejilla, misma densidad, otra tirada). La linde y los huecos (sendero, claro,
    calle del tendido) sí son los del mapa.
  · La comprobación exacta es en Unity: menú THE FOG → Ventana → Exportar cono (Assets/Editor/Vistas/ConoVentana.cs)
    escribe tools/ventana/cono_unity.json con lo que hay de verdad en el cono en la escena reconstruida.

Huella: hash de los fragmentos de código de los constructores de los que sale la composición. comprobar.sh lo
recalcula y avisa si el constructor del bosque cambia lo que ve la ventana (hay que volver a pintar).

Uso: python3 tools/ventana/composicion.py            → escribe tools/ventana/composicion_ventana.json
     python3 tools/ventana/composicion.py --comprobar → solo compara la huella (sale con 1 si no coincide)
"""
import hashlib
import json
import math
import os
import random
import re
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SALIDA = os.path.join(RAIZ, "tools", "ventana", "composicion_ventana.json")
W, H = 320, 180

# ------------------------------------------------------------------ Datos de los constructores (copiados a mano)

CASA = (11.0, -8.0)
TORRE = (-100.0, -8.0)
FURGONETA = (7.14, 2.84)
POSTES = [(-9.52, -1.37), (-30.02, 3.19), (-48.58, 5.22), (-68.50, -1.42), (-88.42, -8.06)]
SENDEROS = [
    [(0, -150), (-12, -110), (10, -70), (-5, -30), (0, 0), (25, 35), (62, 62), (70, 105), (40, 150)],
    [(0, 0), (-45, 10), (-90, -5)],
]
CLAROS = [(3, -3, 17.0), (-96, -6, 17.0), (62, 62, 8.0)]
EDIFICIOS = [(11.0, -8.0, 6.5), (-100.0, -8.0, 9.0)]
RADIO, CELDA = 200.0, 6.2
VENTANA_LOCAL = (-0.8, 0.955, 2.145)
ALTURA_OJO, FUERA, GIRO_MAX, GIRO_FACTOR, CABECEO, FOV_V = 1.52, 0.32, 45.0, 0.85, 5.0, 58.0
TORRE_ALTO = 19.6          # cabina a 18,65 m (LocalEmisora) más el tejado
POSTE_ALTO = 7.0

# Fragmentos de código que deciden la composición (para la huella).
FUENTES = [
    ("Assets/Editor/Entorno/BosqueBuilder.cs", [r"static readonly Vector2\[\]\[\] Senderos", r"static readonly Vector3\[\] Claros",
                                                 r"const float Size", r"const float Radio", r"const float Celda",
                                                 r"static float Densidad", r"static float Elevation", r"static float ElevacionLibre",
                                                 r"static int Arboles", r"Random.InitState"]),
    ("Assets/Editor/Entorno/BosqueAsentamiento.cs", [r"static readonly Vector3\[\] Edificios", r"Vector3 quiero = ",
                                                      r"\"ventana_cortinas\"", r"pozo/pozo.gltf", r"carro/carro.gltf",
                                                      r"Coche.fbx", r"Prop_Box.fbx", r"Luz porche"]),
    ("Assets/Scripts/Entorno/MundoBosque.cs", [r"Vector2 Torre", r"Vector2 Casa", r"Vector2 Furgoneta", r"Vector2\[\] Postes"]),
    ("Assets/Scripts/Vistas/EngancheVistas2.cs", [r"bool CamaraVentana"]),
]


def huella():
    """Hash de los bloques de código de los que sale la composición (cada bloque: la línea y las 24 siguientes)."""
    h = hashlib.sha256()
    for ruta, marcas in FUENTES:
        p = os.path.join(RAIZ, ruta)
        if not os.path.exists(p):
            h.update(("FALTA " + ruta).encode())
            continue
        lineas = open(p, encoding="utf-8").read().splitlines()
        for m in marcas:
            rx = re.compile(m)
            idx = next((i for i, l in enumerate(lineas) if rx.search(l)), None)
            if idx is None:
                h.update(("SIN " + m).encode())
                continue
            # Hasta la primera línea en blanco (o 30 líneas): el bloque que define el dato.
            bloque = []
            for l in lineas[idx:idx + 30]:
                if not l.strip() and bloque:
                    break
                bloque.append(re.sub(r"\s+", " ", l.split("//")[0]).strip())
            h.update(("\n".join(bloque)).encode())
    return h.hexdigest()[:16]


# ------------------------------------------------------------------ Ruido y utilidades

_P = list(range(256))
random.Random(0).shuffle(_P)
_P = _P + _P


def _fade(t):
    return t * t * t * (t * (t * 6 - 15) + 10)


def _grad(h, x, y):
    h &= 7
    u, v = (x, y) if h < 4 else (y, x)
    return (u if h & 1 == 0 else -u) + (v if h & 2 == 0 else -v)


def perlin(x, y):
    """Perlin mejorado 2D en 0..1 (aproxima Mathf.PerlinNoise)."""
    xi, yi = int(math.floor(x)) & 255, int(math.floor(y)) & 255
    xf, yf = x - math.floor(x), y - math.floor(y)
    u, v = _fade(xf), _fade(yf)
    aa, ab = _P[_P[xi] + yi], _P[_P[xi] + yi + 1]
    ba, bb = _P[_P[xi + 1] + yi], _P[_P[xi + 1] + yi + 1]
    x1 = _grad(aa, xf, yf) + u * (_grad(ba, xf - 1, yf) - _grad(aa, xf, yf))
    x2 = _grad(ab, xf, yf - 1) + u * (_grad(bb, xf - 1, yf - 1) - _grad(ab, xf, yf - 1))
    return max(0.0, min(1.0, (x1 + v * (x2 - x1)) * 0.5 + 0.5))


def smooth(a, b, v):
    t = max(0.0, min(1.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def dseg(p, a, b):
    ax, az = a; bx, bz = b; px, pz = p
    dx, dz = bx - ax, bz - az
    l2 = dx * dx + dz * dz
    t = 0.0 if l2 == 0 else max(0.0, min(1.0, ((px - ax) * dx + (pz - az) * dz) / l2))
    return math.hypot(px - ax - t * dx, pz - az - t * dz)


def dsendero(p):
    return min(dseg(p, s[i], s[i + 1]) for s in SENDEROS for i in range(len(s) - 1))


def dclaro(p):
    return min(math.hypot(p[0] - c[0], p[1] - c[1]) - c[2] for c in CLAROS)


def densidad(p):
    d = smooth(2.4, 6, dsendero(p)) * smooth(-1, 5, dclaro(p))
    d *= 1 - smooth(RADIO - 20, RADIO, math.hypot(*p))
    n = perlin(p[0] * 0.03 + 71, p[1] * 0.03 + 19)
    return d * (0.35 + 0.65 * smooth(0.25, 0.5, n))


def muerte(p):
    return smooth(0.45, 0.7, perlin(p[0] * 0.017 + 5, p[1] * 0.017 + 133))


def elev_libre(x, z):
    hills = (perlin(x * 0.012 + 13, z * 0.012 + 7) - 0.45) * 11 + (perlin(x * 0.05 + 3, z * 0.05 + 91) - 0.5) * 1.8
    hills += smooth(150, 240, math.hypot(x, z)) * perlin(x * 0.02 + 50, z * 0.02) * 20
    flat = 0.45 + 0.55 * smooth(2, 14, dsendero((x, z)))
    flat *= 0.25 + 0.75 * smooth(0, 16, dclaro((x, z)))
    return hills * flat


def elevacion(x, z):
    h = elev_libre(x, z)
    for ex, ez, er in EDIFICIOS:
        t = 1 - smooth(er + 1.5, er + 9, math.hypot(x - ex, z - ez))
        if t > 0:
            h = h + (elev_libre(ex, ez) - h) * t
    return h


def bajo_tendido(p):
    linea = [CASA] + POSTES + [TORRE]
    return any(dseg(p, linea[i], linea[i + 1]) < 7.5 for i in range(len(linea) - 1))


# ------------------------------------------------------------------ Cámara

def rot_y(v, grados):
    """Giro de Unity alrededor de +Y (de +z hacia +x)."""
    a = math.radians(grados)
    return (v[0] * math.cos(a) + v[1] * math.sin(a), -v[0] * math.sin(a) + v[1] * math.cos(a))


def camara():
    quiero = (-CASA[0], -CASA[1]); n = math.hypot(*quiero); quiero = (quiero[0] / n, quiero[1] / n)
    # FromToRotation(frente = +x local, quiero): +x local → quiero; +z local → giro igual de (0,1).
    ang = math.degrees(math.atan2(quiero[1], quiero[0]))      # ángulo matemático de +x a quiero
    def local(lx, lz):
        a = math.radians(ang)
        return (lx * math.cos(a) - lz * math.sin(a), lx * math.sin(a) + lz * math.cos(a))
    normal = local(0, 1)
    wx, wz = local(VENTANA_LOCAL[0], VENTANA_LOCAL[2])
    ventana = (CASA[0] + wx, CASA[1] + wz)
    pos = (ventana[0] + normal[0] * FUERA, ventana[1] + normal[1] * FUERA)
    a = (FURGONETA[0] - pos[0], FURGONETA[1] - pos[1]); na = math.hypot(*a); a = (a[0] / na, a[1] / na)
    cruz = normal[1] * a[0] - normal[0] * a[1]                # signo de Vector3.SignedAngle(normal, a, up)
    giro = math.degrees(math.acos(max(-1, min(1, normal[0] * a[0] + normal[1] * a[1])))) * (1 if cruz > 0 else -1)
    giro = max(-GIRO_MAX, min(GIRO_MAX, giro)) * GIRO_FACTOR
    d = rot_y(normal, giro)
    suelo = elevacion(*CASA)
    return {"casa_quiero": quiero, "normal_ventana": normal, "ventana": ventana, "pos": pos, "dir": d, "giro": giro,
            "altura_suelo": suelo, "y_ojo": suelo + 0.25 + ALTURA_OJO}


def proyectar(cam, x, y, z):
    """Punto del mundo → (px, py, profundidad) en la imagen de 320 × 180, o None si queda detrás."""
    fx, fz = cam["dir"]
    rx, rz = fz, -fx                                          # derecha de la cámara (Unity: forward × up)
    dx, dy, dz = x - cam["pos"][0], y - cam["y_ojo"], z - cam["pos"][1]
    adelante = dx * fx + dz * fz
    derecha = dx * rx + dz * rz
    c, s = math.cos(math.radians(CABECEO)), math.sin(math.radians(CABECEO))
    prof = adelante * c - dy * s                              # cabeceo hacia abajo
    arriba = dy * c + adelante * s
    if prof <= 0.05:
        return None
    t = math.tan(math.radians(FOV_V / 2))
    px = W / 2 + derecha / (prof * t * W / H) * (W / 2)
    py = H / 2 - arriba / (prof * t) * (H / 2)
    return (px, py, prof)


def dentro(pt, margen=40):
    return pt is not None and -margen <= pt[0] <= W + margen and -margen <= pt[1] <= H + margen


# ------------------------------------------------------------------ Composición

def componer():
    cam = camara()
    out = {"version": 1, "aproximado": True, "huella": huella(), "resolucion": [W, H], "escala_png": 3,
           "camara": {"pos": [round(cam["pos"][0], 3), round(cam["pos"][1], 3)], "y_ojo": round(cam["y_ojo"], 2),
                      "dir": [round(cam["dir"][0], 4), round(cam["dir"][1], 4)], "giro_hacia_furgoneta": round(cam["giro"], 2),
                      "normal_ventana": [round(cam["normal_ventana"][0], 4), round(cam["normal_ventana"][1], 4)],
                      "ventana": [round(cam["ventana"][0], 3), round(cam["ventana"][1], 3)], "fov_v": FOV_V, "cabeceo": CABECEO},
           "nota": "Generado por tools/ventana/composicion.py. Ver la cabecera del script para las aproximaciones."}

    def punto(nombre, x, z, alto=0.0, extra=None):
        y = elevacion(x, z)
        b = proyectar(cam, x, y, z)
        t = proyectar(cam, x, y + alto, z) if alto else b
        if not dentro(b) and not dentro(t):
            return None
        e = {"id": nombre, "mundo": [round(x, 2), round(z, 2)], "suelo": [round(b[0], 1), round(b[1], 1)] if b else None,
             "dist": round(b[2], 1) if b else None}
        if alto and t:
            e["cima"] = [round(t[0], 1), round(t[1], 1)]
        if extra:
            e.update(extra)
        return e

    objetos = []
    q = cam["casa_quiero"]; lado = (q[1], -q[0])   # Cross(up, quiero) = (qz, -qx)
    def en(ad, de):
        return (CASA[0] + q[0] * ad + lado[0] * de, CASA[1] + q[1] * ad + lado[1] * de)
    for nombre, (ad, de), alto in [("pozo", (8.5, -8.5), 1.6), ("carro", (-3, -8.5), 1.4), ("cajas", (4.5, -2.6), 0.6),
                                   ("furgoneta", (9.5, 6.5), 1.9), ("generador", (1.2, 4.4), 1.0)]:
        x, z = en(ad, de)
        e = punto(nombre, x, z, alto)
        if e:
            objetos.append(e)
    e = punto("torre", TORRE[0], TORRE[1], TORRE_ALTO)
    if e:
        objetos.append(e)
    postes = []
    for i, (x, z) in enumerate(POSTES):
        e = punto("poste_%d" % (i + 1), x, z, POSTE_ALTO)
        if e:
            postes.append(e)
    out["objetos"] = objetos
    out["postes"] = postes

    # Sendero y ramal: polilíneas proyectadas, troceadas cada 2 m.
    caminos = []
    for s in SENDEROS:
        pts = []
        for i in range(len(s) - 1):
            a, b = s[i], s[i + 1]
            n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 2))
            for k in range(n + 1):
                x = a[0] + (b[0] - a[0]) * k / n; z = a[1] + (b[1] - a[1]) * k / n
                p = proyectar(cam, x, elevacion(x, z) + 0.02, z)
                if p and dentro(p, 0) and p[2] < 160:
                    pts.append([round(p[0], 1), round(p[1], 1), round(p[2], 1)])
        caminos.append(pts)
    out["caminos"] = caminos

    # Horizonte del terreno: por columna, el ángulo más alto del suelo hasta 240 m.
    horizonte = []
    for px in range(0, W, 4):
        mejor = H
        for dist in [4 + i * 3 for i in range(80)]:
            ang = math.atan((px - W / 2) / (W / 2) * math.tan(math.radians(FOV_V / 2)) * W / H)
            dx, dz = rot_y(cam["dir"], math.degrees(ang))
            x, z = cam["pos"][0] + dx * dist, cam["pos"][1] + dz * dist
            p = proyectar(cam, x, elevacion(x, z), z)
            if p:
                mejor = min(mejor, p[1])
        horizonte.append([px, round(mejor, 1)])
    out["horizonte"] = horizonte

    # Bosque estadístico: la rejilla de Arboles con otra tirada (System.Random 1987), solo dentro del cono.
    rnd = random.Random(1987)
    arboles = []
    x = -RADIO
    while x <= RADIO:
        z = -RADIO
        while z <= RADIO:
            jx, jz = rnd.uniform(-0.42, 0.42), rnd.uniform(-0.42, 0.42)
            roll, tipo, seco, s = rnd.random(), rnd.random(), rnd.random(), rnd.uniform(0.7, 1.05)
            p = (x + jx * CELDA, z + jz * CELDA)
            z += CELDA
            dist = math.hypot(p[0] - cam["pos"][0], p[1] - cam["pos"][1])
            if dist > 150 or roll > densidad(p) or bajo_tendido(p) or math.hypot(p[0] - CASA[0], p[1] - CASA[1]) < 8:
                continue
            pinar = smooth(0.38, 0.55, perlin(p[0] * 0.011 + 201, p[1] * 0.011 + 47))
            es_pino = tipo < 0.15 + 0.77 * pinar
            es_seco = seco < 0.18 + 0.74 * muerte(p)
            alto = (14 if es_pino else 11) * s
            y = elevacion(*p)
            b = proyectar(cam, p[0], y, p[1]); t = proyectar(cam, p[0], y + alto, p[1])
            if not b or not t or not (-30 <= b[0] <= W + 30) or t[1] > H + 10:
                continue
            arboles.append({"x": round(b[0], 1), "y": round(b[1], 1), "cima": round(t[1], 1), "dist": round(b[2], 1),
                            "pino": es_pino, "seco": es_seco, "s": round(s, 2)})
        x += CELDA
    arboles.sort(key=lambda a: -a["dist"])
    out["arboles"] = arboles

    # Sitios de los eventos: puntos reales del mapa proyectados (el pintor coloca ahí las siluetas).
    sitios = {}
    def sitio(nombre, x, z, nota):
        y = elevacion(x, z)
        p = proyectar(cam, x, y, z)
        if p and dentro(p, 0):
            alto_px = (1.0 / (p[2] * math.tan(math.radians(FOV_V / 2)))) * (H / 2)   # píxeles por metro a esa distancia
            sitios[nombre] = {"mundo": [round(x, 2), round(z, 2)], "suelo": [round(p[0], 1), round(p[1], 1)],
                              "dist": round(p[2], 1), "px_por_metro": round(alto_px, 2), "nota": nota}
    d = cam["dir"]; pos = cam["pos"]
    def delante(m, desvio=0.0):
        dd = rot_y(d, desvio)
        return (pos[0] + dd[0] * m, pos[1] + dd[1] * m)
    # Linde: el primer árbol cerrado en la dirección de la vista (el borde del claro grande, radio 17 alrededor de (3,-3)).
    sitio("cerca", *delante(4.6, 6), "a pocos metros del cristal, en la hierba de delante de la casa")
    sitio("centro", *delante(10, -6), "el centro de la explanada de la casa, entre la ventana y el carro")
    sitio("pozo", *en(8.5, -7.2), "junto al pozo (delante, a su derecha)")
    sitio("carro", *en(-3, -7.4), "al lado del carro")
    sitio("cruce", 0.5, -1.0, "el cruce de senderos")
    sitio("ramal", -22.0, 5.4, "el ramal hacia la torre, entre el primer y el segundo poste")
    sitio("linde", *delante(24, -14), "la linde del claro, al pie de los primeros árboles")
    sitio("linde_lejos", *delante(30, 18), "la linde por el lado del ramal")
    sitio("poste", POSTES[0][0] + 0.8, POSTES[0][1] - 0.6, "al pie del primer poste del tendido")
    sitio("torre", TORRE[0] + 6, TORRE[1] - 3, "al pie de la torre, a lo lejos")
    out["sitios"] = sitios
    return out


def main():
    if "--comprobar" in sys.argv:
        if not os.path.exists(SALIDA):
            print("[ventana] falta composicion_ventana.json"); sys.exit(1)
        guardada = json.load(open(SALIDA, encoding="utf-8")).get("huella")
        actual = huella()
        if guardada != actual:
            print("[ventana] AVISO: el constructor del bosque ha cambiado lo que ve la ventana (huella %s ≠ %s)." % (actual, guardada))
            print("          Vuelve a generar la composición (tools/ventana/composicion.py) y a pintar (pintar_ventana.py).")
            sys.exit(1)
        print("[ventana] huella de la composición al día: " + actual)
        return
    out = componer()
    with open(SALIDA, "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)
    print("[ventana] composición: %d objetos, %d postes, %d árboles, %d sitios; huella %s" % (
        len(out["objetos"]), len(out["postes"]), len(out["arboles"]), len(out["sitios"]), out["huella"]))
    for o in out["objetos"] + out["postes"]:
        print("   ", o["id"], o.get("suelo"), o.get("cima"), o.get("dist"))
    for k, v in out["sitios"].items():
        print("    sitio", k, v["suelo"], v["dist"])


if __name__ == "__main__":
    main()
