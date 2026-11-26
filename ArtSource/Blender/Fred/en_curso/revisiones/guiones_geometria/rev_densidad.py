"""Revisión de la malla de juego de Fred: reparto de triángulos y geometría para doblar en cada articulación.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_densidad.py -- <Fred_media.blend> <salida.json>

Solo lee. Mide sobre «Fred»:
  - Dónde cae de verdad cada articulación (centro del contorno del miembro a esa altura), frente a las posiciones
    aproximadas del encargo.
  - En una esfera de 9 cm alrededor de cada articulación: triángulos, superficie, triángulos por dm2 y longitud media
    de arista. Lo mismo en paños lisos (media manga, antebrazo, muslo, espinilla, espalda, pecho, faldón).
  - Anillos: en un tramo de 10 cm a lo largo del hueso centrado en la articulación, cuántos vértices hay y cuántos
    hacen falta para dar una vuelta al miembro (aristas que corta el plano de la articulación / 2). El cociente es el
    número de anillos de vértices que cruzan la articulación.
  - Triángulos largos y finos (arista mayor / altura sobre ella > 8) a menos de 10 cm de una articulación.
  - Altura exacta a la que se separan brazo y tronco (axila) y las dos piernas (entrepierna), con cortes cada
    milímetro, en la ligera y en «Fred_media».
"""
import json
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
MEDIA, SALIDA = argv[0], argv[1]
R = {}


def di(clave, valor):
    R[clave] = valor
    print("[rev] %s = %s" % (clave, valor), flush=True)


