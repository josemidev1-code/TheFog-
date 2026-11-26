"""Deja el original de Fred a escala y hace una copia intermedia para trabajar deprisa.

  blender -b --factory-startup -P fred_base.py -- <Fred_original.blend> <carpeta_salida> [triangulos_media]

Salen:
  Fred_ref.blend    el original entero (4,9 M de triángulos), a 1,74 m, pies en z = 0, centrado en x, mirando a -Y.
                    Objeto «Fred_original». Texturas empaquetadas.
  Fred_media.blend  lo mismo reducido (colapso, mismas UV y material). Objeto «Fred_media».
"""
import os
import sys
import time

import bpy
import numpy as np
from mathutils import Matrix

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = os.path.abspath(argv[0]), os.path.abspath(argv[1])
media_tris = int(argv[2]) if len(argv) > 2 else 250000
ALTO = 1.74
os.makedirs(out, exist_ok=True)

bpy.ops.wm.open_mainfile(filepath=src)
obj = next(o for o in bpy.data.objects if o.type == "MESH")
for o in list(bpy.data.objects):
    if o is not obj:
        bpy.data.objects.remove(o, do_unlink=True)
obj.name = "Fred_original"; obj.data.name = "Fred_original"
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def caja(o):
    n = len(o.data.vertices)
    co = np.empty(n * 3, dtype=np.float32); o.data.vertices.foreach_get("co", co); co = co.reshape(n, 3)
    return co.min(0), co.max(0)


lo, hi = caja(obj)
s = ALTO / float(hi[2] - lo[2])
cx = float(lo[0] + hi[0]) * 0.5
obj.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation((-cx, 0.0, -float(lo[2]))))
obj.data.update()
lo, hi = caja(obj)
print("[base] escala %.4f; caja min=(%.3f, %.3f, %.3f) max=(%.3f, %.3f, %.3f)" % (s, lo[0], lo[1], lo[2], hi[0], hi[1], hi[2]))

for m in bpy.data.materials:
    m.name = "Fred_original"
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "Fred_ref.blend"))
print("[base] guardado Fred_ref.blend")

t0 = time.time()
tris = len(obj.data.polygons)
mod = obj.modifiers.new("Reducir", "DECIMATE")
mod.decimate_type = "COLLAPSE"
mod.ratio = media_tris / float(tris)
mod.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=mod.name)
obj.name = "Fred_media"; obj.data.name = "Fred_media"
print("[base] media: %d -> %d triangulos en %.0f s" % (tris, len(obj.data.polygons), time.time() - t0))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "Fred_media.blend"))
print("[base] guardado Fred_media.blend")
