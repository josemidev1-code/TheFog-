"""Vistas en alambre y sombreado plano de la malla de juego de Fred, para mirar las zonas dudosas.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_alambre.py -- <carpeta_salida> [prefijo] [objeto]

No modifica el archivo (no guarda). Trabaja sobre una copia de la malla: sombreado plano en gris, los triángulos
largos y finos (arista mayor / altura > 8) en rojo, y las aristas dibujadas en negro (modificador Wireframe sobre otra
copia). Motor Workbench, cámaras ortográficas. Deja varias tiras PNG: <prefijo>_cuerpo, _brazo, _manos, _piernas, _cabeza.
"""
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.abspath(argv[0])
PREF = argv[1] if len(argv) > 1 else "alambre"
OBJ = argv[2] if len(argv) > 2 else "Fred"
os.makedirs(OUT, exist_ok=True)
sc = bpy.context.scene

orig = bpy.data.objects[OBJ]
for o in bpy.data.objects:
    o.hide_render = True

# ---- copia con sombreado plano y dos materiales (gris y rojo para los triángulos finos)
me = orig.data.copy()
base = bpy.data.objects.new("rev_base", me); sc.collection.objects.link(base)
base.matrix_world = orig.matrix_world.copy()
me.materials.clear()
gris = bpy.data.materials.new("rev_gris"); gris.diffuse_color = (0.78, 0.80, 0.84, 1.0)
rojo = bpy.data.materials.new("rev_rojo"); rojo.diffuse_color = (0.95, 0.15, 0.10, 1.0)
negro = bpy.data.materials.new("rev_negro"); negro.diffuse_color = (0.0, 0.0, 0.0, 1.0)
me.materials.append(gris); me.materials.append(rojo)
me.calc_loop_triangles()
nfin = 0
for p in me.polygons:
    p.use_smooth = False
    v = [me.vertices[i].co for i in p.vertices]
    L = max((v[i] - v[(i + 1) % len(v)]).length for i in range(len(v)))
    a = p.area
    fino = a > 0 and len(v) == 3 and L * L / (2.0 * a) > 8.0
    p.material_index = 1 if fino else 0
    nfin += fino
print("[rev] triangulos finos en rojo:", nfin, flush=True)


def alambre(grosor):
    me2 = orig.data.copy()
    me2.materials.clear(); me2.materials.append(negro)
    ob = bpy.data.objects.new("rev_alambre_%g" % grosor, me2); sc.collection.objects.link(ob)
    ob.matrix_world = orig.matrix_world.copy()
    m = ob.modifiers.new("alambre", "WIREFRAME")
    m.thickness = grosor; m.use_replace = True; m.use_even_offset = False; m.use_boundary = True
    return ob


fino_ = alambre(0.0011)     # para los detalles
grueso = alambre(0.0030)    # para el cuerpo entero

sc.render.engine = "BLENDER_WORKBENCH"
sh = sc.display.shading
sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_cavity = False; sh.show_object_outline = False; sh.show_shadows = False
try:
    sh.show_specular_highlight = False
except AttributeError:
    pass
try:
    sc.display.render_aa = "8"
except TypeError:
    pass
try:
    sc.view_settings.view_transform = "Standard"
except TypeError:
    pass
mundo = bpy.data.worlds.new("rev"); sc.world = mundo
mundo.color = (0.30, 0.32, 0.36)
sc.render.film_transparent = False
sc.render.image_settings.file_format = "PNG"

cam = bpy.data.objects.new("rev_cam", bpy.data.cameras.new("rev_cam"))
sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"


def toma(nombre, desde, centro, escala, ancho, alto, dist=8.0, hilo="fino"):
    d = Vector(desde).normalized()
    cam.location = Vector(centro) + d * dist
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = escala
    cam.data.clip_start = 0.005; cam.data.clip_end = dist + 3.0
    base.hide_render = False
    fino_.hide_render = hilo != "fino"; grueso.hide_render = hilo != "grueso"
    sc.render.resolution_x = ancho; sc.render.resolution_y = alto; sc.render.resolution_percentage = 100
    ruta = os.path.join(OUT, "_%s_%s.png" % (PREF, nombre))
    sc.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    return ruta


def tira(rutas, destino):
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
    print("[rev] tira", destino, flush=True)


SOLO = os.environ.get("REV_SOLO", "")
C = (0.0, 0.0, 0.89)
if SOLO in ("", "cuerpo"):
    tira([toma(n, d, C, 1.92, 470, 846, hilo="grueso") for n, d in (("frente", (0, -1, 0)), ("espalda", (0, 1, 0)), ("derecha", (-1, 0, 0)), ("tres_cuartos", (-0.75, -1, 0.12)))], os.path.join(OUT, PREF + "_cuerpo.png"))
