"""Vistas de comprobación de Fred, siempre desde las mismas cámaras, para poder comparar un archivo con otro.

  blender -b --factory-startup <archivo.blend> -P tools/fred_vistas.py -- <carpeta_salida> <prefijo> [opciones]

Opciones:
  --objeto NOMBRE     solo esa malla (por defecto, todas las mallas visibles)
  --motor M           cycles (por defecto: se ven color y relieve) o workbench (rápido, solo color)
  --huesos            malla translúcida y el esqueleto encima, en rojo (articulaciones en amarillo)
  --fotograma N       pone ese fotograma antes de sacar las vistas (para ver una pose de una acción)
  --accion NOMBRE     asigna esa acción al esqueleto antes
  --retro             además, la vista de frente como se verá en el juego: 180 px de alto, textura a 512 px sin suavizar
  --solo cuerpo|detalle   solo una de las dos tiras

Fred está de pie en el origen, mide 1,74 m, mira a -Y y su derecha es -X. Salen dos tiras:
  <prefijo>_cuerpo.png    frente, tres cuartos, perfil derecho, espalda, perfil izquierdo
  <prefijo>_detalle.png   cabeza de frente, cabeza tres cuartos, mano derecha, mano izquierda, pies
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out, prefijo = os.path.abspath(argv[0]), argv[1]


def opcion(nombre, defecto=None):
    return argv[argv.index(nombre) + 1] if nombre in argv else defecto


OBJETO = opcion("--objeto")
MOTOR = (opcion("--motor", "cycles") or "cycles").lower()
HUESOS = "--huesos" in argv
RETRO = "--retro" in argv
SOLO = opcion("--solo")
os.makedirs(out, exist_ok=True)

sc = bpy.context.scene
arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
if arm and opcion("--accion"):
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = bpy.data.actions[opcion("--accion")]
if opcion("--fotograma") is not None:
    sc.frame_set(int(opcion("--fotograma")))

mallas = [o for o in bpy.data.objects if o.type == "MESH" and not o.hide_render and (OBJETO is None or o.name == OBJETO)]
for o in bpy.data.objects:
    if o.type == "MESH" and o not in mallas:
        o.hide_render = True
    if o.type in ("LIGHT", "CAMERA"):
        o.hide_render = True

# ---- Luz y fondo
mundo = bpy.data.worlds.new("vistas")
mundo.use_nodes = True
fondo = next(n for n in mundo.node_tree.nodes if n.type == "BACKGROUND")
fondo.inputs["Color"].default_value = (0.42, 0.44, 0.47, 1.0)
fondo.inputs["Strength"].default_value = 0.9
sc.world = mundo
for nombre, giro, fuerza in (("sol_frente", (math.radians(55), 0.0, math.radians(-35)), 2.6), ("sol_espalda", (math.radians(60), 0.0, math.radians(150)), 1.4)):
    luz = bpy.data.lights.new(nombre, "SUN"); luz.energy = fuerza; luz.angle = math.radians(8)
    ob = bpy.data.objects.new(nombre, luz); sc.collection.objects.link(ob); ob.rotation_euler = giro

if MOTOR == "workbench":
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"
    if HUESOS:
        sc.display.shading.show_xray = True; sc.display.shading.xray_alpha = 0.35
else:
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"; sc.cycles.samples = 12; sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 2
try:
    sc.view_settings.view_transform = "Standard"
except TypeError:
    pass
sc.render.film_transparent = False
sc.render.image_settings.file_format = "PNG"

# ---- Esqueleto a la vista
if HUESOS and arm:
    rojo = bpy.data.materials.new("vistas_hueso"); rojo.use_nodes = True
    nt = rojo.node_tree; nt.nodes.clear()
    em = nt.nodes.new("ShaderNodeEmission"); em.inputs["Color"].default_value = (1.0, 0.05, 0.02, 1.0); em.inputs["Strength"].default_value = 2.0
    sal = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(em.outputs[0], sal.inputs[0])
    amarillo = rojo.copy(); amarillo.name = "vistas_nudo"
    next(n for n in amarillo.node_tree.nodes if n.type == "EMISSION").inputs["Color"].default_value = (1.0, 0.9, 0.0, 1.0)
    rojo.diffuse_color = (1.0, 0.05, 0.02, 1.0); amarillo.diffuse_color = (1.0, 0.9, 0.0, 1.0)
    bpy.context.view_layer.update()
    for pb in arm.pose.bones:
        cab = arm.matrix_world @ pb.head; col = arm.matrix_world @ pb.tail
        d = col - cab
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.007, depth=max(d.length, 1e-4), location=(cab + col) * 0.5)
        c = bpy.context.active_object; c.name = "vistas_h_" + pb.name
        c.rotation_euler = d.to_track_quat("Z", "Y").to_euler(); c.data.materials.append(rojo); c.show_in_front = True
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=0.016, location=cab)
        e = bpy.context.active_object; e.name = "vistas_n_" + pb.name; e.data.materials.append(amarillo); e.show_in_front = True
    if MOTOR != "workbench":
        # Malla translúcida: se mezcla su material con transparencia.
        for o in mallas:
            for i, m in enumerate(o.data.materials):
                if m is None or not m.use_nodes:
                    continue
                m2 = m.copy(); o.data.materials[i] = m2
                nt = m2.node_tree
                salida = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL" and n.is_active_output)
                if not salida.inputs["Surface"].is_linked:
                    continue
                origen = salida.inputs["Surface"].links[0].from_socket
                mix = nt.nodes.new("ShaderNodeMixShader"); tr = nt.nodes.new("ShaderNodeBsdfTransparent")
                mix.inputs[0].default_value = 0.72
                nt.links.new(origen, mix.inputs[1]); nt.links.new(tr.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], salida.inputs["Surface"])
        sc.cycles.transparent_max_bounces = 8

cam = bpy.data.objects.new("cam_vistas", bpy.data.cameras.new("cam_vistas"))
sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.clip_start = 0.01; cam.data.clip_end = 50.0


def toma(desde, centro, escala, ancho, alto, nombre):
    """Cámara ortográfica mirando a `centro` desde la dirección `desde`; `escala` son los metros que caben en el lado mayor."""
    d = Vector(desde).normalized()
    cam.location = Vector(centro) + d * 8.0
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = escala
    sc.render.resolution_x = ancho; sc.render.resolution_y = alto; sc.render.resolution_percentage = 100
    ruta = os.path.join(out, "_%s_%s.png" % (prefijo, nombre))
    sc.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    return ruta


def tira(rutas, destino):
    """Pega varias imágenes del mismo alto en una sola, de izquierda a derecha."""
    trozos = []
    for r in rutas:
        im = bpy.data.images.load(r)
        w, h = im.size
        px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px)
        trozos.append(px.reshape(h, w, 4)); bpy.data.images.remove(im)
    junto = np.concatenate(trozos, axis=1)
    h, w = junto.shape[:2]
    res = bpy.data.images.new("tira", w, h, alpha=True)
    res.pixels.foreach_set(junto.ravel()); res.filepath_raw = destino; res.file_format = "PNG"; res.save()
    bpy.data.images.remove(res)
    for r in rutas:
        os.remove(r)


CUERPO = (0.0, 0.0, 0.89)
if SOLO in (None, "cuerpo"):
    vistas = [("frente", (0, -1, 0)), ("tres_cuartos", (-0.75, -1, 0.12)), ("derecha", (-1, 0, 0)), ("espalda", (0, 1, 0)), ("izquierda", (1, 0, 0))]
    tira([toma(d, CUERPO, 1.92, 400, 720, n) for n, d in vistas], os.path.join(out, prefijo + "_cuerpo.png"))
if SOLO in (None, "detalle"):
    detalles = [("cabeza_frente", (0, -1, 0), (0.0, 0.0, 1.60), 0.46), ("cabeza_3c", (-0.8, -1, 0.1), (0.0, 0.0, 1.60), 0.46),
                ("mano_d", (-0.5, -1, 0.1), (-0.40, 0.0, 0.80), 0.40), ("mano_i", (0.5, -1, 0.1), (0.40, 0.0, 0.80), 0.40),
                ("pies", (-0.5, -1, 0.5), (0.0, 0.0, 0.10), 0.62)]
    tira([toma(d, c, e, 400, 400, n) for n, d, c, e in detalles], os.path.join(out, prefijo + "_detalle.png"))

if RETRO:
    # Como en el juego: imagen de 180 px de alto y texturas a 512 px sin suavizar. Se guarda ampliada x4 para poder mirarla.
    for im in bpy.data.images:
        if im.size[0] > 512 and im.type == "IMAGE":
            try:
                im.scale(512, 512)
            except RuntimeError:
                pass
    for m in bpy.data.materials:
        if m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == "TEX_IMAGE":
                    n.interpolation = "Closest"
    ruta = toma((0, -1, 0), CUERPO, 1.92, 100, 180, "retro_frente")
    ruta2 = toma((-0.75, -1, 0.12), CUERPO, 1.92, 100, 180, "retro_3c")
    trozos = []
    for r in (ruta, ruta2):
        im = bpy.data.images.load(r); w, h = im.size
        px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)
        trozos.append(np.repeat(np.repeat(px, 4, axis=0), 4, axis=1)); bpy.data.images.remove(im); os.remove(r)
    junto = np.concatenate(trozos, axis=1); h, w = junto.shape[:2]
    res = bpy.data.images.new("retro", w, h, alpha=True)
    res.pixels.foreach_set(junto.ravel()); res.filepath_raw = os.path.join(out, prefijo + "_retro.png"); res.file_format = "PNG"; res.save()

print("[vistas] %s: tiras en %s" % (prefijo, out))
