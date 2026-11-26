"""Revisión de la malla de juego de Fred: las UV.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_uv.py -- <carpeta_salida>

Solo lee la malla; escribe en <carpeta_salida> uv.json y uv_islas.png (cada isla de un color, a 1024 px, con los
píxeles pisados dos veces en blanco).
Mide: islas (por continuidad de UV a través de las aristas), triángulos del revés o de área nula en UV, solapes
(rasterizando a 4096 px con muestreo en el centro del píxel y, aparte, cruce geométrico de aristas de borde), margen
mínimo entre islas y al borde (distancia exacta entre aristas de borde, en píxeles a 1024), estiramiento (valores
singulares de la transformación UV -> 3D de cada triángulo) y reparto de la textura por zonas del cuerpo.
"""
import json
import os
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = argv[0]
R = {}
TEX = 1024


def di(clave, valor):
    R[clave] = valor
    print("[rev] %s = %s" % (clave, valor), flush=True)


def zona(p):
    x, y, z = p
    s = 1.0 if x > 0 else -1.0
    lado = "i" if x > 0 else "d"
    if z > 1.50:
        return "cabeza"
    a = np.array([0.19 * s, 0.0, 1.40]); b = np.array([0.40 * s, -0.03, 0.89])
    ab = b - a
    t = float(np.dot(np.array(p) - a, ab) / np.dot(ab, ab))
    d = float(np.linalg.norm(np.array(p) - (a + np.clip(t, 0, 1.4) * ab)))
    if t > 0.97 and d < 0.11 and abs(x) > 0.30:
        return "mano_" + lado
    if 0.12 < t <= 0.97 and d < 0.085 and abs(x) > 0.17:
        return "brazo_" + lado
    if z < 0.10:
        return "pie_" + lado
    if z < 0.74:
        return "pierna_" + lado
    return "tronco"


ob = bpy.data.objects["Fred"]; me = ob.data
nf = len(me.polygons); nv = len(me.vertices)
co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3).astype(np.float64)
tri = np.empty(nf * 3, dtype=np.int32); me.polygons.foreach_get("vertices", tri); tri = tri.reshape(nf, 3)
uvl = me.uv_layers.active
di("mapa_uv_activo", uvl.name)
uv = np.empty(nf * 3 * 2, dtype=np.float32); uvl.data.foreach_get("uv", uv); uv = uv.reshape(nf, 3, 2).astype(np.float64)
di("uv_min", [round(float(v), 5) for v in uv.reshape(-1, 2).min(0)])
di("uv_max", [round(float(v), 5) for v in uv.reshape(-1, 2).max(0)])

# ---- vértices de UV (un vértice de malla con UV distinta en caras distintas se parte)
clave = {}
uvid = np.empty((nf, 3), dtype=np.int64)
for f in range(nf):
    for k in range(3):
        c = (int(tri[f, k]), round(float(uv[f, k, 0]), 6), round(float(uv[f, k, 1]), 6))
        uvid[f, k] = clave.setdefault(c, len(clave))
di("vertices_de_malla", nv)
di("vertices_de_uv(vertice+uv)", len(clave))

# ---- islas
padre = list(range(len(clave)))


def raiz(i):
    while padre[i] != i:
        padre[i] = padre[padre[i]]
        i = padre[i]
    return i


for f in range(nf):
    a, b, c = (raiz(int(x)) for x in uvid[f])
    padre[a] = c; padre[raiz(b)] = c
isla_de = np.array([raiz(int(uvid[f, 0])) for f in range(nf)])
ids = sorted(set(isla_de.tolist()), key=lambda i: -int((isla_de == i).sum()))
num = {i: k for k, i in enumerate(ids)}
isla = np.array([num[i] for i in isla_de])
NI = len(ids)
di("islas", NI)

# ---- áreas, del revés, nulas
e1 = uv[:, 1] - uv[:, 0]; e2 = uv[:, 2] - uv[:, 0]
auv = 0.5 * (e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0])
p = co[tri]
a3 = 0.5 * np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1)
signo_mayoritario = 1.0 if (auv > 0).sum() >= (auv < 0).sum() else -1.0
di("triangulos_uv_del_reves", int((auv * signo_mayoritario < 0).sum()))
di("triangulos_uv_area_nula(<0.01 px2)", int((np.abs(auv) * TEX * TEX < 0.01).sum()))
di("triangulos_uv_area_menor_0.5_px2", int((np.abs(auv) * TEX * TEX < 0.5).sum()))
di("ocupacion", round(float(np.abs(auv).sum()), 4))

