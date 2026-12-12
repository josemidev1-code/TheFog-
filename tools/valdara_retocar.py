"""Da ventanas a la trasera lisa de una casa de Tripo ya preparada (tools/valdara_preparar.py).

Tripo solo dibuja la fachada: por detrás la casa es un paño ciego. Aquí se hornea, en la textura de color y sobre las
mismas UV, la fachada reflejada sobre el muro de atrás, pero solo por encima de una altura (las ventanas del piso de
arriba). Por debajo se deja el muro: una puerta pintada detrás parecería llamable y no lo es. Lo que vuela de la
fachada (balcones, tejadillos, porches) no se copia: quedaría pintado plano.

No se toca la malla ni se vuelve a exportar: solo cambia la imagen de color. Medidas, pivote y fachada, iguales.
El color se termina después con tools/valdara_retocar_textura.py (que también deja el material mate).

Uso: blender -b --factory-startup -P tools/valdara_retocar.py -- <carpeta_modelo> <nombre> <corte_m>
  corte_m: altura en metros desde la que la trasera copia la fachada.
Deja <carpeta_modelo>/<nombre>_Grande_Color.png (la .jpg original no se borra aquí).
"""
import os
import sys

import bmesh
import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
carpeta, name, corte = os.path.abspath(argv[0]), argv[1], float(argv[2])
VUELO = 0.30   # lo que sobresale más que esto del plano de la fachada no se copia

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(carpeta, name + ".gltf"))
sc = bpy.context.scene
obj = next(o for o in sc.objects if o.type == "MESH")
bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = obj.data
mat_viejo = me.materials[0]
img = next(n.image for n in mat_viejo.node_tree.nodes
           if n.type == "TEX_IMAGE" and n.image and n.image.name.endswith("_Color"))


def plano(malla, signo):
    """Plano del muro que mira a signo·Y: la mediana, pesada por área, de las caras que miran hacia allí."""
    cs = sorted((p.center.y, p.area) for p in malla.polygons if p.normal.y * signo > 0.9)
    total = sum(a for _, a in cs); acc = 0.0
    for y, a in cs:
        acc += a
        if acc >= total / 2:
            return y
    return 0.0


y_fachada = plano(me, -1)
y_trasera = plano(me, +1)

# Origen: la fachada, sin lo que vuela y sin la planta baja, reflejada sobre el muro de atrás.
espejo = obj.copy(); espejo.data = me.copy(); espejo.name = "espejo"
sc.collection.objects.link(espejo)
bm = bmesh.new(); bm.from_mesh(espejo.data)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, corte), plane_no=(0, 0, -1), clear_outer=True)
fuera = [f for f in bm.faces if min(v.co.y for v in f.verts) < y_fachada - VUELO or f.calc_center_median().y > y_fachada + 0.6]
bmesh.ops.delete(bm, geom=fuera, context="FACES")
for v in bm.verts:
    v.co.y = y_trasera + (y_fachada - v.co.y)   # la fachada cae justo en el plano del muro de atrás
bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
bm.to_mesh(espejo.data); bm.free()

# Destino: las caras del muro de atrás hornean en la imagen de color; el resto, en una imagen que se tira.
tirar = bpy.data.images.new("tirar", 64, 64, alpha=False)


def mat_destino(nombre, imagen):
    m = bpy.data.materials.new(nombre); m.use_nodes = True
    n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = imagen
    for x in m.node_tree.nodes:
        x.select = False
    n.select = True; m.node_tree.nodes.active = n
    return m


# Se hornea en una imagen aparte, toda de un color que no existe en la casa, para saber después qué píxeles ha
# pintado el horneado y cuáles no (y copiar solo los pintados sobre la textura de color).
MARCA = (1.0, 0.0, 1.0, 1.0)
horneado = bpy.data.images.new("horneado", img.size[0], img.size[1], alpha=False)
horneado.pixels = list(MARCA) * (img.size[0] * img.size[1])
me.materials.clear()
me.materials.append(mat_destino("trasera", horneado))
me.materials.append(mat_destino("tirar", tirar))
traseras = 0
for p in me.polygons:
    es = p.normal.y > 0.8 and abs(p.center.y - y_trasera) < 0.2
    p.material_index = 0 if es else 1
    traseras += es

sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = 1
bake = sc.render.bake
bake.use_selected_to_active = True
bake.use_pass_direct = False; bake.use_pass_indirect = False; bake.use_pass_color = True
# Margen: el muro de atrás está repartido en varias islas de UV. Sin margen, los píxeles del borde de cada isla se
# quedaban con el color viejo del muro y salían rayas claras cruzando las ventanas por las costuras.
bake.margin = 4
bake.margin_type = "EXTEND"
bake.use_clear = False   # la imagen tiene que conservar la marca donde no se pinta
bake.cage_extrusion = 0.5
bake.max_ray_distance = 1.0
bpy.ops.object.select_all(action="DESELECT")
espejo.select_set(True); obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.bake(type="DIFFUSE")

# Solo lo pintado pasa a la textura: donde el rayo no encontró fachada (por debajo del corte) se queda el muro.
w, h = img.size
nuevo = np.array(horneado.pixels[:], dtype=np.float32).reshape(h, w, 4)
viejo = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, -1)
pintado = np.abs(nuevo[..., :3] - np.array(MARCA[:3], dtype=np.float32)).max(-1) > 0.02
viejo[..., :3][pintado] = nuevo[..., :3][pintado]
img.pixels = viejo.ravel()
print(f"VALDARA_RETOCAR {name}: {int(pintado.sum())} pixeles pintados de {w * h}")
img.filepath_raw = os.path.join(carpeta, name + "_Grande_Color.png")
img.file_format = "PNG"
img.save()
print(f"VALDARA_RETOCAR {name}: trasera con {traseras} caras, fachada copiada desde {corte} m (fachada y={y_fachada:.2f}, trasera y={y_trasera:.2f})")
