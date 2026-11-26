"""Prueba de revisión: pone la rugosidad del material «Fred» a la media del original (0,68) EN MEMORIA, sin guardar.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P pre_rugosidad.py -P vistas.py -- <salida> <prefijo> ...

Se usa delante de vistas.py para ver cuánto de la diferencia con las vistas de referencia se debe solo a que el
material entregado lleva una rugosidad constante de 0,85 y el original una textura con media 0,68.
"""
import bpy

RUGOSIDAD = 0.68
for m in bpy.data.materials:
    if m.node_tree is None:
        continue
    for n in m.node_tree.nodes:
        if n.type == "BSDF_PRINCIPLED" and not n.inputs["Roughness"].is_linked:
            print("[pre_rugosidad] %s: %.2f -> %.2f" % (m.name, n.inputs["Roughness"].default_value, RUGOSIDAD))
            n.inputs["Roughness"].default_value = RUGOSIDAD