# ---- estiramiento: valores singulares de la transformación UV -> 3D
# Base ortonormal del triángulo en 3D
u1 = p[:, 1] - p[:, 0]; u2 = p[:, 2] - p[:, 0]
ex = u1 / np.linalg.norm(u1, axis=1)[:, None]
nn = np.cross(u1, u2); nn /= np.linalg.norm(nn, axis=1)[:, None]
ey = np.cross(nn, ex)
P1 = np.stack([(u1 * ex).sum(1), (u1 * ey).sum(1)], axis=1)
P2 = np.stack([(u2 * ex).sum(1), (u2 * ey).sum(1)], axis=1)
sv1 = np.zeros(nf); sv2 = np.zeros(nf)
for f in range(nf):
    U = np.array([[e1[f, 0], e2[f, 0]], [e1[f, 1], e2[f, 1]]])
    X = np.array([[P1[f, 0], P2[f, 0]], [P1[f, 1], P2[f, 1]]])
    if abs(np.linalg.det(U)) < 1e-14:
        sv1[f] = sv2[f] = np.nan; continue
    J = X @ np.linalg.inv(U)        # metros por unidad de UV
    s = np.linalg.svd(J, compute_uv=False)
    sv1[f], sv2[f] = s[0], s[1]
anis = sv1 / sv2                                  # 1 = sin deformar el ángulo
dens = TEX / 100.0 / np.sqrt(sv1 * sv2)           # px por cm (media geométrica)
dens_min = TEX / 100.0 / sv1                      # px por cm en la dirección más estirada
ok = np.isfinite(anis)


def pond(v, w, q):
    o = np.argsort(v); cw = np.cumsum(w[o]); return float(v[o][np.searchsorted(cw, q * cw[-1])])


di("anisotropia_media_ponderada", round(float((anis[ok] * a3[ok]).sum() / a3[ok].sum()), 3))
di("anisotropia_p95", round(pond(anis[ok], a3[ok], 0.95), 3))
di("anisotropia_p99", round(pond(anis[ok], a3[ok], 0.99), 3))
di("anisotropia_max", round(float(np.nanmax(anis)), 2))
di("triangulos_anisotropia_mayor_de_2", int((anis > 2).sum()))
di("triangulos_anisotropia_mayor_de_3", int((anis > 3).sum()))
cen = p.mean(1)
peor = np.argsort(-np.nan_to_num(anis))[:15]
di("peores_estiramientos(anis,centro,isla,area_cm2)", [(round(float(anis[i]), 1), tuple(round(float(v), 3) for v in cen[i]), int(isla[i]), round(float(a3[i]) * 1e4, 2)) for i in peor])
di("densidad_media_px_por_cm", round(float(TEX / 100.0 * np.sqrt(np.abs(auv).sum() / a3.sum())), 3))

# ---- por isla
zc = np.array([zona(c) for c in cen])
detalle = []
for k in range(NI):
    m = isla == k
    zs, cu = np.unique(zc[m], return_counts=True)
    d = TEX / 100.0 * np.sqrt(np.abs(auv[m]).sum() / a3[m].sum())
    mm = m & ok
    detalle.append({"isla": k, "triangulos": int(m.sum()), "zona": str(zs[np.argmax(cu)]), "area_3d_dm2": round(float(a3[m].sum()) * 100, 2), "area_uv_pct": round(float(np.abs(auv[m]).sum()) * 100, 2),
                    "px_por_cm": round(float(d), 2), "px_por_cm_p5": round(pond(dens[mm], a3[mm], 0.05), 2), "px_por_cm_p95": round(pond(dens[mm], a3[mm], 0.95), 2),
                    "anis_media": round(float((anis[mm] * a3[mm]).sum() / a3[mm].sum()), 2), "anis_p95": round(pond(anis[mm], a3[mm], 0.95), 2), "anis_max": round(float(anis[mm].max()), 1),
                    "centro_3d": tuple(round(float(v), 2) for v in cen[m].mean(0))})
for d in detalle:
    print("[rev] isla %s" % d, flush=True)
R["islas_detalle"] = detalle

# ---- reparto por zonas del cuerpo
rep = {}
for z in sorted(set(zc)):
    m = zc == z
    rep[z] = {"triangulos": int(m.sum()), "superficie_pct": round(float(a3[m].sum() / a3.sum()) * 100, 2), "textura_pct_de_lo_ocupado": round(float(np.abs(auv[m]).sum() / np.abs(auv).sum()) * 100, 2),
              "textura_pct_del_cuadro": round(float(np.abs(auv[m]).sum()) * 100, 2), "px_por_cm": round(float(TEX / 100.0 * np.sqrt(np.abs(auv[m]).sum() / a3[m].sum())), 2)}
    print("[rev] zona %s %s" % (z, rep[z]), flush=True)
