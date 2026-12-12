"""Prepara los modelos de Tripo del pueblo de Valdara (casas, pisos, coches y mobiliario) para Unity, con Blender.

Mejoras sobre el .glb tal cual sale de Tripo (todos vienen a escala 1, con el lado mayor midiendo 1 m):
- Tamaño real en metros y pivote en el centro de la base, con la fachada (o el morro) hacia -Y de Blender.
- Ensancha las casas y los pisos que Tripo hace «planos» (de fondo, un tercio de lo que miden de ancho): estira solo
  el fondo hasta una proporción mínima, para que no se vea una lámina al mirarlos de lado.
- Si el modelo pasa de un número de triángulos, lo reduce y hornea el relieve de la malla original en un mapa de
  normales (como tools/tripo_prepare.py).
- Texturas con nombre propio (<nombre>[_Grande]_Color / _Normal / _Rugosidad) para el ajuste retro de Unity.
  El color se pasa por tools/valdara_texturas.py (tamaño y gradación hacia la paleta) después de exportar.

Uso (bpy de pip o blender -b -P):
  python tools/valdara_preparar.py -- <entrada.glb> <carpeta_salida> <nombre> <medida_m> <eje> <fondo_min> <tris_max> [grande]
    eje: «alto» (la medida es la altura) o «largo» (la medida es el lado horizontal mayor: coches, bancos)
    [grande]: texturas con «_Grande» (Unity las deja a 1024 px). [pie]: pivote al pie del poste (farolas).
    fondo_min: fondo mínimo en proporción al ancho (0 = no se toca). Ej.: 0,6 -> una casa de 9 m tendrá al menos 5,4 m de fondo.
"""
import os
import sys

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
src, out_dir, name = argv[0], os.path.abspath(argv[1]), argv[2]
medida, eje, fondo_min, tris_max = float(argv[3]), argv[4], float(argv[5]), int(argv[6])
big = len(argv) > 7 and argv[7].lower() == "grande"
# «pie»: el pivote va al pie del poste (farolas), no al centro de la caja, para que el constructor lo plante en la acera.
pie = len(argv) > 7 and argv[7].lower() == "pie"
tex_base = name + ("_Grande" if big else "")
os.makedirs(out_dir, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.abspath(src))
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


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def caja(o):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(v[i] for v in bb) for i in range(3)]), Vector([max(v[i] for v in bb) for i in range(3)])


antes = tris(obj)
reducido = antes > tris_max
high = None
if reducido:
    # Soldar antes de reducir (Tripo parte la malla en cada costura de UV y se abrirían grietas).
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0001)
    bpy.ops.object.mode_set(mode="OBJECT")
    high = obj.copy()
    high.data = obj.data.copy()
    bpy.context.collection.objects.link(high)
    mod = obj.modifiers.new("Reducir", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = tris_max / tris(obj)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    if obj.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.shade_smooth_by_angle(angle=1.0472)
despues = tris(obj)

mat = obj.data.materials[0].copy()
mat.name = name
obj.data.materials[0] = mat
nodes, links = mat.node_tree.nodes, mat.node_tree.links
bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")


def entrada_de(img_node):
    for l in links:
        if l.from_node == img_node:
            return l.to_node, l.to_socket.name
    return None, ""


for n in nodes:
    if n.type != "TEX_IMAGE" or n.image is None:
        continue
    destino, socket = entrada_de(n)
    if destino == bsdf and socket == "Base Color":
        n.image.name = tex_base + "_Color"
    elif destino is not None and destino.type == "NORMAL_MAP":
        n.image.name = tex_base + "_Normal"
    else:
        n.image.name = tex_base + "_Rugosidad"

if reducido:
    # Relieve de la malla original horneado en la ligera. Sustituye al mapa de normales de Tripo (que era de la alta).
    for n in list(nodes):
        if n.type == "TEX_IMAGE" and n.image is not None and n.image.name.endswith("_Normal"):
            nodes.remove(n)
    for n in list(nodes):
        if n.type == "NORMAL_MAP":
            nodes.remove(n)
    img = bpy.data.images.new(tex_base + "_Normal", 2048, 2048, alpha=False, float_buffer=False)
    img.colorspace_settings.name = "Non-Color"
    bn = nodes.new("ShaderNodeTexImage")
    bn.image = img
    for n in nodes:
        n.select = False
    bn.select = True
    nodes.active = bn
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 1
    mn, mx = caja(obj)
    size0 = max(mx - mn)
    bake = sc.render.bake
    bake.use_selected_to_active = True
    bake.cage_extrusion = 0.01 * size0
    bake.max_ray_distance = 0.03 * size0
    bake.margin = 8
    bake.normal_space = "TANGENT"
    bpy.ops.object.select_all(action="DESELECT")
    high.select_set(True)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.bake(type="NORMAL")
    img.filepath_raw = os.path.join(out_dir, tex_base + "_Normal.png")
    img.file_format = "PNG"
    img.save()
    nm = nodes.new("ShaderNodeNormalMap")
    links.new(bn.outputs["Color"], nm.inputs["Color"])
    links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bpy.data.objects.remove(high, do_unlink=True)

# Tamaño real (Blender: Z arriba; X ancho de fachada; Y fondo, con la fachada hacia -Y).
mn, mx = caja(obj)
d = mx - mn
s = medida / max(d.z if eje == "alto" else max(d.x, d.y), 1e-6)
fondo = 1.0
if fondo_min > 0 and d.y < fondo_min * d.x:
    fondo = fondo_min * d.x / d.y   # se estira solo el fondo
obj.scale = (s, s * fondo, s)
bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.transform_apply(scale=True)
mn, mx = caja(obj)
if pie:
    bajos = [obj.matrix_world @ v.co for v in obj.data.vertices]
    bajos = [v for v in bajos if v.z < mn.z + 0.05 * (mx.z - mn.z)]
    cx = sum(v.x for v in bajos) / len(bajos); cy = sum(v.y for v in bajos) / len(bajos)
else:
    cx, cy = (mn.x + mx.x) / 2, (mn.y + mx.y) / 2
obj.data.transform(Matrix.Translation((-cx, -cy, -mn.z)))
obj.location = (0, 0, 0)
obj.name = obj.data.name = name
mat.use_backface_culling = False

bpy.ops.export_scene.gltf(
    filepath=os.path.join(out_dir, name + ".gltf"),
    export_format="GLTF_SEPARATE",
    export_image_format="AUTO",
    export_yup=True,
    export_tangents=reducido,
    use_selection=True,
    export_apply=True,
)
d = obj.dimensions
print(f"VALDARA_PREPARAR {name}: {antes} -> {despues} triangulos, {d.x:.2f} ancho x {d.y:.2f} fondo x {d.z:.2f} alto m, fondo x{fondo:.2f}")