def leer(ob):
    me = ob.data
    me.calc_loop_triangles()
    n = len(me.vertices)
    co = np.empty(n * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(n, 3).astype(np.float64)
    mw = np.array(ob.matrix_world); co = co @ mw[:3, :3].T + mw[:3, 3]
    nt = len(me.loop_triangles)
    tri = np.empty(nt * 3, dtype=np.int32); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(nt, 3)
    return co, tri


def contornos(co, tri, valor):
    """Contornos del corte de la malla por el nivel 0 del campo escalar `valor` (uno por vértice).
    Devuelve una lista de (centro, perímetro, lados, puntos)."""
    s = valor[tri] > 0
    cruza = s.any(1) & ~s.all(1)
    nodos = {}; pts = []; pares = []
    for a, b, c in tri[cruza]:
        seg = []
        for i, j in ((a, b), (b, c), (c, a)):
            if (valor[i] > 0) != (valor[j] > 0):
                k = (i, j) if i < j else (j, i)
                if k not in nodos:
                    t = valor[i] / (valor[i] - valor[j])
                    nodos[k] = len(pts); pts.append(co[i] + t * (co[j] - co[i]))
                seg.append(nodos[k])
        if len(seg) == 2:
            pares.append(seg)
    if not pts:
        return []
    pts = np.array(pts)
    padre = list(range(len(pts)))

    def raiz(i):
        while padre[i] != i:
            padre[i] = padre[padre[i]]
            i = padre[i]
        return i

    for a, b in pares:
        ra, rb = raiz(a), raiz(b)
        if ra != rb:
            padre[ra] = rb
    grupos = {}
    for a, b in pares:
        grupos.setdefault(raiz(a), []).append((a, b))
    res = []
    for g in grupos.values():
        g = np.array(g)
        largo = np.linalg.norm(pts[g[:, 0]] - pts[g[:, 1]], axis=1)
        medio = (pts[g[:, 0]] + pts[g[:, 1]]) * 0.5
        centro = (medio * largo[:, None]).sum(0) / largo.sum()
        res.append((centro, float(largo.sum()), len(g), pts[np.unique(g)]))
    return res


co, tri = leer(bpy.data.objects["Fred"])
with bpy.data.libraries.load(MEDIA, link=False) as (de, a):
    a.objects = [n for n in de.objects if n == "Fred_media"]
com, trim = leer(a.objects[0])

# ---- alturas exactas de axila y entrepierna (cortes cada milímetro)
for nombre, (c_, t_) in (("ligera", (co, tri)), ("media", (com, trim))):
    ax = {"d": None, "i": None}
    for h in np.arange(1.200, 1.100, -0.001):
        cs = [c for c in contornos(c_, t_, c_[:, 2] - h) if c[1] > 0.10]
        for lado_, s in (("d", -1), ("i", 1)):
            if ax[lado_] is None and any(c[0][0] * s > 0.22 and c[1] < 0.75 for c in cs) and any(abs(c[0][0]) < 0.12 for c in cs):
                # hay un contorno de brazo suelto en ese lado
                ax[lado_] = round(float(h), 3)
        if ax["d"] and ax["i"]:
            break
    di(nombre + "_axila_altura_a_la_que_el_brazo_queda_suelto", ax)
    ent = None
    for h in np.arange(0.800, 0.700, -0.001):
        cs = [c for c in contornos(c_, t_, c_[:, 2] - h) if c[1] > 0.30 and abs(c[0][0]) < 0.25]
        if len(cs) == 2:
            ent = round(float(h), 3); break
    di(nombre + "_entrepierna_altura_a_la_que_las_piernas_quedan_sueltas", ent)

# ---- dónde caen las articulaciones: centro del contorno del miembro
APROX = {"hombro": (0.19, 0.0, 1.40), "codo": (0.31, 0.02, 1.13), "muneca": (0.40, -0.03, 0.89), "cadera": (0.09, 0.0, 0.92), "rodilla": (0.13, 0.0, 0.50), "tobillo": (0.17, 0.02, 0.09)}


def u(v):
    v = np.array(v, dtype=float); return v / np.linalg.norm(v)


ART = {}
for lado_, s in (("d", -1.0), ("i", 1.0)):
    P = {k: np.array([v[0] * s, v[1], v[2]]) for k, v in APROX.items()}
    # dos pasadas: eje del miembro con las posiciones aproximadas, centro del contorno perpendicular, y otra vez
    for _ in range(2):
        ejes = {"codo": u(u(P["codo"] - P["hombro"]) + u(P["muneca"] - P["codo"])), "muneca": u(P["muneca"] - P["codo"]),
                "rodilla": u(u(P["rodilla"] - P["cadera"]) + u(P["tobillo"] - P["rodilla"])), "tobillo": u(P["tobillo"] - P["rodilla"])}
        for k, eje in ejes.items():
            campo = (co - P[k]) @ eje
            cs = contornos(co, tri, campo)
            cs = [c for c in cs if np.linalg.norm(c[0] - P[k]) < 0.10]
            if cs:
                c = min(cs, key=lambda c: np.linalg.norm(c[0] - P[k]))
                P[k] = c[0]
                R.setdefault("contorno_en_articulacion", {})[k + "_" + lado_] = {"centro": [round(float(v), 3) for v in c[0]], "perimetro_mm": round(c[1] * 1000), "lados": c[2]}
    ART[lado_] = P
    for k in APROX:
        ap = np.array([APROX[k][0] * s, APROX[k][1], APROX[k][2]])
        di("articulacion_%s_%s" % (k, lado_), {"aprox": [round(float(v), 3) for v in ap], "medida": [round(float(v), 3) for v in P[k]], "diferencia_mm": round(float(np.linalg.norm(P[k] - ap)) * 1000, 1)})
di("contorno_en_articulacion", R["contorno_en_articulacion"])
# hombro y cadera: ¿está el punto aproximado dentro de la malla? distancia a la superficie
from mathutils.bvhtree import BVHTree
bvh = BVHTree.FromPolygons([tuple(v) for v in co], [tuple(int(i) for i in t) for t in tri])
for lado_, s in (("d", -1.0), ("i", 1.0)):
    for k in ("hombro", "cadera"):
        p = ART[lado_][k]
        loc, nor, idx, d = bvh.find_nearest(tuple(p))
        di("profundidad_%s_%s_mm" % (k, lado_), round(d * 1000, 1))

# ---- medidas por esfera
p3 = co[tri]
cen = p3.mean(1)
area = 0.5 * np.linalg.norm(np.cross(p3[:, 1] - p3[:, 0], p3[:, 2] - p3[:, 0]), axis=1)
ar = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]); ar.sort(axis=1); ar = np.unique(ar, axis=0)
ar_medio = (co[ar[:, 0]] + co[ar[:, 1]]) * 0.5
ar_vec = co[ar[:, 1]] - co[ar[:, 0]]
ar_largo = np.linalg.norm(ar_vec, axis=1)
L = np.linalg.norm(p3 - np.roll(p3, -1, axis=1), axis=2)
aspecto = L.max(1) ** 2 / (2.0 * area)
di("triangulos_total", len(tri)); di("area_total_dm2", round(float(area.sum()) * 100, 1))
di("densidad_media_tri_por_dm2", round(float(len(tri) / (area.sum() * 100)), 2))
di("arista_media_global_mm", round(float(ar_largo.mean()) * 1000, 1))