R["reparto_por_zona"] = rep
# la cara (sin pelo ni nuca): delante y por debajo de la frente
m = (cen[:, 2] > 1.52) & (cen[:, 2] < 1.68) & (cen[:, 1] < -0.02)
di("cara_px_por_cm", round(float(TEX / 100.0 * np.sqrt(np.abs(auv[m]).sum() / a3[m].sum())), 2))
di("cara_triangulos", int(m.sum()))

# ---- solapes por rasterizado a 4096 (centro del píxel)
N = 4096
cuenta = np.zeros((N, N), dtype=np.uint8)
mapa = np.full((N, N), -1, dtype=np.int16)
pisado_entre_islas = 0
choque = {}
for f in range(nf):
    t = uv[f] * N
    x0 = max(int(np.floor(t[:, 0].min())), 0); x1 = min(int(np.ceil(t[:, 0].max())), N - 1)
    y0 = max(int(np.floor(t[:, 1].min())), 0); y1 = min(int(np.ceil(t[:, 1].max())), N - 1)
    if x1 < x0 or y1 < y0:
        continue
    xs = np.arange(x0, x1 + 1) + 0.5; ys = np.arange(y0, y1 + 1) + 0.5
    X, Y = np.meshgrid(xs, ys)
    d = (t[1, 1] - t[2, 1]) * (t[0, 0] - t[2, 0]) + (t[2, 0] - t[1, 0]) * (t[0, 1] - t[2, 1])
    if abs(d) < 1e-12:
        continue
    l1 = ((t[1, 1] - t[2, 1]) * (X - t[2, 0]) + (t[2, 0] - t[1, 0]) * (Y - t[2, 1])) / d
    l2 = ((t[2, 1] - t[0, 1]) * (X - t[2, 0]) + (t[0, 0] - t[2, 0]) * (Y - t[2, 1])) / d
    l3 = 1 - l1 - l2
    dentro = (l1 > 1e-9) & (l2 > 1e-9) & (l3 > 1e-9)
    sub_c = cuenta[y0:y1 + 1, x0:x1 + 1]; sub_m = mapa[y0:y1 + 1, x0:x1 + 1]
    ya = dentro & (sub_c > 0)
    if ya.any():
        otras = sub_m[ya]
        for o in np.unique(otras):
            choque[(int(o), int(isla[f]))] = choque.get((int(o), int(isla[f])), 0) + int((otras == o).sum())
    sub_c[dentro] += 1
    sub_m[dentro] = isla[f]
di("solape_px_a_4096", int((cuenta > 1).sum()))
di("solape_px_equivalente_a_1024", round(float((cuenta > 1).sum()) / 16.0, 1))
di("solape_por_pares_de_islas(px a 4096)", {str(k): v for k, v in choque.items()})
di("pixeles_cubiertos_a_4096_pct", round(float((cuenta > 0).mean()) * 100, 2))

# ---- aristas de borde de cada isla y margen exacto
bordes = {}
for f in range(nf):
    for k in range(3):
        a, b = int(uvid[f, k]), int(uvid[f, (k + 1) % 3])
        key = (a, b) if a < b else (b, a)
        bordes.setdefault(key, []).append((f, k))
seg = []; seg_isla = []
for key, lst in bordes.items():
    if len(lst) == 1:
        f, k = lst[0]
        seg.append((uv[f, k], uv[f, (k + 1) % 3])); seg_isla.append(isla[f])
seg = np.array(seg) * TEX; seg_isla = np.array(seg_isla)
di("aristas_de_borde_de_uv", len(seg))
di("largo_de_costuras_px_a_1024", round(float(np.linalg.norm(seg[:, 1] - seg[:, 0], axis=1).sum()), 0))


def dist_punto_segmentos(P, A, B):
    """Distancia de cada punto P (n,2) a cada segmento AB (m,2): matriz (n,m)."""
    AB = B - A
    L2 = (AB * AB).sum(1)
    t = ((P[:, None, :] - A[None]) * AB[None]).sum(2) / np.maximum(L2[None], 1e-18)
    t = np.clip(t, 0, 1)
    C = A[None] + t[:, :, None] * AB[None]
    return np.linalg.norm(P[:, None, :] - C, axis=2)


minimos = {}
global_min = (1e9, None)
for i in range(NI):
    mi = seg_isla == i
    Pi = np.concatenate([seg[mi, 0], seg[mi, 1]])
    mejor = (1e9, None, None)
    for j in range(NI):
        if j == i:
            continue
        mj = seg_isla == j
        D = dist_punto_segmentos(Pi, seg[mj, 0], seg[mj, 1])
        d = float(D.min())
        if d < mejor[0]:
            k = np.unravel_index(np.argmin(D), D.shape)
            mejor = (d, j, tuple(round(float(v), 1) for v in Pi[k[0]]))
    minimos[i] = mejor
