"""Comprueba numéricamente unas marcas del esqueleto de Fred contra su malla (Fred_media).

  blender -b --factory-startup --disable-autoexec Fred_media.blend -P comprobar_marcas.py -- <marcas.json>

Para cada articulación (cabeza de cada hueso y colas finales) imprime:
  - dentro/fuera de la malla (paridad de rayos, 7 direcciones, voto) y distancia a la superficie más cercana;
  - espesores: distancia a la primera superficie hacia fuera (lateral), hacia dentro, delante (-Y), detrás (+Y), arriba y abajo;
  - en los miembros: desviación respecto al centroide del corte perpendicular al miembro que pasa por la marca.
Además: continuidad de la cadena del tronco (cola = cabeza del siguiente, x = 0), simetría izquierda/derecha de las
marcas, root sin tocar, y las medidas de conjunto (ángulos de brazos y piernas, anchuras, dirección de los pies).
"""
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rev_lib  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:]
with open(argv[0], encoding="utf-8") as f:
    datos = json.load(f)
H = {k: (np.array(v["cabeza"], dtype=float), np.array(v["cola"], dtype=float)) for k, v in datos["huesos"].items()}
EXTRAS = {k: np.array(v, dtype=float) for k, v in datos.get("extras", {}).items()}

obj = bpy.data.objects["Fred_media"]
V, T = rev_lib.cargar_malla(obj)
D = rev_lib.Dentro(V, T)


def norm(v):
    v = np.asarray(v, dtype=float)
    return v / np.linalg.norm(v)


def espesores(p):
    """Distancia a la primera superficie en: fuera (alejándose de x = 0), dentro, delante (-Y), detrás (+Y), arriba, abajo."""
    sx = 1.0 if p[0] >= 0 else -1.0
    res = []
    for d in ((sx, 0, 0), (-sx, 0, 0), (0, -1, 0), (0, 1, 0), (0, 0, 1), (0, 0, -1)):
        loc = D.bvh.ray_cast(Vector(p), Vector(d))[0]
        res.append((loc - Vector(p)).length if loc is not None else float("nan"))
    return res


def centro_corte(p, n, radio=0.25):
    """Centroide del contorno (del corte por p con normal n) que contiene a p; None si p no cae dentro de ninguno."""
    cs = rev_lib.corte(V, T, p, n, area_min=5e-5)
    mejor = None
    for c in cs:
        uv = np.stack([(c["pts"] - p) @ c["u"], (c["pts"] - p) @ c["v"]], axis=1)
        if rev_lib.punto_en_poligono(uv, np.zeros(2)):
            if mejor is None or c["area"] < mejor["area"]:
                mejor = c
    return mejor


print("[comp] marcas: %s" % argv[0])
print("[comp] %-22s %-26s dentro votos dist_sup  fuera  dentro delante detras arriba abajo" % ("articulacion", "posicion"))
PUNTOS = []
for nombre, (cab, col) in H.items():
    PUNTOS.append((nombre + ".cabeza", cab))
for nombre in ("root", "head", "hand.L", "hand.R", "toe.L", "toe.R"):
    PUNTOS.append((nombre + ".cola", H[nombre][1]))
for k, v in EXTRAS.items():
    PUNTOS.append(("extra." + k, v))
fuera = []
for etq, p in PUNTOS:
    if etq.startswith("root"):
        continue
    ok, votos, total = D.dentro(p)
    e = espesores(p)
    print("[comp] %-22s (%+.4f,%+.4f,%.4f)  %-5s %d/%d  %.3f    %.3f  %.3f  %.3f   %.3f  %.3f  %.3f" % (
        etq, p[0], p[1], p[2], "SI" if ok else "NO", votos, total, D.distancia(p), *e))
    if not ok and not etq.startswith("extra."):
        fuera.append(etq)
print("[comp] articulaciones FUERA de la malla: %s" % (fuera or "ninguna"))