if SOLO in ("", "brazo"):
    T = [("hombro_d_frente", (0, -1, 0), (-0.22, 0.0, 1.33), 0.46, 8.0),
         ("hombro_d_espalda", (0, 1, 0), (-0.22, 0.0, 1.33), 0.46, 8.0),
         ("axila_d_desde_abajo", (0.25, -1, -0.9), (-0.23, 0.02, 1.17), 0.36, 8.0),
         ("codo_d_fuera", (-1, 0, 0), (-0.31, 0.03, 1.12), 0.40, 8.0),
         ("codo_d_espalda", (-0.3, 1, 0), (-0.31, 0.03, 1.12), 0.40, 8.0)]
    tira([toma(n, d, c, e, 520, 520, dist) for n, d, c, e, dist in T], os.path.join(OUT, PREF + "_brazo.png"))
if SOLO in ("", "manos"):
    T = [("mano_d_dorso", (-1, -0.25, 0.0), (-0.40, -0.01, 0.82), 0.27, 8.0),
         ("mano_d_palma", (1, -0.25, 0.0), (-0.40, -0.01, 0.82), 0.27, 0.13),
         ("mano_d_frente", (0, -1, 0), (-0.40, -0.01, 0.82), 0.27, 8.0),
         ("mano_d_abajo", (0, -0.2, -1), (-0.40, -0.01, 0.80), 0.20, 8.0),
         ("mano_i_dorso", (1, -0.25, 0.0), (0.40, -0.01, 0.82), 0.27, 8.0)]
    tira([toma(n, d, c, e, 520, 520, dist) for n, d, c, e, dist in T], os.path.join(OUT, PREF + "_manos.png"))
if SOLO in ("", "piernas"):
    T = [("cadera_frente", (0, -1, 0), (0.0, 0.0, 0.86), 0.56, 8.0),
         ("cadera_espalda", (0, 1, 0), (0.0, 0.0, 0.86), 0.56, 8.0),
         ("rodilla_d_frente", (0, -1, 0), (-0.13, 0.0, 0.50), 0.42, 8.0),
         ("rodilla_d_fuera", (-1, 0, 0), (-0.13, 0.0, 0.50), 0.42, 8.0),
         ("tobillo_d_fuera", (-1, -0.35, 0.15), (-0.17, -0.02, 0.10), 0.42, 8.0)]
    tira([toma(n, d, c, e, 520, 520, dist) for n, d, c, e, dist in T], os.path.join(OUT, PREF + "_piernas.png"))
if SOLO in ("", "cabeza"):
    T = [("cabeza_frente", (0, -1, 0), (0.0, 0.0, 1.61), 0.34, 8.0),
         ("cabeza_derecha", (-1, 0, 0), (0.0, 0.0, 1.61), 0.34, 8.0),
         ("cabeza_nuca", (0.3, 1, 0.1), (0.0, 0.0, 1.61), 0.34, 8.0),
         ("cuello_frente", (-0.5, -1, 0.0), (0.0, 0.0, 1.47), 0.32, 8.0),
         ("cabeza_arriba", (0, -0.3, 1), (0.0, 0.0, 1.66), 0.34, 8.0)]
    tira([toma(n, d, c, e, 520, 520, dist) for n, d, c, e, dist in T], os.path.join(OUT, PREF + "_cabeza.png"))
if SOLO == "comparar":
    # Las mismas cámaras para la ligera y para el original (REV_HILO=no: sin alambre, para comparar la forma).
    HILO = os.environ.get("REV_HILO", "fino")
    if HILO == "no":
        for p in me.polygons:
            p.material_index = 0
    T = [("axila_d_frente", (0, -1, 0), (-0.21, 0.0, 1.22), 0.30, 8.0),
         ("axila_d_espalda", (0, 1, 0), (-0.21, 0.0, 1.22), 0.30, 8.0),
         ("axila_d_abajo", (0.25, -1, -0.9), (-0.23, 0.02, 1.17), 0.36, 8.0),
         ("faldon_abajo", (0, -1, -0.8), (0.0, -0.05, 0.90), 0.50, 8.0),
         ("mano_d_abajo", (0, -0.2, -1), (-0.40, -0.01, 0.80), 0.20, 8.0),
         ("oreja_i", (1, -0.3, 0), (0.09, 0.0, 1.64), 0.14, 8.0),
         ("bajo_pantalon_d", (-0.3, -1, -0.3), (-0.17, -0.02, 0.10), 0.30, 8.0)]
    tira([toma(n, d, c, e, 440, 440, dist, hilo=HILO) for n, d, c, e, dist in T], os.path.join(OUT, PREF + "_comparar.png"))
print("[rev] hecho", flush=True)
