"""Lista los huesos del esqueleto de partida (Fred_Rig.blend): cabeza y cola de cada uno en coordenadas del mundo.

  blender -b --factory-startup --disable-autoexec Fred_Rig.blend -P rev_huesos.py

Solo lee. Sirve para saber dónde caen las articulaciones que tendrá que doblar la malla.
"""
import bpy

for ob in bpy.data.objects:
    print("[rev] objeto", ob.name, ob.type, tuple(round(v, 4) for v in ob.location), tuple(round(v, 4) for v in ob.scale))
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mw = arm.matrix_world
for b in arm.data.bones:
    h = mw @ b.head_local; t = mw @ b.tail_local
    print("[rev] hueso %-14s padre %-12s cabeza (%.3f, %.3f, %.3f) cola (%.3f, %.3f, %.3f) largo %.3f deforma %s" % (
        b.name, b.parent.name if b.parent else "-", h.x, h.y, h.z, t.x, t.y, t.z, b.length, b.use_deform))