# ---- Desviación respecto al centroide del corte del miembro (plano perpendicular a la bisectriz de los dos huesos)
print("[comp] --- desviacion respecto al centroide del corte del miembro")
CADENAS = {
    "brazo": ["upper_arm", "forearm", "hand"],
    "pierna": ["thigh", "shin", "foot"],
}
for lado in ("L", "R"):
    for nom, cad in CADENAS.items():
        for i, h in enumerate(cad):
            cab, col = H[h + "." + lado]
            d_sale = norm(col - cab)
            if i > 0:
                pc, pk = H[cad[i - 1] + "." + lado]
                d_entra = norm(pk - pc)
                n = norm(d_entra + d_sale)
            else:
                n = d_sale
            for etq, nn in (("bisectriz", n), ("horizontal", np.array([0.0, 0.0, 1.0]))):
                c = centro_corte(cab, nn)
                if c is None:
                    print("[comp] %-14s corte %-10s: la marca no cae dentro de ningun contorno" % (h + "." + lado, etq))
                    continue
                dv = cab - c["c"]
                lo, hi = c["caja"]
                print("[comp] %-14s corte %-10s: centroide (%+.4f,%+.4f,%.4f) area %.4f  desviacion %.1f mm (dx %+.1f dy %+.1f dz %+.1f)%s" % (
                    h + "." + lado, etq, c["c"][0], c["c"][1], c["c"][2], c["area"], 1000 * np.linalg.norm(dv), 1000 * dv[0], 1000 * dv[1], 1000 * dv[2],
                    "  [contorno unido al tronco]" if c["area"] > 0.05 else ""))

# ---- Tronco: continuidad, x = 0, y respecto al centro del tronco (rayos en Y por x = 0)
print("[comp] --- cadena del tronco")
tronco = ["hips", "spine", "chest", "neck", "head"]
for a, b in zip(tronco[:-1], tronco[1:]):
    salto = np.linalg.norm(H[a][1] - H[b][0])
    print("[comp] %s.cola -> %s.cabeza: salto %.4f m %s" % (a, b, salto, "OK" if salto < 1e-6 else "DISCONTINUA"))
for h in tronco:
    for etq, p in ((h + ".cabeza", H[h][0]),) + (((h + ".cola", H[h][1]),) if h == "head" else ()):
        hits = []
        o = Vector((0.0, -1.0, p[2])); d = Vector((0, 1, 0))
        for _ in range(30):
            loc = D.bvh.ray_cast(o, d)[0]
            if loc is None:
                break
            hits.append(loc.y); o = loc + d * 1e-5
        hx = []
        o = Vector((-1.0, p[1], p[2])); d = Vector((1, 0, 0))
        for _ in range(30):
            loc = D.bvh.ray_cast(o, d)[0]
            if loc is None:
                break
            hx.append(loc.x); o = loc + d * 1e-5
        if hits:
            medio = (hits[0] + hits[-1]) / 2
            print("[comp] %-13s x=%+.4f y=%+.4f z=%.4f | en x=0: pecho y=%+.3f espalda y=%+.3f centro y=%+.3f -> desviacion %+.1f mm | ancho en esa y: x=%+.3f..%+.3f" % (
                etq, p[0], p[1], p[2], hits[0], hits[-1], medio, 1000 * (p[1] - medio), hx[0] if hx else float("nan"), hx[-1] if hx else float("nan")))
        else:
            print("[comp] %-13s x=%+.4f y=%+.4f z=%.4f | sin malla a esa altura en x=0" % (etq, p[0], p[1], p[2]))

# ---- Simetría de las marcas
print("[comp] --- simetria de las marcas (L frente a R espejado)")
peor = 0.0
for k in H:
    if k.endswith(".L"):
        r = k[:-2] + ".R"
        for i, que in ((0, "cabeza"), (1, "cola")):
            a = H[k][i]; b = H[r][i] * (-1, 1, 1)
            peor = max(peor, np.linalg.norm(a - b))
print("[comp] mayor diferencia L/R: %.4f m" % peor)
print("[comp] root: cabeza %s cola %s %s" % (H["root"][0], H["root"][1], "OK" if np.allclose(H["root"][0], 0) and np.allclose(H["root"][1], (0, 0, 0.15)) else "TOCADO"))

