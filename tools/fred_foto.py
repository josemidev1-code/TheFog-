"""Fotos de Fred en un fotograma de una acción, desde donde se diga, pegadas en una tira.

  blender -b --factory-startup --disable-autoexec <Fred.blend> -P tools/fred_foto.py -- <salida.png> <Accion> <fotograma> <vista> [vista ...]

Cada vista es «cx,cy,cz,acimut,elevacion,ancho»: el centro del encuadre (metros; Fred mira a -Y, su derecha es -X),
desde dónde se mira en grados (acimut 0 = de frente, 90 = desde su izquierda, 180 = de espaldas, -90 = desde su
derecha; elevación positiva = desde arriba) y el ancho del encuadre en metros. Cámara ortográfica, sin luces: el
color de la textura con sombreado de estudio y bordes marcados, para ver la forma. Con «-» como acción deja el reposo.
Sirve para mirar de cerca una articulación; las tiras de cuerpo entero salen de tools/fred_vistas.py.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
SALIDA, ACCION, FOTOGRAMA, VISTAS = os.path.abspath(args[0]), args[1], int(args[2]), args[3:]
LADO = int(__import__("os").environ.get("LADO", "440"))

esc = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
if ACCION != "-":
    if arm.animation_data is None:
        arm.animation_data_create()
    accion = bpy.data.actions[ACCION]
    arm.animation_data.action = accion
    if hasattr(arm.animation_data, "action_slot") and accion.slots:
        arm.animation_data.action_slot = accion.slots[0]
    esc.frame_set(FOTOGRAMA)
else:
    arm.data.pose_position = "REST"
for mat in bpy.data.materials:        # que la textura que se ve sea el color, no el relieve
    if mat.node_tree:
        for nodo in mat.node_tree.nodes:
            if nodo.type == "TEX_IMAGE" and nodo.image and nodo.image.name == "Fred_Color":
                mat.node_tree.nodes.active = nodo
esc.render.engine = "BLENDER_WORKBENCH"
esc.display.shading.light = "STUDIO"
esc.display.shading.color_type = "TEXTURE"
esc.display.shading.show_cavity = True
esc.display.shading.show_object_outline = True
esc.render.resolution_x = esc.render.resolution_y = LADO
esc.render.film_transparent = False
esc.view_settings.view_transform = "Standard"
esc.world = esc.world or bpy.data.worlds.new("mundo")
esc.world.color = (0.35, 0.35, 0.37)
camara = bpy.data.objects.new("camara_foto", bpy.data.cameras.new("camara_foto"))
esc.collection.objects.link(camara)
camara.data.type = "ORTHO"
esc.camera = camara
tiras = []
for i, vista in enumerate(VISTAS):
    cx, cy, cz, acimut, elev, ancho = [float(v) for v in vista.split(",")]
    a, e = math.radians(acimut), math.radians(elev)
    hacia = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))   # del centro a la cámara
    camara.location = Vector((cx, cy, cz)) + hacia * 5.0
    camara.rotation_euler = (-hacia).to_track_quat("-Z", "Y").to_euler()
    camara.data.ortho_scale = ancho
    esc.render.filepath = SALIDA + ".%d.png" % i
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(esc.render.filepath)
    px = np.empty(LADO * LADO * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    tiras.append(px.reshape(LADO, LADO, 4))
    bpy.data.images.remove(img)
    os.remove(esc.render.filepath)
todo = np.concatenate(tiras, axis=1)
final = bpy.data.images.new("tira", todo.shape[1], LADO)
final.pixels.foreach_set(todo.ravel())
final.filepath_raw = SALIDA
final.file_format = "PNG"
final.save()
print("[foto] %s: %d vistas de %s f%d" % (SALIDA, len(VISTAS), ACCION, FOTOGRAMA))
