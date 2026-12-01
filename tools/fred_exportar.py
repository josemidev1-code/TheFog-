"""Exporta el personaje de Fred (esqueleto + malla con pesos + animaciones) a FBX para Unity.

  blender -b <Fred.blend> -P tools/fred_exportar.py -- <Fred.fbx>

<Fred.blend> es el archivo de trabajo: el esqueleto de Fred_Rig.blend, la malla de Fred ya enlazada (modificador
Armature y grupos de vértices) y las cuatro acciones de tools/fred_animaciones.py (Fred_Andar, Fred_Parado,
Fred_Llamar, Fred_Esperar). Si faltan las acciones, se le pasa antes fred_animaciones.py.

Sale en metros, con la raíz en el suelo y Fred mirando a +Z de Unity (en Blender mira a -Y). Solo huesos de deformar,
sin huesos de punta, una toma por acción. En Unity lo prepara THE FOG → Fred → 1. Preparar personaje
(Assets/Editor/Entorno/FredPersonaje.cs): Avatar humanoide propio, bucles, los dos eventos «Golpe» y el prefab.
"""
import os
import shutil
import sys

import bpy

destino = sys.argv[sys.argv.index("--") + 1]
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mallas = [o for o in bpy.data.objects if o.type == "MESH" and not o.name.startswith("vista_")]
acciones = [a for a in bpy.data.actions if a.name.startswith("Fred_")]
if len(acciones) < 4:
    raise SystemExit("[fred] faltan acciones Fred_*: pasa antes tools/fred_animaciones.py")
if arm.animation_data is None:
    arm.animation_data_create()

# Transformaciones aplicadas: el armature y las mallas, sin giro ni escala.
bpy.ops.object.select_all(action="DESELECT")
for o in [arm] + mallas:
    o.hide_set(False)
    o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

# Cada acción, en una pista NLA propia: así el FBX lleva una toma por acción con su nombre y su duración.
arm.animation_data.action = None
for pista in list(arm.animation_data.nla_tracks):
    arm.animation_data.nla_tracks.remove(pista)
for a in sorted(acciones, key=lambda x: x.name):
    pista = arm.animation_data.nla_tracks.new()
    pista.name = a.name
    tira = pista.strips.new(a.name, int(a.frame_range[0]), a)
    tira.name = a.name

bpy.ops.export_scene.fbx(
    filepath=destino, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    use_armature_deform_only=True, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
    armature_nodetype="NULL", mesh_smooth_type="FACE", use_mesh_modifiers=False,   # sin aplicar modificadores: así salen las formas (el puño)
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
    path_mode="AUTO", embed_textures=False)
# Las texturas, al lado del FBX y con su nombre: es donde las busca FredPersonaje.cs para hacer el material.
for nombre in ("Fred_Color", "Fred_Normal"):
    imagen = bpy.data.images.get(nombre)
    if imagen is None:
        print("[fred] AVISO: el archivo no trae la imagen %s" % nombre)
        continue
    shutil.copyfile(bpy.path.abspath(imagen.filepath), os.path.join(os.path.dirname(os.path.abspath(destino)), nombre + ".png"))
print("[fred] exportado %s: %d huesos, %d mallas (%d triángulos), acciones: %s" % (
    destino, len(arm.data.bones), len(mallas),
    sum(sum(len(p.vertices) - 2 for p in m.data.polygons) for m in mallas),
    ", ".join("%s %d f" % (a.name, int(a.frame_range[1] - a.frame_range[0])) for a in sorted(acciones, key=lambda x: x.name))))
