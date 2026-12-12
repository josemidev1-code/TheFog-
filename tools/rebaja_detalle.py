"""Rebaja un modelo detallado (Tripo, Poly Haven) al nivel del pack de la cabaña: pocos triángulos y una sola
textura de color pequeña, sin relieve. Así la cama o el sofá parecen de la misma familia que la estufa.

  blender -b --factory-startup -P tools/rebaja_detalle.py -- <entrada.gltf|.glb> <carpeta_salida> <nombre> <triangulos> [textura_px] [foto.png] [altura_m]

Sin «altura_m» no mueve ni gira nada: el modelo rebajado ocupa lo mismo que el original, con el mismo origen, y se
puede colocar con las mismas coordenadas. Con «altura_m» (modelos de Tripo en bruto, que vienen a 1 m) lo escala a esa
altura y deja el origen en el centro de la base. Sale <carpeta_salida>/<nombre>.gltf + .bin + <nombre>_Color[N].png.
El original no se toca. Con «foto.png» guarda una vista para comprobarlo sin abrir Unity.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

a = sys.argv[sys.argv.index("--") + 1:]
src, out_dir, name, tris = os.path.abspath(a[0]), os.path.abspath(a[1]), a[2], int(a[3])
px = int(a[4]) if len(a) > 4 else 256
foto = os.path.abspath(a[5]) if len(a) > 5 and a[5] != "-" else None
altura = float(a[6]) if len(a) > 6 else 0.0
os.makedirs(out_dir, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
bpy.ops.object.select_all(action="DESELECT")
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
obj = bpy.context.view_layer.objects.active
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.context.scene.objects):
    if o != obj:
        bpy.data.objects.remove(o)

if altura > 0:
    vs = [v.co for v in obj.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    k = altura / (mx.z - mn.z)
    base = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for v in obj.data.vertices:
        v.co = (v.co - base) * k


def cuenta(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


antes = cuenta(obj)
# Soldar: glTF parte la malla en cada costura de UV y, al reducir, se abrirían grietas.
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.remove_doubles(threshold=0.0001)
bpy.ops.object.mode_set(mode="OBJECT")
if antes > tris:
    mod = obj.modifiers.new("Rebajar", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = tris / antes
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
if obj.data.has_custom_normals:
    bpy.ops.mesh.customdata_custom_splitnormals_clear()
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))

# Un material sencillo por cada material original: solo el color, en una textura pequeña.
n = 0
for slot in obj.material_slots:
    m = slot.material
    if m is None or not m.use_nodes:
        continue
    bsdf = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
    img = None
    if bsdf is not None and bsdf.inputs["Base Color"].is_linked:
        nodo = bsdf.inputs["Base Color"].links[0].from_node
        while nodo is not None and nodo.type != "TEX_IMAGE":      # a veces hay un nodo de mezcla por medio
            sig = next((i.links[0].from_node for i in nodo.inputs if i.is_linked), None)
            nodo = sig
        img = nodo.image if nodo is not None else None
    color = tuple(bsdf.inputs["Base Color"].default_value) if bsdf is not None else (0.5, 0.5, 0.5, 1)
    nuevo = bpy.data.materials.new(name + ("_%d" % n if n else ""))
    nuevo.use_nodes = True
    nb = next(x for x in nuevo.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    nb.inputs["Roughness"].default_value = 0.9
    nb.inputs["Metallic"].default_value = 0.0
    if img is not None:
        copia = img.copy()
        w, h = copia.size
        esc = px / max(w, h)
        if esc < 1:
            copia.scale(max(1, int(w * esc)), max(1, int(h * esc)))
        archivo = name + "_Color" + (str(n) if n else "") + ".png"
        copia.filepath_raw = os.path.join(out_dir, archivo)
        copia.file_format = "PNG"
        copia.save()
        copia.name = archivo[:-4]
        t = nuevo.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = copia
        t.interpolation = "Closest"
        nuevo.node_tree.links.new(t.outputs["Color"], nb.inputs["Base Color"])
    else:
        nb.inputs["Base Color"].default_value = color
    slot.material = nuevo
    n += 1

obj.name = name
obj.data.name = name
bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.gltf(filepath=os.path.join(out_dir, name + ".gltf"), export_format="GLTF_SEPARATE", use_selection=True,
                          export_yup=True, export_apply=True, export_tangents=False, export_image_format="AUTO",
                          export_keep_originals=True)
ps = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
tam = [max(p[i] for p in ps) - min(p[i] for p in ps) for i in range(3)]
print("REBAJA %-24s %6d -> %5d triangulos, textura %d px, %.2f x %.2f x %.2f m" % (name, antes, cuenta(obj), px, tam[0], tam[1], tam[2]))

if foto:
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 480, 480
    c = Vector(((max(p.x for p in ps) + min(p.x for p in ps)) / 2, (max(p.y for p in ps) + min(p.y for p in ps)) / 2, (max(p.z for p in ps) + min(p.z for p in ps)) / 2))
    r = max(tam) * 1.9
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.location = c + Vector((-r * 0.75, -r * 0.75, r * 0.45))     # desde delante (el frente de glTF queda en -Y de Blender)
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.camera = cam
    sc.render.filepath = foto
    bpy.ops.render.render(write_still=True)
