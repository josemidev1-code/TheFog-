"""Revisión de la malla de juego de Fred: ¿ocupa el mismo sitio que el original?

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_desviacion.py -- <Fred_media.blend> <salida.json>

Solo lee. Mide la distancia entre la superficie de «Fred» (malla ligera) y la de «Fred_media» (250.000 triángulos)
en los dos sentidos:
  ligera -> media : puntos repartidos por la superficie de la ligera (vértices y puntos al azar según el área).
                    Dice cuánto se sale o se mete la ligera respecto al original.
  media -> ligera : los vértices de la media. Dice qué partes del original se han perdido (dedos, orejas, mechones).
Da media, percentil 99 y máxima, por zonas, y los sitios peores (separados entre sí al menos 3 cm).
"""
import json
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
MEDIA, SALIDA = argv[0], argv[1]
R = {}


def di(clave, valor):
    R[clave] = valor
    print("[rev] %s = %s" % (clave, valor), flush=True)


def zona(p):
    """Zona aproximada del cuerpo de un punto (cajas y distancia al eje del brazo)."""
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


ob = bpy.data.objects["Fred"]
bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table(); bm.verts.ensure_lookup_table()
bvh_l = BVHTree.FromBMesh(bm, epsilon=0.0)
vol_l = bm.calc_volume(signed=True)

with bpy.data.libraries.load(MEDIA, link=False) as (de, a):
    a.objects = [n for n in de.objects if n == "Fred_media"]
med = a.objects[0]
bmm = bmesh.new(); bmm.from_mesh(med.data); bmm.transform(med.matrix_world)
bmesh.ops.triangulate(bmm, faces=bmm.faces[:])
bmm.faces.ensure_lookup_table(); bmm.verts.ensure_lookup_table()
bvh_m = BVHTree.FromBMesh(bmm, epsilon=0.0)
vol_m = bmm.calc_volume(signed=True)
di("volumen_ligera_m3", round(vol_l, 5))
di("volumen_media_m3", round(vol_m, 5))
di("volumen_diferencia_pct", round(100.0 * (vol_l - vol_m) / vol_m, 3))
area_l = sum(f.calc_area() for f in bm.faces); area_m = sum(f.calc_area() for f in bmm.faces)
di("area_ligera_m2", round(area_l, 4)); di("area_media_m2", round(area_m, 4))


def dentro_de_media(p):
    """¿El punto está dentro del volumen del original? (paridad de cortes de un rayo)"""
    o = Vector(p); d = Vector((0.137, 0.731, 0.668)).normalized(); n = 0
    for _ in range(400):
        loc, nor, idx, dist = bvh_m.ray_cast(o, d)
        if loc is None:
            break
        n += 1; o = loc + d * 1e-6
    return n % 2 == 1


# ---- ligera -> media
rng = np.random.default_rng(7)
areas = np.array([f.calc_area() for f in bm.faces])
N = 60000
caras = rng.choice(len(areas), size=N, p=areas / areas.sum())
pts = [v.co.copy() for v in bm.verts]
for i in caras:
    f = bm.faces[int(i)]
    r1, r2 = rng.random(2)
    s = np.sqrt(r1)
    a, b, c = (v.co for v in f.verts)
    pts.append(a * (1 - s) + b * (s * (1 - r2)) + c * (s * r2))
dist = np.empty(len(pts)); signo = np.empty(len(pts))
for i, p in enumerate(pts):
    loc, nor, idx, d = bvh_m.find_nearest(p)
    dist[i] = d
P = np.array([p[:] for p in pts])


def resumen(d):
    return {"media_mm": round(float(d.mean()) * 1000, 3), "p95_mm": round(float(np.percentile(d, 95)) * 1000, 2), "p99_mm": round(float(np.percentile(d, 99)) * 1000, 2), "maxima_mm": round(float(d.max()) * 1000, 2), "puntos": int(len(d))}


def peores(P, d, n=12, sep=0.03):
    orden = np.argsort(-d); elegidos = []
    for i in orden:
        if all(np.linalg.norm(P[i] - P[j]) > sep for j in elegidos):
            elegidos.append(i)
        if len(elegidos) >= n:
            break
    return [(round(float(d[i]) * 1000, 2), tuple(round(float(v), 3) for v in P[i]), zona(P[i])) for i in elegidos]


di("ligera_a_media", resumen(dist))
di("ligera_a_media_peores(mm,sitio,zona)", peores(P, dist))
zs = np.array([zona(p) for p in P])
for z in sorted(set(zs)):
    di("ligera_a_media_" + z, resumen(dist[zs == z]))
# ¿Por dentro o por fuera? (solo en los puntos con más de 2 mm)
lejos = np.where(dist > 0.002)[0]
nd = sum(1 for i in lejos if dentro_de_media(P[i]))
di("ligera_a_media_puntos_a_mas_de_2mm", int(len(lejos)))
di("de_ellos_por_dentro_del_original", int(nd))
di("ligera_a_media_puntos_a_mas_de_5mm", int((dist > 0.005).sum()))

# ---- media -> ligera
Q = np.array([v.co[:] for v in bmm.verts])
dq = np.empty(len(Q))
for i, v in enumerate(bmm.verts):
    loc, nor, idx, d = bvh_l.find_nearest(v.co)
    dq[i] = d
di("media_a_ligera", resumen(dq))
di("media_a_ligera_peores(mm,sitio,zona)", peores(Q, dq, n=20))
zq = np.array([zona(p) for p in Q])
for z in sorted(set(zq)):
    di("media_a_ligera_" + z, resumen(dq[zq == z]))
di("media_a_ligera_vertices_a_mas_de_5mm", int((dq > 0.005).sum()))
di("media_a_ligera_vertices_a_mas_de_10mm", int((dq > 0.010).sum()))
# reparto por zonas de los vértices del original que quedan a más de 5 mm
lej = zq[dq > 0.005]
di("media_a_ligera_mas_de_5mm_por_zona", {z: int((lej == z).sum()) for z in sorted(set(lej))})
lej = zq[dq > 0.010]
di("media_a_ligera_mas_de_10mm_por_zona", {z: int((lej == z).sum()) for z in sorted(set(lej))})

with open(SALIDA, "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False, default=str)
print("[rev] hecho", flush=True)
