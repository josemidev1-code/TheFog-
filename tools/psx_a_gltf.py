"""Pasa modelos .glb de un pack PSX a .gltf con solo la textura de color (sin relieve ni emisión), para que les
alcance el ajuste retro de texturas del proyecto (filtro de punto). Conserva la jerarquía: las puertas siguen siendo
hijas del mueble, con el origen en la bisagra, y se pueden abrir por código.

  blender -b --factory-startup -P tools/psx_a_gltf.py -- <carpeta_salida> <modelo.glb> [<modelo.glb> ...]

Sale <carpeta_salida>/<nombre>/<nombre>.gltf + .bin + <nombre>_Color[N].png. No escala ni mueve nada.
"""
import os
import sys

import bpy

a = sys.argv[sys.argv.index("--") + 1:]
salida = os.path.abspath(a[0])
for src in a[1:]:
    name = os.path.splitext(os.path.basename(src))[0]
    out_dir = os.path.join(salida, name)
    os.makedirs(out_dir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.abspath(src))
    hechas, n = {}, 0
    for m in list(bpy.data.materials):
        if not m.use_nodes:
            continue
        nt = m.node_tree
        bsdf = next((x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            continue
        img, alfa = None, False
        if bsdf.inputs["Base Color"].is_linked:
            nodo = bsdf.inputs["Base Color"].links[0].from_node
            while nodo is not None and nodo.type != "TEX_IMAGE":
                nodo = next((i.links[0].from_node for i in nodo.inputs if i.is_linked), None)
            img = nodo.image if nodo is not None else None
            alfa = bsdf.inputs["Alpha"].is_linked
        color = tuple(bsdf.inputs["Base Color"].default_value)
        for x in list(nt.nodes):
            if x != bsdf and x.type != "OUTPUT_MATERIAL":
                nt.nodes.remove(x)
        bsdf.inputs["Roughness"].default_value = 0.9
        bsdf.inputs["Metallic"].default_value = 0.0
        bsdf.inputs["Emission Strength"].default_value = 0.0
        if img is not None:
            if img.name not in hechas:
                archivo = name + "_Color" + (str(n) if n else "") + ".png"
                img.filepath_raw = os.path.join(out_dir, archivo)
                img.file_format = "PNG"
                img.save()
                hechas[img.name] = img
                img.name = archivo[:-4]
                n += 1
            t = nt.nodes.new("ShaderNodeTexImage")
            t.image = img
            t.interpolation = "Closest"
            nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
            if alfa:
                nt.links.new(t.outputs["Alpha"], bsdf.inputs["Alpha"])
        else:
            bsdf.inputs["Base Color"].default_value = color
    bpy.ops.export_scene.gltf(filepath=os.path.join(out_dir, name + ".gltf"), export_format="GLTF_SEPARATE", export_yup=True,
                              export_apply=False, export_tangents=False, export_image_format="AUTO", export_keep_originals=True)
    print("PSX %-18s %d texturas" % (name, n))
