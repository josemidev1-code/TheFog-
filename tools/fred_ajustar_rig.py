"""Ajusta el esqueleto de partida de Fred a su cuerpo: lleva cada hueso a las marcas medidas sobre la malla.

- Abre el esqueleto de partida (armature "Fred_Rig", 20 huesos, sin malla) y, en modo edición, pone la cabeza y la
  cola de cada hueso donde dice marcas.json (metros; Z arriba; Fred mira a -Y; su derecha es -X).
- Conserva nombres, jerarquía, use_connect = False y use_deform de cada hueso.
- Conserva el giro propio (roll) lo mejor posible: antes de mover se guarda el eje Z de cada hueso y después se
  alinea el giro con ese vector (EditBone.align_roll). Así los ejes de doblado de codos y rodillas siguen mirando
  hacia donde miraban.
- Deja el armature en el origen, sin giro ni escala, y renombra objeto y datos a "Fred_Rig".
- Guarda solo el armature (quita cualquier otro objeto o colección vacía que hubiera).

Uso:
  blender -b --factory-startup <Fred_Rig.blend> -P tools/fred_ajustar_rig.py -- <Fred_marcas.json> <Fred_Rig_Ajustado.blend>

marcas.json:
  { "unidades": "...",
    "huesos": { "hips": {"cabeza": [x, y, z], "cola": [x, y, z]}, ... },
    "extras": { ... } }          # los extras no se usan aquí (nudillos, puntas de los dedos, entrepierna)
"""
import json
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
ruta_marcas, salida = os.path.abspath(argv[0]), os.path.abspath(argv[1])
with open(ruta_marcas, encoding="utf-8") as fh:
    marcas = json.load(fh)["huesos"]

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")

# El armature, en el origen y sin giro ni escala: las marcas están en coordenadas de mundo y así valen tal cual.
arm.parent = None
arm.matrix_world = Matrix.Identity(4)
arm.data.pose_position = "REST"

# Cada hueso del esqueleto tiene que tener su marca, y no puede sobrar ninguna (un nombre mal escrito no debe pasar).
nombres = {b.name for b in arm.data.bones}
faltan, sobran = sorted(nombres - set(marcas)), sorted(set(marcas) - nombres)
if faltan or sobran:
    raise SystemExit("[ajustar] ERROR: huesos sin marca %s; marcas sin hueso %s" % (faltan, sobran))

bpy.context.view_layer.objects.active = arm
arm.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
huesos = arm.data.edit_bones

# Estado de partida: eje Z (para el giro), padre, conexión y si deforma.
antes = {b.name: dict(z=b.z_axis.copy(), padre=b.parent.name if b.parent else None, deforma=b.use_deform) for b in huesos}

# Primero se sueltan todos (use_connect = False) para que mover un hueso no arrastre la cabeza de sus hijos.
for b in huesos:
    b.use_connect = False
for nombre, m in marcas.items():
    b = huesos[nombre]
    b.head = Vector(m["cabeza"])
    b.tail = Vector(m["cola"])
    if b.length < 1e-4:
        raise SystemExit("[ajustar] ERROR: el hueso %s queda sin longitud" % nombre)
# Giro propio: el eje Z de cada hueso, lo más parecido posible al que tenía.
for b in huesos:
    b.align_roll(antes[b.name]["z"])

# Comprobación: jerarquía, conexión y deformación intactas; cuánto se ha desviado el eje Z de cada hueso.
errores = []
for b in huesos:
    a = antes[b.name]
    if (b.parent.name if b.parent else None) != a["padre"]:
        errores.append("%s: ha cambiado de padre" % b.name)
    if b.use_connect:
        errores.append("%s: ha quedado conectado" % b.name)
    if b.use_deform != a["deforma"]:
        errores.append("%s: ha cambiado use_deform" % b.name)
    m = marcas[b.name]
    if (b.head - Vector(m["cabeza"])).length > 1e-5 or (b.tail - Vector(m["cola"])).length > 1e-5:
        errores.append("%s: no ha quedado en su marca" % b.name)
    ang = math.degrees(a["z"].angle(b.z_axis))
    print("[ajustar] %-12s cabeza (%+.4f %+.4f %+.4f) cola (%+.4f %+.4f %+.4f) largo %.4f  eje Z desviado %.1f grados" % (
        b.name, *b.head, *b.tail, b.length, ang))
bpy.ops.object.mode_set(mode="OBJECT")
if errores:
    raise SystemExit("[ajustar] ERROR: " + "; ".join(errores))

arm.data.pose_position = "POSE"
arm.name = "Fred_Rig"
arm.data.name = "Fred_Rig"

# Solo el armature: fuera cualquier otro objeto y las colecciones vacías.
for o in list(bpy.data.objects):
    if o != arm:
        bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections):
    if not c.all_objects:
        bpy.data.collections.remove(c)
bpy.ops.outliner.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)

bpy.ops.wm.save_as_mainfile(filepath=salida, check_existing=False)
print("[ajustar] %d huesos ajustados; guardado %s" % (len(arm.data.bones), salida))