def esfera(c, r):
    c = np.array(c)
    m = np.linalg.norm(cen - c, axis=1) < r
    e = np.linalg.norm(ar_medio - c, axis=1) < r
    v = np.linalg.norm(co - c, axis=1) < r
    a = float(area[m].sum()) * 100
    return {"triangulos": int(m.sum()), "vertices": int(v.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(float(m.sum() / a), 1) if a > 0 else None,
            "arista_media_mm": round(float(ar_largo[e].mean()) * 1000, 1) if e.any() else None, "arista_p90_mm": round(float(np.percentile(ar_largo[e], 90)) * 1000, 1) if e.any() else None}


def anillos(c, eje, radio, medio_tramo=0.05):
    """Vértices del miembro en el tramo y vértices por vuelta."""
    c = np.array(c); eje = u(eje)
    t = (co - c) @ eje
    rad = np.linalg.norm((co - c) - t[:, None] * eje[None], axis=1)
    v = (np.abs(t) <= medio_tramo) & (rad < radio)
    ta = t[ar]; ra = rad[ar]
    cortes = {}
    for d in (-0.04, -0.02, 0.0, 0.02, 0.04):
        m = ((ta[:, 0] - d) * (ta[:, 1] - d) < 0) & (ra.max(1) < radio)
        cortes[d] = int(m.sum())
    por_vuelta = cortes[0.0] / 2.0
    # separación media a lo largo del eje entre vértices vecinos (aristas del tramo)
    e = (np.abs(t[ar]).max(1) <= medio_tramo) & (ra.max(1) < radio)
    axial = np.abs(ar_vec[e] @ eje)
    return {"vertices_en_10_cm": int(v.sum()), "aristas_cortadas_por_planos(-4,-2,0,2,4 cm)": [cortes[d] for d in (-0.04, -0.02, 0.0, 0.02, 0.04)], "vertices_por_vuelta": round(por_vuelta, 1),
            "anillos_en_10_cm": round(float(v.sum() / por_vuelta), 1) if por_vuelta else None, "separacion_entre_anillos_mm": round(float(100.0 / (v.sum() / por_vuelta)), 1) if por_vuelta and v.sum() else None}


def finos(c, r=0.10):
    c = np.array(c)
    m = (np.linalg.norm(cen - c, axis=1) < r) & (aspecto > 8)
    return [(round(float(aspecto[i]), 1), tuple(round(float(v), 3) for v in cen[i]), round(float(L[i].max()) * 1000, 1), round(float(np.linalg.norm(cen[i] - c)) * 1000)) for i in np.where(m)[0]]


RADIO_MIEMBRO = {"hombro": 0.10, "codo": 0.085, "muneca": 0.07, "cadera": 0.13, "rodilla": 0.12, "tobillo": 0.11}
for lado_, s in (("d", -1.0), ("i", 1.0)):
    P = ART[lado_]
    ejes = {"hombro": u(P["codo"] - P["hombro"]), "codo": u(u(P["codo"] - P["hombro"]) + u(P["muneca"] - P["codo"])), "muneca": u(P["muneca"] - P["codo"]),
            "cadera": u(P["rodilla"] - P["cadera"]), "rodilla": u(u(P["rodilla"] - P["cadera"]) + u(P["tobillo"] - P["rodilla"])), "tobillo": u(P["tobillo"] - P["rodilla"])}
    di("angulo_brazo_%s_con_la_vertical_grados" % lado_, round(float(np.degrees(np.arccos(-u(P["muneca"] - P["hombro"])[2]))), 1))
    for k in ("hombro", "codo", "muneca", "cadera", "rodilla", "tobillo"):
        d = esfera(P[k], 0.09)
        d.update(anillos(P[k], ejes[k], RADIO_MIEMBRO[k]))
        d["finos_a_menos_de_10_cm(aspecto,centro,arista_mm,dist_mm)"] = finos(P[k])
        di("ART_%s_%s" % (k, lado_), d)
    for k, a, b, f in (("media_manga", "hombro", "codo", 0.5), ("antebrazo", "codo", "muneca", 0.5), ("muslo", "cadera", "rodilla", 0.6), ("espinilla", "rodilla", "tobillo", 0.5)):
        c = P[a] + f * (P[b] - P[a])
        d = esfera(c, 0.09)
        d.update(anillos(c, P[b] - P[a], RADIO_MIEMBRO[b]))
        di("LISO_%s_%s" % (k, lado_), d)
# cuello
for z in (1.46, 1.49, 1.52):
    cs = [c for c in contornos(co, tri, co[:, 2] - z)]
    di("corte_cuello_z_%.2f" % z, [(tuple(round(float(v), 3) for v in c[0]), round(c[1] * 1000), c[2]) for c in cs])
cu = np.array([0.0, 0.02, 1.49])
d = esfera(cu, 0.09); d.update(anillos(cu, (0, 0, 1), 0.10)); d["finos"] = finos(cu)
di("ART_cuello", d)
ent = np.array([0.0, 0.0, 0.76])
d = esfera(ent, 0.09); d["finos"] = finos(ent)
di("ART_entrepierna", d)
# paños del tronco: esfera centrada en el punto de la superficie más cercano
for k, q in (("espalda_alta", (0.0, 0.3, 1.30)), ("espalda_baja", (0.0, 0.3, 1.05)), ("pecho", (0.10, -0.3, 1.25)), ("faldon_d", (-0.12, -0.3, 1.00)), ("faldon_i", (0.12, -0.3, 1.00)), ("barriga", (0.0, -0.3, 1.05)),
             ("culo", (0.0, 0.3, 0.85)), ("costado_d", (-0.3, 0.0, 1.05)), ("coronilla", (0.0, 0.05, 1.9)), ("nuca", (0.0, 0.3, 1.62)), ("cara", (0.0, -0.3, 1.60)), ("oreja_d", (-0.3, 0.0, 1.62)),
             ("dorso_mano_d", (-0.6, 0.0, 0.82)), ("dorso_mano_i", (0.6, 0.0, 0.82)), ("puntera_d", (-0.17, -0.4, 0.05)), ("talon_d", (-0.17, 0.3, 0.05))):
    loc, nor, idx, dd = bvh.find_nearest(q)
    r = 0.05 if k in ("cara", "oreja_d", "dorso_mano_d", "dorso_mano_i", "coronilla", "nuca") else 0.09
    d = esfera(tuple(loc), r); d["centro"] = tuple(round(float(v), 3) for v in loc); d["radio"] = r
    di("LISO_" + k, d)

# ---- manos y cabeza enteras
m = cen[:, 2] > 1.50
di("cabeza(z>1.50)", {"triangulos": int(m.sum()), "area_dm2": round(float(area[m].sum()) * 100, 2), "tri_por_dm2": round(float(m.sum() / (area[m].sum() * 100)), 1)})
mc = m & (cen[:, 1] < -0.02) & (cen[:, 2] < 1.68)
di("cara(delante, 1.52<z<1.68)", {"triangulos": int(mc.sum()), "area_dm2": round(float(area[mc].sum()) * 100, 2), "tri_por_dm2": round(float(mc.sum() / (area[mc].sum() * 100)), 1)})
for lado_, s in (("d", -1.0), ("i", 1.0)):
    m = (cen[:, 0] * s > 0.30) & (cen[:, 2] < 0.885)
    di("mano_%s(z<0.885)" % lado_, {"triangulos": int(m.sum()), "area_dm2": round(float(area[m].sum()) * 100, 2), "tri_por_dm2": round(float(m.sum() / (area[m].sum() * 100)), 1)})
    m = (np.abs(cen[:, 0] - s * 0.17) < 0.12) & (cen[:, 2] < 0.10)
    di("pie_%s(z<0.10)" % lado_, {"triangulos": int(m.sum()), "area_dm2": round(float(area[m].sum()) * 100, 2), "tri_por_dm2": round(float(m.sum() / (area[m].sum() * 100)), 1)})
# todos los triángulos finos, con la articulación más cercana
todas = {}
for lado_ in ("d", "i"):
    for k, p in ART[lado_].items():
        todas[k + "_" + lado_] = p
todas["cuello"] = cu; todas["entrepierna"] = ent
lista = []
for i in np.where(aspecto > 8)[0]:
    k = min(todas, key=lambda k: np.linalg.norm(cen[i] - todas[k]))
    lista.append((round(float(aspecto[i]), 1), tuple(round(float(v), 3) for v in cen[i]), round(float(L[i].max()) * 1000, 1), k, round(float(np.linalg.norm(cen[i] - todas[k])) * 1000)))
di("finos_todos(aspecto,centro,arista_mm,articulacion_mas_cercana,dist_mm)", sorted(lista, reverse=True))

with open(SALIDA, "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False, default=str)
print("[rev] hecho", flush=True)
