"""Interruptor antiguo de superficie (baquelita, redondo, con palanca), para la pared junto a la puerta del cuartel.

  blender -b --factory-startup -P tools/bosque_interruptor.py -- <carpeta_salida>

Sale <carpeta>/interruptor.gltf (+ .bin). 8 cm de diámetro y 4 de fondo. Convención de los modelos de pared del
constructor: el origen es el centro de la cara que toca la pared y el frente mira a -X de Unity (aquí, +X de Blender).
Provisional hecho en Blender: si Josemi hace el suyo en Tripo (Assets/Models/Retro/Tripo/interruptor/), el constructor
usa ese.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nombre, color, rugosidad):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Roughness"].default_value = rugosidad
    b.inputs["Metallic"].default_value = 0.0
    return m


baquelita = material("Interruptor_Baquelita", (0.075, 0.052, 0.040), 0.55)
laton = material("Interruptor_Laton", (0.33, 0.25, 0.12), 0.6)

bm = bmesh.new()
EJE_X = Matrix.Rotation(math.radians(90.0), 4, "Y")   # los cilindros nacen a lo largo de Z: se tumban hacia +X


def cilindro(r1, r2, x0, x1, lados, mat, y=0.0, z=0.0):
    """Tronco de cono a lo largo de X entre x0 (radio r1) y x1 (radio r2)."""
    geo = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=lados, radius1=r1, radius2=r2, depth=x1 - x0)
    for v in geo["verts"]:
        v.co = EJE_X @ v.co + Vector(((x0 + x1) * 0.5, y, z))
    caras = set()
    for v in geo["verts"]:
        caras.update(v.link_faces)
    for f in caras:
        f.material_index = mat


# Zócalo, cuerpo y tapa abombada.
cilindro(0.040, 0.040, 0.000, 0.006, 16, 0)
cilindro(0.036, 0.033, 0.006, 0.024, 16, 0)
cilindro(0.033, 0.020, 0.024, 0.032, 16, 0)
# Casquillo de latón y palanca (hacia arriba: apagado).
cilindro(0.0085, 0.0075, 0.032, 0.036, 8, 1)
geo = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.0045, radius2=0.0032, depth=0.022)
giro = Matrix.Rotation(math.radians(55.0), 4, "Y")    # palanca inclinada hacia fuera y hacia arriba
for v in geo["verts"]:
    v.co = giro @ (v.co + Vector((0, 0, 0.011))) + Vector((0.034, 0.0, 0.0))
caras = set()
for v in geo["verts"]:
    caras.update(v.link_faces)
for f in caras:
    f.material_index = 1
# Dos tornillos de latón en el zócalo.
for z in (0.031, -0.031):
    cilindro(0.0035, 0.0035, 0.006, 0.008, 6, 1, z=z * 0.0, y=z)

bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("interruptor")
bm.to_mesh(me)
bm.free()
me.materials.append(baquelita)
me.materials.append(laton)
ob = bpy.data.objects.new("interruptor", me)
bpy.context.scene.collection.objects.link(ob)
for p in me.polygons:
    p.use_smooth = False

bpy.ops.object.select_all(action="DESELECT")
ob.select_set(True)
bpy.context.view_layer.objects.active = ob
bpy.ops.export_scene.gltf(filepath=os.path.join(out, "interruptor.gltf"), export_format="GLTF_SEPARATE",
                          use_selection=True, export_yup=True, export_apply=True)
print("[interruptor] hecho: %d triángulos" % sum(len(p.vertices) - 2 for p in me.polygons))
