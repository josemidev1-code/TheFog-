"""Importa el FBX original de Fred, lo mide y saca vistas ortográficas con textura. Guarda un .blend para no reimportar.

  blender -b --factory-startup -P fred_mirar.py -- <Fred_tripo.fbx> <carpeta_salida>
"""
import os
import sys
import time

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = os.path.abspath(argv[0]), os.path.abspath(argv[1])
os.makedirs(out, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
t0 = time.time()
bpy.ops.import_scene.fbx(filepath=src)
print("[mirar] importado en %.1f s" % (time.time() - t0))

for o in bpy.data.objects:
    print("[mirar] objeto %-40s tipo=%-9s padre=%s loc=%s rot=%s esc=%s" % (
        o.name, o.type, o.parent.name if o.parent else "-", tuple(round(v, 3) for v in o.location),
        tuple(round(v, 3) for v in o.rotation_euler), tuple(round(v, 3) for v in o.scale)))
for a in bpy.data.armatures:
    print("[mirar] armature %s: %d huesos: %s" % (a.name, len(a.bones), [b.name for b in a.bones][:80]))
print("[mirar] acciones:", [a.name for a in bpy.data.actions])

mallas = [o for o in bpy.data.objects if o.type == "MESH"]
lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
for o in mallas:
    me = o.data
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    print("[mirar] malla %s: %d vertices, %d caras, %d triangulos, uv=%s, colores=%s, grupos=%d, mods=%s, mats=%s, normales propias=%s" % (
        o.name, len(me.vertices), len(me.polygons), tris, [u.name for u in me.uv_layers], [c.name for c in me.color_attributes],
        len(o.vertex_groups), [m.type for m in o.modifiers], [m.name if m else None for m in me.materials], me.has_custom_normals))
    for c in o.bound_box:
        w = o.matrix_world @ Vector(c)
        lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z))); hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
print("[mirar] caja en el mundo: min=(%.3f, %.3f, %.3f) max=(%.3f, %.3f, %.3f) tamano=(%.3f, %.3f, %.3f)" % (lo.x, lo.y, lo.z, hi.x, hi.y, hi.z, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z))

for m in bpy.data.materials:
    if not m.use_nodes:
        print("[mirar] material %s sin nodos" % m.name); continue
    for n in m.node_tree.nodes:
        if n.type == "TEX_IMAGE":
            destinos = [(l.to_node.type, l.to_socket.name) for o_ in n.outputs for l in o_.links]
            print("[mirar] material %s: imagen %s %s -> %s" % (m.name, n.image.name if n.image else None, tuple(n.image.size) if n.image else None, destinos))
        if n.type == "BSDF_PRINCIPLED":
            print("[mirar] material %s: metal=%.2f rugosidad=%.2f alfa=%.2f blend=%s" % (m.name, n.inputs["Metallic"].default_value, n.inputs["Roughness"].default_value, n.inputs["Alpha"].default_value, getattr(m, "blend_method", "?")))
for im in bpy.data.images:
    print("[mirar] imagen %s %s %s" % (im.name, tuple(im.size), im.filepath))

# Islas sueltas y bordes abiertos (sobre una muestra: contar componentes en mallas grandes es caro pero cabe).
import bmesh
for o in mallas:
    bm = bmesh.new(); bm.from_mesh(o.data)
    abiertos = sum(1 for e in bm.edges if len(e.link_faces) == 1)
    nomani = sum(1 for e in bm.edges if len(e.link_faces) > 2)
    print("[mirar] %s: aristas=%d, de borde=%d, no variedad=%d" % (o.name, len(bm.edges), abiertos, nomani))
    bm.free()

# Perfil: anchura (X) y fondo (Y) de la malla a distintas alturas, para ver la pose (brazos) sin mirar imágenes.
import numpy as np
o = max(mallas, key=lambda m: len(m.data.vertices))
n = len(o.data.vertices)
co = np.empty(n * 3, dtype=np.float32); o.data.vertices.foreach_get("co", co); co = co.reshape(n, 3)
mw = np.array(o.matrix_world, dtype=np.float64)
w = co @ mw[:3, :3].T + mw[:3, 3]
ejes = [("x", 0), ("y", 1), ("z", 2)]
alto = max(range(3), key=lambda i: 0 if i != 2 else 1)  # se informa de los tres ejes; el alto se decide abajo
tam = w.max(0) - w.min(0)
print("[mirar] tamano por eje: x=%.3f y=%.3f z=%.3f" % (tam[0], tam[1], tam[2]))
up = int(np.argmax(tam))
otros = [i for i in range(3) if i != up]
print("[mirar] eje mas largo (alto probable): %s" % "xyz"[up])
zmin, zmax = w[:, up].min(), w[:, up].max()
for k in range(20, 0, -1):
    a = zmin + (zmax - zmin) * (k - 1) / 20.0; b = zmin + (zmax - zmin) * k / 20.0
    s = w[(w[:, up] >= a) & (w[:, up] < b)]
    if len(s) == 0:
        continue
    print("[mirar] franja %2d (%.3f-%.3f): %s de %.3f a %.3f (ancho %.3f), %s de %.3f a %.3f (ancho %.3f), %d v" % (
        k, a, b, "xyz"[otros[0]], s[:, otros[0]].min(), s[:, otros[0]].max(), s[:, otros[0]].max() - s[:, otros[0]].min(),
        "xyz"[otros[1]], s[:, otros[1]].min(), s[:, otros[1]].max(), s[:, otros[1]].max() - s[:, otros[1]].min(), len(s)))

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "Fred_original.blend"))
print("[mirar] guardado Fred_original.blend")

# Vistas.
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "TEXTURE"
sc.render.resolution_x = 700; sc.render.resolution_y = 1000
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"
c = (lo + hi) * 0.5
r = max(hi.x - lo.x, hi.y - lo.y, hi.z - lo.z)
cam.data.ortho_scale = r * 1.08
cam.data.clip_end = r * 20
vistas = {"menosY": Vector((0, -1, 0)), "masY": Vector((0, 1, 0)), "menosX": Vector((-1, 0, 0)), "masX": Vector((1, 0, 0)), "masZ": Vector((0, 0, 1)), "menosZ": Vector((0, 0, -1))}
for nombre, d in vistas.items():
    cam.location = c + d * r * 4
    arriba = "Y" if abs(d.z) < 0.5 else "Y"
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y" if abs(d.z) < 0.5 else "Y").to_euler() if abs(d.z) > 0.5 else (-d).to_track_quat("-Z", "Z").to_euler()
    sc.render.filepath = os.path.join(out, "original_%s.png" % nombre)
    bpy.ops.render.render(write_still=True)
print("[mirar] vistas en", out)
