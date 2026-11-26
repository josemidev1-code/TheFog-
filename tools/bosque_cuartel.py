"""Alarga la cabaña del pack (Edificios/Cabana.fbx) por la parte de atrás para hacer el cuartel ampliado.

  blender -b --factory-startup -P tools/bosque_cuartel.py -- <Cabana.fbx> <Cabana_Ampliada.fbx> [metros]

No se añade ni se cambia ningún material: se corta la cabaña por un plano entre las ventanas laterales y la pared del
fondo (x de Blender = 2,6) y todo lo que queda detrás se aleja «metros» (4 por defecto). Las caras que cruzan el corte
(muros largos, suelo, faldones y correas del tejado) se alargan, y sus UV se prolongan con la misma densidad, de modo
que los troncos y las tejas siguen repitiéndose al mismo tamaño en vez de estirarse.

El frente (puerta, porche, ventanas, estufa) no se mueve: las coordenadas locales de la casa que usa el constructor
siguen valiendo de x = -2,6 hacia la puerta. Las piezas sueltas del fondo (cama, estantería, cómoda) se quedan donde
estaban; el constructor las quita.
"""
import sys

import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
src, dst = args[0], args[1]
LARGO = float(args[2]) if len(args) > 2 else 4.0
CORTE = 2.6                                   # x de Blender; la pared del fondo empieza en 3,51
ESTRUCTURA = ("hut", "Cube_018", "Cube_025")  # muros y suelo, faldones del tejado, correas

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

for nombre in ESTRUCTURA:
    o = bpy.data.objects[nombre]
    me = o.data
    mw = o.matrix_world
    inv = mw.inverted()
    mundo = [mw @ v.co for v in me.vertices]
    detras = [p.x > CORTE for p in mundo]
    uv = me.uv_layers.active.data if me.uv_layers.active else None

    # Primero las UV (con las posiciones originales), después se mueven los vértices.
    alargadas = 0
    if uv is not None:
        for poly in me.polygons:
            vs = list(poly.vertices)
            if all(detras[i] for i in vs) or not any(detras[i] for i in vs):
                continue
            # Ajuste afín uv = A·p + b sobre los vértices de la cara; la primera columna de A es la densidad a lo largo de x.
            P = np.array([[mundo[i].x, mundo[i].y, mundo[i].z, 1.0] for i in vs])
            U = np.array([[uv[li].uv.x, uv[li].uv.y] for li in poly.loop_indices])
            A, *_ = np.linalg.lstsq(P, U, rcond=None)
            dx = A[0]                         # (du/dx, dv/dx)
            for li, vi in zip(poly.loop_indices, vs):
                if detras[vi]:
                    uv[li].uv = (uv[li].uv.x + dx[0] * LARGO, uv[li].uv.y + dx[1] * LARGO)
            alargadas += 1

    movidos = 0
    for v, p, d in zip(me.vertices, mundo, detras):
        if d:
            v.co = inv @ Vector((p.x + LARGO, p.y, p.z))
            movidos += 1
    me.update()
    print("[cuartel] %-9s vértices movidos: %3d   caras alargadas: %3d" % (nombre, movidos, alargadas))

bpy.ops.object.select_all(action="DESELECT")
objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]
# Mismos ajustes que tools/bosque_split_edificios.py
bpy.ops.export_scene.fbx(
    filepath=dst, use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    path_mode="STRIP", embed_textures=False, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)

hut = bpy.data.objects["hut"]
xs = [(hut.matrix_world @ v.co).x for v in hut.data.vertices]
print("[cuartel] hecho: %s   largo añadido %.1f m   x de la estructura: %.2f … %.2f" % (dst, LARGO, min(xs), max(xs)))
