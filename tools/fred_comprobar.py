"""Comprueba cómo dobla Fred con sus pesos: caras que se cruzan y triángulos estirados, fotograma a fotograma.

  blender -b --factory-startup --disable-autoexec <Fred.blend> -P tools/fred_comprobar.py -- [Accion:fotograma ...]

Solo lee. <Fred.blend> es el archivo de trabajo, ya con las acciones de tools/fred_animaciones.py. Sin argumentos
repasa los fotogramas que más exigen a la malla en cada acción. Para cada uno escribe una línea «[comprobar]» con:
  cruces     pares de caras que se atraviesan y no comparten vértice (en reposo, 0), y por dónde cae la mayoría;
  estira     cuántos triángulos crecen a más del doble o encogen a menos de un tercio de su superficie;
  suelo      la altura del punto más bajo de la malla (los pies deben quedar en 0).
Las imágenes se sacan aparte con tools/fred_vistas.py (--accion y --fotograma).
"""
import sys

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PASES = [a.split(":") for a in args] or [
    ["Fred_Parado", "1"], ["Fred_Andar", "1"], ["Fred_Andar", "5"], ["Fred_Andar", "9"], ["Fred_Andar", "13"],
    ["Fred_Andar", "17"], ["Fred_Andar", "21"], ["Fred_Andar", "25"], ["Fred_Andar", "29"],
    ["Fred_Llamar", "10"], ["Fred_Llamar", "20"], ["Fred_Llamar", "27"], ["Fred_Llamar", "33"], ["Fred_Llamar", "50"],
    ["Fred_Esperar", "1"], ["Fred_Esperar", "60"], ["Fred_Esperar", "120"], ["Fred_Esperar", "180"]]

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
malla = next(o for o in bpy.data.objects if o.type == "MESH" and o.name == "Fred")
tris = [tuple(p.vertices) for p in malla.data.polygons]
T = np.array(tris)


def medir():
    ev = malla.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m = ev.to_mesh()
    co = np.empty(len(m.vertices) * 3)
    m.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    ev.to_mesh_clear()
    return co


def areas(co):
    return 0.5 * np.linalg.norm(np.cross(co[T[:, 1]] - co[T[:, 0]], co[T[:, 2]] - co[T[:, 0]]), axis=1)


arm.data.pose_position = "REST"
bpy.context.view_layer.update()
reposo = areas(medir())
arm.data.pose_position = "POSE"
if arm.animation_data is None:
    arm.animation_data_create()

for nombre, fot in PASES:
    accion = bpy.data.actions.get(nombre)
    if accion is None:
        print("[comprobar] falta la acción %s" % nombre)
        continue
    arm.animation_data.action = accion
    if hasattr(arm.animation_data, "action_slot") and accion.slots:
        arm.animation_data.action_slot = accion.slots[0]
    bpy.context.scene.frame_set(int(fot))
    co = medir()
    arbol = BVHTree.FromPolygons([tuple(c) for c in co], tris, epsilon=0.0)
    pares = [(a, b) for a, b in arbol.overlap(arbol) if a < b and not set(tris[a]) & set(tris[b])]
    donde = ""
    if pares:
        centros = np.array([co[list(tris[a])].mean(0) for a, _ in pares])
        donde = " hacia (%.2f, %.2f, %.2f)" % tuple(np.median(centros, axis=0))
        zonas = {}
        for c in centros:
            clave = ("der" if c[0] < -0.03 else "izq" if c[0] > 0.03 else "centro") + (
                " pie" if c[2] < 0.2 else " pierna" if c[2] < 0.8 else " cadera" if c[2] < 1.0 else
                " mano/costado" if c[2] < 1.12 else " axila/hombro" if c[2] < 1.45 else " cuello/cabeza")
            zonas[clave] = zonas.get(clave, 0) + 1
        donde += " " + ", ".join("%s %d" % kv for kv in sorted(zonas.items(), key=lambda kv: -kv[1]))
    razon = areas(co) / np.maximum(reposo, 1e-12)
    print("[comprobar] %-13s f%-3s cruces %3d%s | estira >2x %d, <1/3 %d (máx %.1fx) | suelo %.3f" % (
        nombre, fot, len(pares), donde, int((razon > 2.0).sum()), int((razon < 1 / 3).sum()), razon.max(), co[:, 2].min()))
