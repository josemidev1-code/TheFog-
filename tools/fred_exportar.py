"""Exporta el personaje de Fred (esqueleto + malla con pesos + animaciones) a FBX para Unity.

  blender -b <Fred.blend> -P tools/fred_exportar.py -- <Fred.fbx>

<Fred.blend> es el archivo de trabajo: el esqueleto de Fred_Rig.blend, la malla de Fred ya enlazada (modificador
Armature y grupos de vértices) y las cuatro acciones de tools/fred_animaciones.py (Fred_Andar, Fred_Parado,
Fred_Llamar, Fred_Esperar). Si faltan las acciones, se le pasa antes fred_animaciones.py.

Sale en metros, con la raíz en el suelo y Fred mirando a +Z de Unity (en Blender mira a -Y). Solo huesos de deformar,
sin huesos de punta, una toma por acción. En Unity lo prepara THE FOG → Fred → 1. Preparar personaje
(Assets/Editor/Entorno/FredPersonaje.cs): Avatar humanoide propio, bucles, los dos eventos «Golpe» y el prefab.

El puño (9/12/2026). Si la malla trae la forma «Puno» (tools/fred_puno.py), Blender exporta SIEMPRE una curva de esa
forma en cada toma. Hasta esa fecha salía fijada a 0 en las cuatro, y en Unity el Animator la aplicaba en cada
fotograma: Fred llamaba con la mano abierta aunque el juego le cerrara el puño (ver FredLlegada.LateUpdate). Ahora la
toma «Fred_Llamar» lleva el puño de verdad: se cierra al levantar el brazo, aguanta los dos golpes y se abre al
bajarlo (PUNO_EN_LA_TOMA). Las otras tres siguen a 0, que es lo suyo. Para que el exportador lo recoja, cada acción
anima una propiedad «puno» del esqueleto y la forma la sigue con un controlador («driver») sin Python.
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

# El puño dentro de las tomas: (fotograma, cerrado de 0 a 1). Los golpes de Fred_Llamar son los fotogramas 20 y 33.
PUNO_EN_LA_TOMA = {"Fred_Llamar": [(0, 0.0), (3, 0.0), (12, 1.0), (45, 1.0), (58, 0.0), (66, 0.0)]}
forma = next((m.data.shape_keys.key_blocks.get("Puno") for m in mallas if m.data.shape_keys), None)
if forma is None:
    print("[fred] AVISO: la malla no trae la forma «Puno»: Fred llamará con la mano abierta (pasa antes tools/fred_puno.py)")
else:
    forma.value = 0.0
    arm["puno"] = 0.0
    arm.id_properties_ui("puno").update(min=0.0, max=1.0)
    for a in acciones:
        arm.animation_data.action = a
        if hasattr(arm.animation_data, "action_slot") and a.slots:
            arm.animation_data.action_slot = a.slots[0]
        for bolsa in [cb for capa in a.layers for tira_ in capa.strips for cb in tira_.channelbags]:   # si se exporta dos veces
            for fc in [fc for fc in bolsa.fcurves if fc.data_path == '["puno"]']:
                bolsa.fcurves.remove(fc)
        claves = PUNO_EN_LA_TOMA.get(a.name, [(int(a.frame_range[0]), 0.0), (int(a.frame_range[1]), 0.0)])
        for fotograma, valor in claves:
            arm["puno"] = valor
            arm.keyframe_insert('["puno"]', frame=fotograma)
    arm["puno"] = 0.0
    claves_forma = forma.id_data
    if claves_forma.animation_data:
        for d in list(claves_forma.animation_data.drivers):
            if d.data_path == 'key_blocks["Puno"].value':
                claves_forma.animation_data.drivers.remove(d)
    curva = forma.driver_add("value")
    curva.driver.type = "SUM"                       # suma de una sola variable: no necesita Python (--disable-autoexec)
    var = curva.driver.variables.new()
    var.name, var.type = "puno", "SINGLE_PROP"
    var.targets[0].id = arm
    var.targets[0].data_path = '["puno"]'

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
print("[fred] puño en las tomas: %s" % ("Fred_Llamar lo cierra del fotograma %d al %d y lo abre del %d al %d; las demás, abierto"
      % tuple(PUNO_EN_LA_TOMA["Fred_Llamar"][i][0] for i in (1, 2, 3, 4)) if forma is not None else "no hay forma «Puno»"))
print("[fred] exportado %s: %d huesos, %d mallas (%d triángulos), acciones: %s" % (
    destino, len(arm.data.bones), len(mallas),
    sum(sum(len(p.vertices) - 2 for p in m.data.polygons) for m in mallas),
    ", ".join("%s %d f" % (a.name, int(a.frame_range[1] - a.frame_range[0])) for a in sorted(acciones, key=lambda x: x.name))))