orden = sorted(minimos.items(), key=lambda kv: kv[1][0])
di("margen_minimo_entre_islas_px", round(orden[0][1][0], 2))
di("margenes_por_isla(isla,px,con_isla,en_px)", [(i, round(m[0], 2), m[1], m[2]) for i, m in orden])
todo = np.concatenate([seg[:, 0], seg[:, 1]])
di("distancia_minima_al_borde_px", round(float(min(todo.min(), (TEX - todo).min())), 2))
# la misma isla consigo misma: puntos de borde frente a segmentos de borde no contiguos (a más de 40 px de costura)
propio = []
for i in range(NI):
    mi = np.where(seg_isla == i)[0]
    A = seg[mi, 0]; B = seg[mi, 1]
    M = (A + B) * 0.5
    D = dist_punto_segmentos(M, A, B)
    # se descartan los segmentos cercanos a lo largo del contorno: los que estén a menos de 3 veces la distancia en línea recta... aproximación: separación euclídea de los puntos medios > 30 px
    lejos = np.linalg.norm(M[:, None] - M[None], axis=2) > 30.0
    # un estrechamiento real: dos tramos de borde lejanos a lo largo del borde pero muy cerca en línea recta no se puede distinguir aquí; se da el mínimo de D entre tramos cuya separación es > 30 px → siempre > 0; sirve solo de orientación
    propio.append((i, round(float(np.where(lejos, D, 1e9).min()), 1)))
R["nota_propio"] = "sin uso"

# ---- cruces de aristas de borde entre islas distintas (solape geométrico)
def cruzan(a1, a2, b1, b2):
    def o(p, q, r):
        return (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
    d1 = o(b1, b2, a1); d2 = o(b1, b2, a2); d3 = o(a1, a2, b1); d4 = o(a1, a2, b2)
    return (d1 * d2 < 0) and (d3 * d4 < 0)


n_cruces = 0
celda = 16.0
rej = {}
for s in range(len(seg)):
    a, b = seg[s]
    for cx in range(int(min(a[0], b[0]) // celda), int(max(a[0], b[0]) // celda) + 1):
        for cy in range(int(min(a[1], b[1]) // celda), int(max(a[1], b[1]) // celda) + 1):
            rej.setdefault((cx, cy), []).append(s)
vistos = set()
for lst in rej.values():
    for i in range(len(lst)):
        for j in range(i + 1, len(lst)):
            s, t = lst[i], lst[j]
            if (s, t) in vistos:
                continue
            vistos.add((s, t))
            if np.abs(seg[s][:, None, :] - seg[t][None, :, :]).sum(2).min() < 1e-6:
                continue        # comparten extremo
            if cruzan(seg[s, 0], seg[s, 1], seg[t, 0], seg[t, 1]):
                n_cruces += 1
di("cruces_de_aristas_de_borde_de_uv", n_cruces)

# ---- costuras: ¿coinciden con las aristas marcadas? y vértices que acabarán partidos en el motor
me_normales = np.empty(nf * 3 * 3, dtype=np.float32)
try:
    me.corner_normals.foreach_get("vector", me_normales)
    me_normales = me_normales.reshape(nf, 3, 3)
    comb = set()
    for f in range(nf):
        for k in range(3):
            comb.add((int(uvid[f, k]), round(float(me_normales[f, k, 0]), 3), round(float(me_normales[f, k, 1]), 3), round(float(me_normales[f, k, 2]), 3)))
    di("vertices_en_el_motor(vertice+uv+normal)", len(comb))
    comb = set()
    for f in range(nf):
        for k in range(3):
            comb.add((int(tri[f, k]), round(float(me_normales[f, k, 0]), 3), round(float(me_normales[f, k, 1]), 3), round(float(me_normales[f, k, 2]), 3)))
    di("vertices_partidos_solo_por_normal", len(comb))
except Exception as ex:
    di("normales_de_esquina", "no disponible: %s" % ex)

# ---- imagen de las islas a 1024
img = np.zeros((TEX, TEX, 4), dtype=np.float32); img[:, :, 3] = 1.0; img[:, :, :3] = 0.08
rng = np.random.default_rng(3)
colores = rng.uniform(0.25, 0.95, size=(NI, 3))
m4 = mapa.reshape(TEX, 4, TEX, 4)
for k in range(NI):
    cub = (m4 == k).any(axis=(1, 3))
    img[cub, :3] = colores[k]
pis = (cuenta > 1).reshape(TEX, 4, TEX, 4).any(axis=(1, 3))
img[pis, :3] = 1.0
im = bpy.data.images.new("uv_islas", TEX, TEX, alpha=True)
im.pixels.foreach_set(img.ravel()); im.filepath_raw = os.path.join(OUT, "uv_islas.png"); im.file_format = "PNG"; im.save()

with open(os.path.join(OUT, "uv.json"), "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False, default=str)
print("[rev] hecho", flush=True)
