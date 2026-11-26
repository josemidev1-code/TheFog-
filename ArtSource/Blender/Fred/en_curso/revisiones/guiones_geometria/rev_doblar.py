"""Ensayo de doblado de la malla de juego de Fred: ¿hay geometría para las poses que va a hacer?

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_doblar.py -- <carpeta_salida>

No toca el archivo de partida (no lo guarda). Monta un esqueleto de ensayo con las articulaciones MEDIDAS sobre la
malla (no es el esqueleto definitivo), le da pesos automáticos de Blender (sin retocar) y pone dos poses:
  llamar : brazo derecho al frente (hombro 65 grados) con el codo doblado 80 grados.
  andar  : muslo derecho 35 grados al frente con la rodilla a 55; muslo izquierdo 20 grados atrás.
De cada pose mide cuánto se estiran o encogen los triángulos, las caras que se cruzan y saca vistas en alambre.
Es un ensayo de la MALLA: con pesos pintados a mano saldrá mejor, pero lo que aquí rompe por falta de geometría o
por superficies pegadas, romperá también.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.abspath(argv[0])
os.makedirs(OUT, exist_ok=True)
sc = bpy.context.scene
fred = bpy.data.objects["Fred"]

# ---- esqueleto de ensayo (articulaciones medidas con rev_densidad.py; lado izquierdo, +X)
J = {"hombro": (0.19, 0.02, 1.40), "codo": (0.302, 0.072, 1.123), "muneca": (0.402, 0.006, 0.883), "dedos": (0.42, -0.01, 0.72),
     "cadera": (0.095, 0.02, 0.92), "rodilla": (0.134, 0.036, 0.501), "tobillo": (0.16, 0.032, 0.089), "punta": (0.19, -0.13, 0.03)}
arm_d = bpy.data.armatures.new("Ensayo")
arm = bpy.data.objects.new("Ensayo", arm_d); sc.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")


def hueso(nombre, cabeza, cola, padre=None):
    b = arm_d.edit_bones.new(nombre); b.head = cabeza; b.tail = cola
    if padre:
        b.parent = arm_d.edit_bones[padre]
    return b


hueso("hips", (0, 0.02, 0.92), (0, 0.03, 1.04))
hueso("spine", (0, 0.03, 1.04), (0, 0.03, 1.22), "hips")
hueso("chest", (0, 0.03, 1.22), (0, 0.03, 1.46), "spine")
hueso("neck", (0, 0.03, 1.46), (0, 0.02, 1.55), "chest")
hueso("head", (0, 0.02, 1.55), (0, 0.02, 1.74), "neck")
for s, l in ((1, "L"), (-1, "R")):
    p = {k: (v[0] * s, v[1], v[2]) for k, v in J.items()}
    hueso("upper_arm." + l, p["hombro"], p["codo"], "chest")
    hueso("forearm." + l, p["codo"], p["muneca"], "upper_arm." + l)
    hueso("hand." + l, p["muneca"], p["dedos"], "forearm." + l)
    hueso("thigh." + l, p["cadera"], p["rodilla"], "hips")
    hueso("shin." + l, p["rodilla"], p["tobillo"], "thigh." + l)
    hueso("foot." + l, p["tobillo"], p["punta"], "shin." + l)
bpy.ops.object.mode_set(mode="OBJECT")

# ---- pesos automáticos
bpy.ops.object.select_all(action="DESELECT")
fred.select_set(True); arm.select_set(True)
bpy.context.view_layer.objects.active = arm
res = bpy.ops.object.parent_set(type="ARMATURE_AUTO")
print("[rev] pesos automaticos:", res, "grupos:", len(fred.vertex_groups), flush=True)
nv = len(fred.data.vertices)
sin_peso = 0; maxg = 0
gcount = {}
for v in fred.data.vertices:
    gs = [g for g in v.groups if g.weight > 1e-4]
    if not gs:
        sin_peso += 1
    maxg = max(maxg, len(gs))
print("[rev] vertices sin peso:", sin_peso, "de", nv, " maximo de huesos por vertice:", maxg, flush=True)
# ¿se cuela peso del brazo al tronco o de una pierna a la otra? (vértices lejos del hueso con peso suyo)
co0 = np.array([v.co[:] for v in fred.data.vertices])
for nombre, cond, texto in (("upper_arm.R", lambda c: c[:, 0] > -0.12, "upper_arm.R en vertices con x > -0.12"), ("forearm.R", lambda c: c[:, 0] > -0.20, "forearm.R en vertices con x > -0.20 (tronco)"),
                            ("hand.R", lambda c: c[:, 0] > -0.25, "hand.R en vertices con x > -0.25 (muslo/tronco)"), ("thigh.R", lambda c: c[:, 0] > 0.03, "thigh.R en la pierna izquierda (x > 0.03)"),
                            ("shin.R", lambda c: c[:, 0] > 0.0, "shin.R en la pierna izquierda"), ("thigh.L", lambda c: c[:, 0] < -0.03, "thigh.L en la pierna derecha")):
    gi = fred.vertex_groups[nombre].index
    w = np.zeros(nv)
    for v in fred.data.vertices:
        for g in v.groups:
            if g.group == gi:
                w[v.index] = g.weight
    m = cond(co0)
    print("[rev] peso colado: %s -> %d vertices con peso > 0.1 (maximo %.2f)" % (texto, int((w[m] > 0.1).sum()), float(w[m].max()) if m.any() else 0.0), flush=True)


def girar(nombre, eje, grados):
    """Gira el hueso alrededor de su cabeza, en ejes del mundo."""
    pb = arm.pose.bones[nombre]
    bpy.context.view_layer.update()
    cab = arm.matrix_world @ pb.head
    M = Matrix.Translation(cab) @ Matrix.Rotation(math.radians(grados), 4, eje) @ Matrix.Translation(-cab)
    pb.matrix = arm.matrix_world.inverted() @ M @ arm.matrix_world @ pb.matrix
    bpy.context.view_layer.update()


def reposo():
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


# malla en reposo, para comparar áreas
tri = np.array([p.vertices[:] for p in fred.data.polygons])


def areas(co):
    p = co[tri]
    return 0.5 * np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1)


a0 = areas(co0)


def medir(nombre):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(fred.evaluated_get(dg))
    co = np.array([v.co[:] for v in me.vertices])
    a1 = areas(co)
    r = a1 / a0
    print("[rev] %s: area de triangulos pose/reposo: min %.2f p1 %.2f p99 %.2f max %.2f; triangulos < 0.5: %d; > 1.6: %d" % (
        nombre, r.min(), np.percentile(r, 1), np.percentile(r, 99), r.max(), int((r < 0.5).sum()), int((r > 1.6).sum())), flush=True)
    cen0 = co0[tri].mean(1)
    for i in np.argsort(r)[:6]:
        print("[rev]   encoge %.2f en reposo (%.3f, %.3f, %.3f)" % (r[i], *cen0[i]), flush=True)
    for i in np.argsort(-r)[:6]:
        print("[rev]   estira %.2f en reposo (%.3f, %.3f, %.3f)" % (r[i], *cen0[i]), flush=True)
    # caras que se cruzan en la pose
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    bvh = BVHTree.FromBMesh(bm, epsilon=0.0)
    cruces = set()
    for a, b in bvh.overlap(bvh):
        if a < b and not ({v.index for v in bm.faces[a].verts} & {v.index for v in bm.faces[b].verts}):
            cruces.add((a, b))
    caras = {a for a, b in cruces} | {b for a, b in cruces}
    print("[rev] %s: pares de caras que se cruzan: %d (caras implicadas: %d)" % (nombre, len(cruces), len(caras)), flush=True)
    if caras:
        c = np.array([cen0[i] for i in caras])
        # agrupar por zonas a ojo
        zonas = {"axila/costado derecho (x<-0.15, z>1.0)": int(((c[:, 0] < -0.15) & (c[:, 2] > 1.0)).sum()), "cadera/faldon (0.75<z<1.0, |x|<0.25)": int(((c[:, 2] > 0.75) & (c[:, 2] < 1.0) & (np.abs(c[:, 0]) < 0.25)).sum()),
                 "rodilla (0.4<z<0.6)": int(((c[:, 2] > 0.4) & (c[:, 2] < 0.6)).sum()), "entrepierna (0.6<z<0.75)": int(((c[:, 2] >= 0.6) & (c[:, 2] <= 0.75)).sum()), "cuello/cabeza (z>1.4)": int((c[:, 2] > 1.4).sum())}
        print("[rev]   por zonas (posicion en reposo): %s" % zonas, flush=True)
    bm.free()
    return me


# ---- vistas en alambre de la malla posada
gris = bpy.data.materials.new("rev_gris"); gris.diffuse_color = (0.78, 0.80, 0.84, 1.0)
negro = bpy.data.materials.new("rev_negro"); negro.diffuse_color = (0.0, 0.0, 0.0, 1.0)
sc.render.engine = "BLENDER_WORKBENCH"
sh = sc.display.shading
sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_cavity = False; sh.show_object_outline = False; sh.show_shadows = False
try:
    sc.view_settings.view_transform = "Standard"
except TypeError:
    pass
mundo = bpy.data.worlds.new("rev"); sc.world = mundo; mundo.color = (0.30, 0.32, 0.36)
sc.render.image_settings.file_format = "PNG"
cam = bpy.data.objects.new("rev_cam", bpy.data.cameras.new("rev_cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"


def toma(nombre, desde, centro, escala, ancho=520, alto=520):
    d = Vector(desde).normalized()
    cam.location = Vector(centro) + d * 8.0
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = escala; cam.data.clip_start = 0.01; cam.data.clip_end = 12.0
    sc.render.resolution_x = ancho; sc.render.resolution_y = alto; sc.render.resolution_percentage = 100
    ruta = os.path.join(OUT, "_%s.png" % nombre); sc.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    return ruta


def tira(rutas, destino):
    trozos = []
    for r in rutas:
        im = bpy.data.images.load(r); w, h = im.size
        px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px)
        trozos.append(px.reshape(h, w, 4)); bpy.data.images.remove(im)
    junto = np.concatenate(trozos, axis=1); h, w = junto.shape[:2]
    res = bpy.data.images.new("tira", w, h, alpha=True)
    res.pixels.foreach_set(junto.ravel()); res.filepath_raw = destino; res.file_format = "PNG"; res.save()
    bpy.data.images.remove(res)
    for r in rutas:
        os.remove(r)
    print("[rev] tira", destino, flush=True)


def vistas(me, nombre, tomas):
    for o in bpy.data.objects:
        o.hide_render = True
    me.materials.clear(); me.materials.append(gris)
    for p in me.polygons:
        p.use_smooth = False
    base = bpy.data.objects.new("pose_" + nombre, me); sc.collection.objects.link(base)
    me2 = me.copy(); me2.materials.clear(); me2.materials.append(negro)
    hilo = bpy.data.objects.new("hilo_" + nombre, me2); sc.collection.objects.link(hilo)
    m = hilo.modifiers.new("alambre", "WIREFRAME"); m.thickness = 0.0016; m.use_replace = True; m.use_even_offset = False
    tira([toma(nombre + "_" + n, d, c, e) for n, d, c, e in tomas], os.path.join(OUT, "doblar_%s.png" % nombre))
    base.hide_render = True; hilo.hide_render = True


# ---- pose «llamar»
reposo()
girar("upper_arm.R", "X", -65.0)
girar("forearm.R", "X", -80.0)
me = medir("llamar")
vistas(me, "llamar", [("frente", (0, -1, 0), (-0.18, 0.0, 1.25), 0.80), ("derecha", (-1, 0, 0), (-0.2, -0.12, 1.25), 0.80), ("tres_cuartos", (-0.75, -1, 0.12), (-0.15, -0.1, 1.25), 0.80),
                      ("axila_abajo", (-0.6, -0.6, -1), (-0.22, -0.05, 1.22), 0.50), ("espalda", (0, 1, 0), (-0.18, 0.0, 1.25), 0.80)])

# ---- pose «andar»
reposo()
girar("thigh.R", "X", -35.0)
girar("shin.R", "X", 55.0)
girar("thigh.L", "X", 20.0)
girar("shin.L", "X", 10.0)
me = medir("andar")
vistas(me, "andar", [("frente", (0, -1, 0), (0.0, 0.0, 0.55), 1.15), ("derecha", (-1, 0, 0), (0.0, 0.0, 0.55), 1.15), ("izquierda", (1, 0, 0), (0.0, 0.0, 0.55), 1.15),
                     ("tres_cuartos", (-0.75, -1, 0.12), (0.0, 0.0, 0.55), 1.15), ("espalda", (0, 1, 0), (0.0, 0.0, 0.55), 1.15)])
print("[rev] hecho", flush=True)