# ---- Medidas de conjunto
print("[comp] --- medidas")


def ang_vertical(v):
    v = norm(v)
    return math.degrees(math.acos(-v[2]))


for lado in ("L", "R"):
    s = H["upper_arm." + lado][0]; e = H["forearm." + lado][0]; w = H["hand." + lado][0]; n = H["hand." + lado][1]
    ua = e - s; fa = w - e; todo = w - s
    print("[comp] brazo %s: hombro-codo %.3f m, codo-muneca %.3f m, muneca-nudillos %.3f m; brazo respecto a la vertical: de frente %.1f grados (hacia fuera), de perfil %.1f grados (+ = hacia delante); antebrazo: frente %.1f, perfil %.1f; hombro-muneca: frente %.1f, perfil %.1f; flexion del codo %.1f grados" % (
        lado, np.linalg.norm(ua), np.linalg.norm(fa), np.linalg.norm(n - w),
        math.degrees(math.atan2(abs(ua[0]), -ua[2])), math.degrees(math.atan2(-ua[1], -ua[2])),
        math.degrees(math.atan2(abs(fa[0]), -fa[2])), math.degrees(math.atan2(-fa[1], -fa[2])),
        math.degrees(math.atan2(abs(todo[0]), -todo[2])), math.degrees(math.atan2(-todo[1], -todo[2])),
        math.degrees(math.acos(np.clip(norm(ua) @ norm(fa), -1, 1)))))
    c = H["thigh." + lado][0]; r = H["shin." + lado][0]; t = H["foot." + lado][0]; b = H["foot." + lado][1]; p = H["toe." + lado][1]
    th = r - c; sh = t - r; pierna = t - c; pie = p - t
    print("[comp] pierna %s: cadera-rodilla %.3f m, rodilla-tobillo %.3f m; muslo respecto a la vertical: frente %.1f grados (abertura), perfil %.1f (+ = delante); espinilla: frente %.1f, perfil %.1f; cadera-tobillo: frente %.1f, perfil %.1f; flexion de rodilla %.1f; pie: tobillo->puntera apunta %.1f grados hacia fuera respecto a -Y, largo en planta %.3f m; dedos (base->puntera) %.1f grados" % (
        lado, np.linalg.norm(th), np.linalg.norm(sh),
        math.degrees(math.atan2(abs(th[0]), -th[2])), math.degrees(math.atan2(-th[1], -th[2])),
        math.degrees(math.atan2(abs(sh[0]), -sh[2])), math.degrees(math.atan2(-sh[1], -sh[2])),
        math.degrees(math.atan2(abs(pierna[0]), -pierna[2])), math.degrees(math.atan2(-pierna[1], -pierna[2])),
        math.degrees(math.acos(np.clip(norm(th) @ norm(sh), -1, 1))),
        math.degrees(math.atan2(abs(pie[0]), -pie[1])), np.linalg.norm(pie[:2]),
        math.degrees(math.atan2(abs((p - b)[0]), -(p - b)[1]))))
print("[comp] anchura entre hombros %.4f m; entre caderas %.4f m; entre rodillas %.4f; entre tobillos %.4f" % (
    H["upper_arm.L"][0][0] - H["upper_arm.R"][0][0], H["thigh.L"][0][0] - H["thigh.R"][0][0],
    H["shin.L"][0][0] - H["shin.R"][0][0], H["foot.L"][0][0] - H["foot.R"][0][0]))
print("[comp] mano derecha: muneca %s nudillos (cola de hand.R) %s" % (np.round(H["hand.R"][0], 4), np.round(H["hand.R"][1], 4)))
for k, v in EXTRAS.items():
    print("[comp] extra %s = %s" % (k, np.round(v, 4)))
print("[comp] alturas: hips %.3f spine %.3f chest %.3f neck %.3f head %.3f coronilla %.3f; malla hasta z=%.4f" % (
    H["hips"][0][2], H["spine"][0][2], H["chest"][0][2], H["neck"][0][2], H["head"][0][2], H["head"][1][2], V[:, 2].max()))
