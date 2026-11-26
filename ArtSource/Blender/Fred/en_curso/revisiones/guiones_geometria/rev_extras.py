"""Revisión de la malla de juego de Fred: picos, láminas finas y acuerdo de las normales con el original.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_extras.py -- <Fred_media.blend>

Solo lee. Mide:
  - Picos: vértices cuyo abanico de caras suma menos de 180 grados (punta de cono muy aguda).
  - Normales frente al original: para el centro de cada cara, la normal de la superficie más cercana de «Fred_media».
    Caras que miran al revés (producto escalar < 0) o muy torcidas (< 0,5), y dónde.
  - Láminas finas: desde el centro de cada cara, un rayo hacia dentro; grosor = distancia a la pared de enfrente.
    Caras con menos de 3 mm y de 6 mm de grosor, por zonas (orejas, cuello de la camisa, faldón, puños, pelo).
  - Aristas vivas (las marcadas) y cuántas caen cerca de cada articulación.
"""
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

MEDIA = sys.argv[sys.argv.index("--") + 1]
ob = bpy.data.objects["Fred"]
bm = bmesh.new(); bm.from_mesh(ob.data); bm.normal_update()
bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table(); bm.edges.ensure_lookup_table()


def zona(p):
    x, y, z = p
    if z > 1.69:
        return "pelo de arriba"
    if z > 1.50:
        return "orejas/sienes" if abs(x) > 0.07 else ("cara" if y < 0.0 else "nuca")
    if abs(x) > 0.30 and z < 0.885:
        return "mano"
    if abs(x) > 0.30 and z < 0.95:
        return "puno de la manga"
    if z > 1.40:
        return "cuello de camisa y chaqueta"
    if z < 0.14:
        return "bota/bajo del pantalon"
    if 0.84 < z < 0.96 and abs(x) < 0.26:
        return "faldon de la chaqueta"
    if z >= 0.96 and abs(x) < 0.17 and y < -0.05:
        return "solapas/abertura de la chaqueta"
    return "otro"


# ---- picos
picos = []
for v in bm.verts:
    s = sum(l.calc_angle() for l in v.link_loops)
    if s < np.pi:
        picos.append((round(float(np.degrees(s))), tuple(round(c, 3) for c in v.co), zona(v.co)))
print("[rev] picos (suma de angulos < 180): %d" % len(picos))
for p in sorted(picos)[:25]:
    print("[rev]   pico %s" % (p,))
cuenta = {}
for p in picos:
    cuenta[p[2]] = cuenta.get(p[2], 0) + 1
print("[rev] picos por zona: %s" % cuenta)

# ---- normales frente al original
with bpy.data.libraries.load(MEDIA, link=False) as (de, a):
    a.objects = [n for n in de.objects if n == "Fred_media"]
med = a.objects[0]
bmm = bmesh.new(); bmm.from_mesh(med.data); bmm.transform(med.matrix_world); bmm.normal_update()
bvh_m = BVHTree.FromBMesh(bmm, epsilon=0.0)
dots = []
for f in bm.faces:
    loc, nor, idx, d = bvh_m.find_nearest(f.calc_center_median())
    dots.append(f.normal.dot(nor))
dots = np.array(dots)
areas = np.array([f.calc_area() for f in bm.faces])
print("[rev] normales frente al original: caras al reves (dot<0): %d (%.2f %% del area); torcidas mas de 60 grados (dot<0.5): %d (%.2f %% del area); mas de 30 grados (dot<0.866): %d (%.1f %% del area)" % (
    int((dots < 0).sum()), 100 * areas[dots < 0].sum() / areas.sum(), int((dots < 0.5).sum()), 100 * areas[dots < 0.5].sum() / areas.sum(), int((dots < 0.866).sum()), 100 * areas[dots < 0.866].sum() / areas.sum()))
for umbral, nombre in ((0.0, "al reves"), (0.5, "torcidas >60")):
    cuenta = {}
    for i in np.where(dots < umbral)[0]:
        z = zona(bm.faces[i].calc_center_median()); cuenta[z] = cuenta.get(z, 0) + 1
    print("[rev]   %s por zona: %s" % (nombre, cuenta))
mayores = [(round(float(areas[i]) * 1e4, 2), tuple(round(c, 3) for c in bm.faces[i].calc_center_median()), round(float(dots[i]), 2)) for i in np.where(dots < 0.5)[0]]
print("[rev]   las mayores torcidas (area cm2, centro, dot): %s" % sorted(mayores, reverse=True)[:12])

# ---- grosor
bvh = BVHTree.FromBMesh(bm, epsilon=0.0)
gros = np.full(len(bm.faces), np.inf)
for f in bm.faces:
    c = f.calc_center_median(); n = f.normal
    loc, nor, idx, d = bvh.ray_cast(c - n * 1e-4, -n)
    if loc is not None:
        gros[f.index] = d
for umbral in (0.003, 0.006, 0.010):
    m = gros < umbral
    cuenta = {}
    for i in np.where(m)[0]:
        z = zona(bm.faces[i].calc_center_median()); cuenta[z] = cuenta.get(z, 0) + 1
    print("[rev] grosor < %d mm: %d caras (%.1f %% del area): %s" % (round(umbral * 1000), int(m.sum()), 100 * areas[m].sum() / areas.sum(), cuenta))

# ---- aristas vivas
viv = [e for e in bm.edges if not e.smooth]
print("[rev] aristas vivas: %d" % len(viv))
cuenta = {}
for e in viv:
    z = zona((e.verts[0].co + e.verts[1].co) * 0.5); cuenta[z] = cuenta.get(z, 0) + 1
print("[rev] aristas vivas por zona: %s" % cuenta)
print("[rev] hecho")
