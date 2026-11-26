"""Revisión de la malla de juego de Fred: densidad por tramos de miembro (segunda medida, más limpia que por esferas).

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_densidad2.py -- <salida.json>

Solo lee. Separa primero cada miembro por conectividad (brazo = lo que queda unido a la muñeca al quitar las caras
que asoman por encima de z = 1,155; pierna = lo unido al tobillo por debajo de z = 0,75) y mide en tramos de 10 cm a
lo largo del hueso: triángulos, superficie, triángulos por dm2, arista media, vértices por vuelta (aristas cortadas
por el plano central / 2) y anillos (vértices del tramo / vértices por vuelta). Así se compara cada articulación con
el paño liso de su mismo miembro. Para la cadera (que no es un tubo suelto) mide parches de superficie: ingle,
costado y glúteo. Además localiza el estiramiento de las UV dentro de la isla de la cara.
"""
import json
import sys

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
SALIDA = argv[0]
R = {}


def di(clave, valor):
    R[clave] = valor
    print("[rev] %s = %s" % (clave, valor), flush=True)


ob = bpy.data.objects["Fred"]; me = ob.data
nv = len(me.vertices); nf = len(me.polygons)
co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3).astype(np.float64)
tri = np.empty(nf * 3, dtype=np.int32); me.polygons.foreach_get("vertices", tri); tri = tri.reshape(nf, 3)
p3 = co[tri]; cen = p3.mean(1)
area = 0.5 * np.linalg.norm(np.cross(p3[:, 1] - p3[:, 0], p3[:, 2] - p3[:, 0]), axis=1)


def trozos(caras_ok):
    padre = np.arange(nv)

    def raiz(i):
        while padre[i] != i:
            padre[i] = padre[padre[i]]
            i = padre[i]
        return i

    for a, b, c in tri[caras_ok]:
        ra, rb = raiz(a), raiz(b)
        if ra != rb:
            padre[ra] = rb
        rb, rc = raiz(b), raiz(c)
        if rc != rb:
            padre[rc] = rb
    return np.array([raiz(i) for i in range(nv)])


def cerca(p):
    return int(np.argmin(np.linalg.norm(co - np.array(p), axis=1)))


def u(v):
    v = np.array(v, dtype=float); return v / np.linalg.norm(v)


zt = co[:, 2][tri].max(1)
etq_b = trozos(zt < 1.155)
etq_p = trozos(zt < 0.75)
# articulaciones medidas (rev_densidad.py), lado izquierdo
J = {"hombro": (0.19, 0.0, 1.40), "codo": (0.302, 0.072, 1.123), "muneca": (0.402, 0.006, 0.883), "cadera": (0.09, 0.0, 0.92), "rodilla": (0.134, 0.036, 0.501), "tobillo": (0.16, 0.032, 0.089)}


