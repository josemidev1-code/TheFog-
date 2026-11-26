"""Mide una acción evaluándola con Blender (no con la cinemática del guion): tobillos, punteras y cadera por fotograma.

  blender -b <archivo.blend> -P medir_andar.py -- [accion] [fotogramas]
"""
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
nombre = argv[0] if argv else "Fred_Andar"
n = int(argv[1]) if len(argv) > 1 else 32
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
if arm.animation_data is None:
    arm.animation_data_create()
arm.animation_data.action = bpy.data.actions[nombre]
sc = bpy.context.scene
print("[medir] %s: f | tobillo I (y, z) puntera I (y, z) | tobillo D (y, z) puntera D (y, z) | cadera (x, z)" % nombre)
for f in range(n + 1):
    sc.frame_set(f)
    bpy.context.view_layer.update()
    pb = arm.pose.bones
    ti, pi = pb["foot.L"].head, pb["toe.L"].tail
    td, pd = pb["foot.R"].head, pb["toe.R"].tail
    c = pb["hips"].head
    print("[medir] %2d | %+.3f %.3f  %+.3f %.3f | %+.3f %.3f  %+.3f %.3f | %+.3f %.3f | x tobillos %+.3f %+.3f" % (
        f, ti.y, ti.z, pi.y, pi.z, td.y, td.z, pd.y, pd.z, c.x, c.z, ti.x, td.x))
