"""Aletas y picos de la malla ligera: aristas donde las dos caras se pliegan una contra otra (láminas finas).

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P aletas.py

Una arista con más de 120 grados entre las normales de sus dos caras es un canto muy vivo; con más de 150, una
lámina doblada sobre sí misma (una aleta: se ve como una esquirla oscura que sobresale). Las cuenta por zonas,
da su longitud y dónde están las peores, y mide lo que sobresale cada vértice de aleta respecto a sus vecinos.
No guarda nada.
"""
import bpy
import numpy as np


def p(*a):
    print("[aletas]", *a, flush=True)


me = bpy.data.objects["Fred"].data
nv, nf, ne = len(me.vertices), len(me.polygons), len(me.edges)
co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3).astype(np.float64)
tri = np.empty(nf * 3, dtype=np.int32); me.polygons.foreach_get("vertices", tri); tri = tri.reshape(nf, 3)
fn = np.cross(co[tri[:, 1]] - co[tri[:, 0]], co[tri[:, 2]] - co[tri[:, 0]])
area = np.linalg.norm(fn, axis=1) / 2
fn /= np.maximum(np.linalg.norm(fn, axis=1, keepdims=True), 1e-18)
caras = {}
for f in range(nf):
    for k in range(3):
        a, b = int(tri[f, k]), int(tri[f, (k + 1) % 3])
        caras.setdefault((min(a, b), max(a, b)), []).append(f)


def zona(c):
    x, y, z = c
    if z > 1.50:
        return "cabeza"
    if abs(x) > 0.33 and z < 0.89:
        return "mano"
    if z < 0.14:
        return "pie"
    if z < 0.80:
        return "pierna"
    if abs(x) > 0.22 and z < 1.38:
        return "brazo"
    return "tronco"


filas = []
for (a, b), fs in caras.items():
    if len(fs) != 2:
        continue
    ang = np.degrees(np.arccos(np.clip(fn[fs[0]].dot(fn[fs[1]]), -1, 1)))
    # ¿convexa o cóncava? el tercer vértice de la cara 2 respecto al plano de la cara 1
    otro = [v for v in tri[fs[1]] if v != a and v != b][0]
    convexa = (co[otro] - co[a]).dot(fn[fs[0]]) < 0
    filas.append((ang, np.linalg.norm(co[a] - co[b]), (co[a] + co[b]) / 2, convexa, min(area[fs[0]], area[fs[1]])))
ang = np.array([f[0] for f in filas]); largo = np.array([f[1] for f in filas]); cen = np.array([f[2] for f in filas])
conv = np.array([f[3] for f in filas]); amin = np.array([f[4] for f in filas])
zs = np.array([zona(c) for c in cen])
p("aristas: %d | mas de 60 grados: %d | mas de 120: %d | mas de 150: %d" % (len(ang), (ang > 60).sum(), (ang > 120).sum(), (ang > 150).sum()))
for z in ("cabeza", "mano", "brazo", "tronco", "pierna", "pie"):
    m = zs == z
    p("  %-7s aristas %5d | >120: %3d (convexas %3d, concavas %3d; longitud total %.0f mm) | >150: %3d (convexas %3d)" % (
        z, m.sum(), (m & (ang > 120)).sum(), (m & (ang > 120) & conv).sum(), (m & (ang > 120) & ~conv).sum(), 1000 * largo[m & (ang > 120)].sum(),
        (m & (ang > 150)).sum(), (m & (ang > 150) & conv).sum()))
orden = np.argsort(-ang)
p("las 25 mas plegadas (grados, convexa, longitud mm, centro, area menor de sus caras mm2):")
for i in orden[:25]:
    p("   %.0f  %s  %.1f mm  %s  %.1f mm2  %s" % (ang[i], "convexa" if conv[i] else "concava", 1000 * largo[i], np.round(cen[i], 3).tolist(), amin[i] * 1e6, zs[i]))
# en la cabeza, por encima de la frente: dónde se agrupan
m = (zs == "cabeza") & (ang > 120) & conv
if m.any():
    p("cabeza, aletas convexas (>120): z de %.3f a %.3f; x de %.3f a %.3f; y de %.3f a %.3f" % (
        cen[m][:, 2].min(), cen[m][:, 2].max(), cen[m][:, 0].min(), cen[m][:, 0].max(), cen[m][:, 1].min(), cen[m][:, 1].max()))