def tramo(caras, c, eje, medio=0.05):
    """Medidas del tramo |t| <= medio de las caras dadas (máscara) a lo largo del eje por c."""
    c = np.array(c); eje = u(eje)
    t = (co - c) @ eje
    tc = (cen - c) @ eje
    m = caras & (np.abs(tc) <= medio)
    vs = np.unique(tri[m])
    vs = vs[np.abs(t[vs]) <= medio]
    # aristas de esas caras
    tm = tri[caras]
    ar = np.concatenate([tm[:, [0, 1]], tm[:, [1, 2]], tm[:, [2, 0]]]); ar.sort(axis=1); ar = np.unique(ar, axis=0)
    corta = (t[ar[:, 0]] * t[ar[:, 1]]) < 0
    # solo las cercanas al plano de este tramo (el mismo miembro puede cruzar el plano lejos: no, es un tubo)
    cerca_ = np.linalg.norm((co[ar[:, 0]] + co[ar[:, 1]]) * 0.5 - c, axis=1) < 0.25
    n_corta = int((corta & cerca_).sum())
    largo = np.linalg.norm(co[ar[:, 0]] - co[ar[:, 1]], axis=1)
    en = (np.abs(t[ar]).max(1) <= medio) | (corta & cerca_)
    en = (np.abs((t[ar[:, 0]] + t[ar[:, 1]]) * 0.5) <= medio) & cerca_
    # perímetro del corte
    per = 0.0
    for a, b, cc in tm[((t[tm] > 0).any(1)) & (~(t[tm] > 0).all(1))]:
        pts = []
        for i, j in ((a, b), (b, cc), (cc, a)):
            if (t[i] > 0) != (t[j] > 0):
                k = t[i] / (t[i] - t[j]); pts.append(co[i] + k * (co[j] - co[i]))
        if len(pts) == 2 and np.linalg.norm(pts[0] - c) < 0.25:
            per += float(np.linalg.norm(pts[0] - pts[1]))
    por_vuelta = n_corta / 2.0
    a = float(area[m].sum()) * 100
    return {"triangulos": int(m.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(m.sum() / a, 1) if a else None, "arista_media_mm": round(float(largo[en].mean()) * 1000, 1) if en.any() else None,
            "perimetro_mm": round(per * 1000), "vertices_por_vuelta": por_vuelta, "vertices_en_10_cm": int(len(vs)), "anillos_en_10_cm": round(len(vs) / por_vuelta, 1) if por_vuelta else None,
            "arista_alrededor_mm": round(per * 1000 / por_vuelta, 1) if por_vuelta else None}


for lado_, s in (("d", -1.0), ("i", 1.0)):
    P = {k: np.array([v[0] * s, v[1], v[2]]) for k, v in J.items()}
    brazo = (etq_b[tri] == etq_b[cerca(P["muneca"])]).all(1) & (zt < 1.155)
    pierna = (etq_p[tri] == etq_p[cerca(P["tobillo"])]).all(1) & (zt < 0.75)
    di("brazo_%s_triangulos(bajo la axila, con la mano)" % lado_, int(brazo.sum()))
    di("pierna_%s_triangulos(bajo la entrepierna, con el pie)" % lado_, int(pierna.sum()))
    e_br = u(P["codo"] - P["hombro"]); e_ab = u(P["muneca"] - P["codo"])
    e_mu = u(P["rodilla"] - P["cadera"]); e_es = u(P["tobillo"] - P["rodilla"])
    di("BRAZO_%s codo" % lado_, tramo(brazo, P["codo"], u(e_br + e_ab)))
    di("BRAZO_%s antebrazo_medio" % lado_, tramo(brazo, (P["codo"] + P["muneca"]) * 0.5, e_ab))
    di("BRAZO_%s muneca" % lado_, tramo(brazo, P["muneca"], e_ab))
    di("PIERNA_%s muslo_medio(z~0.66)" % lado_, tramo(pierna, P["cadera"] + 0.62 * (P["rodilla"] - P["cadera"]), e_mu))
    di("PIERNA_%s rodilla" % lado_, tramo(pierna, P["rodilla"], u(e_mu + e_es)))
    di("PIERNA_%s espinilla_media" % lado_, tramo(pierna, (P["rodilla"] + P["tobillo"]) * 0.5, e_es))
    di("PIERNA_%s tobillo(z 0.09)" % lado_, tramo(pierna, P["tobillo"] + np.array([0, 0, 0.03]), e_es))
    # la rodilla, por delante y por detrás (donde se estira y donde se pliega)
    c = P["rodilla"]
    tc = (cen - c) @ u(e_mu + e_es)
    for nombre, cond in (("delante", cen[:, 1] < c[1] - 0.04), ("detras", cen[:, 1] > c[1] + 0.04)):
        m = pierna & (np.abs(tc) <= 0.05) & cond
        a = float(area[m].sum()) * 100
        di("PIERNA_%s rodilla_%s" % (lado_, nombre), {"triangulos": int(m.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(m.sum() / a, 1) if a else None})
    # el codo, por fuera (punta del codo, y+) y por dentro (pliegue, y-)
    c = P["codo"]
    tc = (cen - c) @ u(e_br + e_ab)
    for nombre, cond in (("pliegue(delante)", cen[:, 1] < c[1] - 0.03), ("punta(detras)", cen[:, 1] > c[1] + 0.03)):
        m = brazo & (np.abs(tc) <= 0.05) & cond
        a = float(area[m].sum()) * 100
        di("BRAZO_%s codo_%s" % (lado_, nombre), {"triangulos": int(m.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(m.sum() / a, 1) if a else None})

# ---- cadera, hombro y otros parches de superficie
bvh = BVHTree.FromPolygons([tuple(v) for v in co], [tuple(int(i) for i in t) for t in tri])
ar = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]); ar.sort(axis=1); ar = np.unique(ar, axis=0)
ar_m = (co[ar[:, 0]] + co[ar[:, 1]]) * 0.5; ar_l = np.linalg.norm(co[ar[:, 0]] - co[ar[:, 1]], axis=1)


def parche(q, r, direccion=None):
    if direccion is not None:
        loc, nor, idx, d = bvh.ray_cast(q, direccion)
    else:
        loc, nor, idx, d = bvh.find_nearest(q)
    c = np.array(loc)
    m = np.linalg.norm(cen - c, axis=1) < r
    e = np.linalg.norm(ar_m - c, axis=1) < r
    a = float(area[m].sum()) * 100
    return {"centro": tuple(round(float(v), 3) for v in c), "triangulos": int(m.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(m.sum() / a, 1) if a else None, "arista_media_mm": round(float(ar_l[e].mean()) * 1000, 1) if e.any() else None}


for nombre, q, d in (("ingle_d (pantalon, bajo el faldon)", (-0.10, -0.5, 0.84), (0, 1, 0)), ("ingle_i", (0.10, -0.5, 0.84), (0, 1, 0)),
                     ("faldon_sobre_cadera_d (chaqueta, z 0.93)", (-0.12, -0.5, 0.93), (0, 1, 0)), ("costado_cadera_d (z 0.90)", (-0.5, 0.02, 0.90), None),
                     ("gluteo_d (z 0.84)", (-0.10, 0.5, 0.84), (0, -1, 0)), ("gluteo_i", (0.10, 0.5, 0.84), (0, -1, 0)), ("pliegue_gluteo_d (z 0.78)", (-0.10, 0.5, 0.78), (0, -1, 0)),
                     ("muslo_delante_d (z 0.65)", (-0.115, -0.5, 0.65), (0, 1, 0)), ("muslo_detras_d (z 0.65)", (-0.115, 0.5, 0.65), (0, -1, 0)),
                     ("hombro_d_arriba", (-0.19, 0.02, 1.8), (0, 0, -1)), ("hombro_d_delante", (-0.19, -0.5, 1.36), (0, 1, 0)), ("hombro_d_detras", (-0.19, 0.5, 1.36), (0, -1, 0)), ("hombro_d_fuera", (-0.6, 0.02, 1.34), (1, 0, 0)),
                     ("axila_d_delante (z 1.20)", (-0.205, -0.5, 1.20), (0, 1, 0)), ("axila_d_detras (z 1.20)", (-0.205, 0.5, 1.20), (0, -1, 0)),
                     ("espalda (z 1.20)", (0.0, 0.5, 1.20), (0, -1, 0)), ("pecho_d (z 1.25)", (-0.11, -0.5, 1.25), (0, 1, 0))):
    if q[0] == -0.5 and d is None:
        loc = bvh.ray_cast((-0.26, 0.02, 0.90), (1, 0, 0))[0]      # desde entre la mano y el cuerpo hacia dentro
        res = parche(tuple(loc), 0.07)
    else:
        res = parche(q, 0.07, d)
    di("PARCHE " + nombre, res)

# ---- reparto global
total = len(tri)
for nombre, m in (("cabeza (z>1.50)", cen[:, 2] > 1.50), ("manos (|x|>0.30, z<0.885)", (np.abs(cen[:, 0]) > 0.30) & (cen[:, 2] < 0.885)), ("pies (z<0.10)", cen[:, 2] < 0.10),
                  ("piernas (0.10<z<0.75)", (cen[:, 2] >= 0.10) & (cen[:, 2] < 0.75) & (np.abs(cen[:, 0]) < 0.30))):
    di("REPARTO " + nombre, {"triangulos": int(m.sum()), "pct_triangulos": round(100.0 * m.sum() / total, 1), "pct_superficie": round(100.0 * area[m].sum() / area.sum(), 1), "tri_por_dm2": round(m.sum() / (area[m].sum() * 100), 1)})

# ---- UV: estiramiento por partes dentro de la cabeza
uv = np.empty(nf * 3 * 2, dtype=np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(nf, 3, 2).astype(np.float64)
e1 = uv[:, 1] - uv[:, 0]; e2 = uv[:, 2] - uv[:, 0]
u1 = p3[:, 1] - p3[:, 0]; u2 = p3[:, 2] - p3[:, 0]
ex = u1 / np.linalg.norm(u1, axis=1)[:, None]
nn = np.cross(u1, u2); nn /= np.linalg.norm(nn, axis=1)[:, None]
ey = np.cross(nn, ex)
anis = np.full(nf, np.nan); dmin = np.full(nf, np.nan); dmed = np.full(nf, np.nan)
for f in range(nf):
    U = np.array([[e1[f, 0], e2[f, 0]], [e1[f, 1], e2[f, 1]]])
    if abs(np.linalg.det(U)) < 1e-14:
        continue
    X = np.array([[u1[f] @ ex[f], u2[f] @ ex[f]], [u1[f] @ ey[f], u2[f] @ ey[f]]])
    sv = np.linalg.svd(X @ np.linalg.inv(U), compute_uv=False)
    anis[f] = sv[0] / sv[1]; dmin[f] = 10.24 / sv[0]; dmed[f] = 10.24 / np.sqrt(sv[0] * sv[1])


def resumen_uv(m):
    m = m & np.isfinite(anis)
    w = area[m]
    o = np.argsort(anis[m]); cw = np.cumsum(w[o])
    return {"triangulos": int(m.sum()), "area_dm2": round(float(w.sum()) * 100, 2), "anis_media": round(float((anis[m] * w).sum() / w.sum()), 2), "anis_p95": round(float(anis[m][o][np.searchsorted(cw, 0.95 * cw[-1])]), 2),
            "pct_area_con_anis>1.5": round(100.0 * float(w[anis[m] > 1.5].sum() / w.sum()), 1), "pct_area_con_anis>2": round(100.0 * float(w[anis[m] > 2].sum() / w.sum()), 1),
            "px_por_cm_medio": round(float((dmed[m] * w).sum() / w.sum()), 2), "px_por_cm_en_la_peor_direccion_p5": round(float(np.percentile(dmin[m], 5)), 2)}


cab = cen[:, 2] > 1.50
di("UV rostro (y<-0.05, 1.52<z<1.69, |x|<0.075)", resumen_uv(cab & (cen[:, 1] < -0.05) & (cen[:, 2] > 1.52) & (cen[:, 2] < 1.69) & (np.abs(cen[:, 0]) < 0.075)))
di("UV orejas y sienes (|x|>0.075, z<1.69)", resumen_uv(cab & (np.abs(cen[:, 0]) >= 0.075) & (cen[:, 2] < 1.69)))
di("UV pelo de arriba (z>1.69)", resumen_uv(cab & (cen[:, 2] >= 1.69)))
di("UV nuca (y>0.05, z<1.69)", resumen_uv(cab & (cen[:, 1] > 0.05) & (cen[:, 2] < 1.69) & (np.abs(cen[:, 0]) < 0.075)))
di("UV cuello y barbilla (1.50<z<1.52)", resumen_uv((cen[:, 2] > 1.46) & (cen[:, 2] <= 1.52) & (np.abs(cen[:, 0]) < 0.08) & (cen[:, 1] < 0.02)))
for lado_, s in (("d", -1.0), ("i", 1.0)):
    di("UV mano_%s" % lado_, resumen_uv((cen[:, 0] * s > 0.30) & (cen[:, 2] < 0.885)))
di("UV todo", resumen_uv(np.ones(nf, dtype=bool)))

with open(SALIDA, "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False, default=str)
print("[rev] hecho", flush=True)
