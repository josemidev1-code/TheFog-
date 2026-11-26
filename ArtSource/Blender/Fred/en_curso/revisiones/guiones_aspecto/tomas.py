"""Tomas de revisión de Fred: primeros planos con la luz y el material que se pidan, para comparar la malla ligera
con la referencia (Fred_media) desde las mismas cámaras. No guarda el .blend.

  blender -b --factory-startup --disable-autoexec <archivo.blend> -P tomas.py -- <carpeta_salida> <prefijo> --objeto N
          --trabajos "modo:luz:toma1,toma2;modo:luz:todas" [--res 640] [--muestras 24] [--rugosidad X]

modo:
  tal       el material como viene (color + relieve)
  albedo    solo el color base, como emisión (sin luz): compara el horneado del color sin que estorbe el sombreado
  arcilla   gris mate con el mapa de relieve: enseña los errores del relieve
  geo       gris mate SIN mapa de relieve: enseña la malla desnuda (facetas, aristas vivas)
  rug, metal  la rugosidad o el metal del material (textura o constante) como emisión, sin gestión de color
  normal    la normal de sombreado (con el relieve) en espacio de mundo codificada como color (n*0.5+0.5), sin gestión
            de color: sirve para medir el ángulo entre la normal de la ligera y la de la referencia píxel a píxel
luz (de dónde viene el sol; con luz de ambiente floja para que haya contraste):
  frente (la de vistas.py), lado_d, lado_i, atras, cenital, abajo
tomas: ver TOMAS más abajo; «todas» son todas.

Cada toma sale en <carpeta_salida>/<prefijo>_<modo>_<luz>_<toma>.png, con fondo transparente (el alfa es la silueta).
Convenio: Fred mira a -Y, su derecha es -X, Z arriba.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out, prefijo = os.path.abspath(argv[0]), argv[1]


def opcion(nombre, defecto=None):
    return argv[argv.index(nombre) + 1] if nombre in argv else defecto


OBJETO = opcion("--objeto")
RES = int(opcion("--res", "640"))
MUESTRAS = int(opcion("--muestras", "24"))
RUGOSIDAD = float(opcion("--rugosidad")) if opcion("--rugosidad") is not None else None
TRABAJOS = [t.split(":") for t in opcion("--trabajos", "tal:frente:todas").split(";") if t]
os.makedirs(out, exist_ok=True)

# nombre: (desde dónde mira la cámara, centro, metros que caben, [distancia del plano de corte al centro o None])
TOMAS = {
    "cuerpo_frente": ((0, -1, 0), (0, 0, 0.89), 1.92, None),
    "cuerpo_3c": ((-0.75, -1, 0.12), (0, 0, 0.89), 1.92, None),
    "cuerpo_der": ((-1, 0, 0), (0, 0, 0.89), 1.92, None),
    "cuerpo_espalda": ((0, 1, 0), (0, 0, 0.89), 1.92, None),
    "cuerpo_izq": ((1, 0, 0), (0, 0, 0.89), 1.92, None),
    "cabeza_frente": ((0, -1, 0), (0, 0, 1.60), 0.40, None),
    "cabeza_3c_d": ((-0.8, -1, 0.1), (0, 0, 1.60), 0.40, None),
    "cabeza_3c_i": ((0.8, -1, 0.1), (0, 0, 1.60), 0.40, None),
    "cabeza_der": ((-1, 0, 0), (0, 0, 1.60), 0.40, None),
    "cabeza_izq": ((1, 0, 0), (0, 0, 1.60), 0.40, None),
    "cabeza_atras": ((0, 1, 0), (0, 0, 1.60), 0.40, None),
    "cabeza_arriba": ((0, -0.35, 1), (0, 0, 1.66), 0.40, None),
    "torso_frente": ((0, -1, 0), (0, 0, 1.18), 0.80, None),
    "torso_espalda": ((0, 1, 0), (0, 0, 1.18), 0.80, None),
    "torso_der": ((-1, 0, 0), (0, 0, 1.18), 0.80, None),
    "torso_izq": ((1, 0, 0), (0, 0, 1.18), 0.80, None),
    "hombros_arriba": ((0, -0.3, 1), (0, 0, 1.40), 1.00, None),
    "mano_d_frente": ((0, -1, 0), (-0.40, 0, 0.80), 0.30, None),
    "mano_d_fuera": ((-1, -0.2, 0.1), (-0.40, 0, 0.80), 0.30, None),
    "mano_d_dentro": ((1, -0.2, 0.1), (-0.40, 0, 0.80), 0.30, 0.10),
    "mano_d_atras": ((0, 1, 0), (-0.40, 0, 0.80), 0.30, None),
    "mano_d_abajo": ((0, -0.3, -1), (-0.40, 0, 0.78), 0.30, None),
    "mano_i_frente": ((0, -1, 0), (0.40, 0, 0.80), 0.30, None),
    "mano_i_fuera": ((1, -0.2, 0.1), (0.40, 0, 0.80), 0.30, None),
    "mano_i_dentro": ((-1, -0.2, 0.1), (0.40, 0, 0.80), 0.30, 0.10),
    "mano_i_atras": ((0, 1, 0), (0.40, 0, 0.80), 0.30, None),
    "piernas_frente": ((0, -1, 0), (0, 0, 0.47), 1.00, None),
    "piernas_atras": ((0, 1, 0), (0, 0, 0.47), 1.00, None),
    "pies_frente": ((0, -1, 0.3), (0, 0, 0.10), 0.62, None),
    "pies_arriba": ((0, -0.2, 1), (0, 0, 0.10), 0.62, None),
    "pies_atras": ((0, 1, 0.3), (0, 0, 0.10), 0.62, None),
    "pies_der": ((-1, 0, 0.2), (0, 0, 0.10), 0.62, None),
    "pies_izq": ((1, 0, 0.2), (0, 0, 0.10), 0.62, None),
    "pies_abajo": ((0, -0.2, -1), (0, 0, 0.05), 0.62, None),
    "entrepierna_abajo": ((0, -0.6, -1), (0, 0, 0.72), 0.90, None),
    "axila_d": ((-0.25, -1, -0.7), (-0.22, 0, 1.15), 0.50, None),
    "axila_i": ((0.25, -1, -0.7), (0.22, 0, 1.15), 0.50, None),
    "cuerpo_abajo": ((0, -0.15, -1), (0, 0, 0.9), 1.10, None),
    "cuerpo_arriba": ((0, -0.15, 1), (0, 0, 0.9), 1.10, None),
}
# luz: lista de (de dónde viene, fuerza) y fuerza del ambiente
LUCES = {
    "frente": None,   # la de vistas.py
    "lado_d": ([((-1, -0.25, 0.35), 3.2)], 0.30),
    "lado_i": ([((1, -0.25, 0.35), 3.2)], 0.30),
    "atras": ([((0.35, 1, 0.6), 3.2)], 0.30),
    "cenital": ([((0, -0.2, 1), 3.2)], 0.30),
    "abajo": ([((0, -0.5, -1), 3.2)], 0.30),
}

sc = bpy.context.scene
mallas = [o for o in bpy.data.objects if o.type == "MESH" and (OBJETO is None or o.name == OBJETO)]
assert mallas, "no hay malla"
for o in bpy.data.objects:
    if o not in mallas:
        o.hide_render = True
ob = mallas[0]
mat0 = ob.data.materials[0]

mundo = bpy.data.worlds.new("tomas"); mundo.use_nodes = True
fondo = next(n for n in mundo.node_tree.nodes if n.type == "BACKGROUND")
fondo.inputs["Color"].default_value = (0.42, 0.44, 0.47, 1.0)
sc.world = mundo

sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"; sc.cycles.samples = MUESTRAS; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 2
sc.render.use_persistent_data = True
sc.render.film_transparent = True
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
sc.render.resolution_x = RES; sc.render.resolution_y = RES; sc.render.resolution_percentage = 100

cam = bpy.data.objects.new("cam_tomas", bpy.data.cameras.new("cam_tomas"))
sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.clip_end = 50.0

soles = []


def pon_luz(nombre):
    """Quita los soles que hubiera y pone los de la luz pedida."""
    for s in soles:
        bpy.data.objects.remove(s)
    soles.clear()
    if LUCES[nombre] is None:
        fondo.inputs["Strength"].default_value = 0.9
        for giro, fuerza in (((math.radians(55), 0.0, math.radians(-35)), 2.6), ((math.radians(60), 0.0, math.radians(150)), 1.4)):
            luz = bpy.data.lights.new("sol", "SUN"); luz.energy = fuerza; luz.angle = math.radians(8)
            o = bpy.data.objects.new("sol", luz); sc.collection.objects.link(o); o.rotation_euler = giro; soles.append(o)
        return
    lista, ambiente = LUCES[nombre]
    fondo.inputs["Strength"].default_value = ambiente
    for desde, fuerza in lista:
        luz = bpy.data.lights.new("sol", "SUN"); luz.energy = fuerza; luz.angle = math.radians(4)
        o = bpy.data.objects.new("sol", luz); sc.collection.objects.link(o)
        # El sol alumbra por su -Z local: se apunta en sentido contrario a «desde».
        o.rotation_euler = (-Vector(desde).normalized()).to_track_quat("-Z", "Y").to_euler(); soles.append(o)


def pon_modo(modo):
    """Devuelve una copia del material preparada para ese modo y la asigna a la malla."""
    m = mat0.copy(); ob.data.materials[0] = m
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    salida = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL" and n.is_active_output)
    color = bsdf.inputs["Base Color"].links[0].from_socket
    relieve = bsdf.inputs["Normal"].links[0].from_socket if bsdf.inputs["Normal"].is_linked else None
    vista = "Standard"
    if modo == "albedo":
        em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(color, em.inputs["Color"]); nt.links.new(em.outputs[0], salida.inputs["Surface"])
    elif modo in ("arcilla", "geo"):
        b2 = nt.nodes.new("ShaderNodeBsdfPrincipled")
        b2.inputs["Base Color"].default_value = (0.55, 0.55, 0.55, 1.0); b2.inputs["Roughness"].default_value = 0.6
        if modo == "arcilla" and relieve is not None:
            nt.links.new(relieve, b2.inputs["Normal"])
        nt.links.new(b2.outputs[0], salida.inputs["Surface"])
    elif modo in ("rug", "metal"):
        # Solo para la referencia: la textura de rugosidad o de metal del original, como emisión y sin gestión de color.
        origen = bsdf.inputs["Roughness" if modo == "rug" else "Metallic"]
        em = nt.nodes.new("ShaderNodeEmission")
        if origen.is_linked:
            nt.links.new(origen.links[0].from_socket, em.inputs["Color"])
        else:
            em.inputs["Color"].default_value = (origen.default_value,) * 3 + (1.0,)
        nt.links.new(em.outputs[0], salida.inputs["Surface"])
        vista = "Raw"
    elif modo == "normal":
        vm = nt.nodes.new("ShaderNodeVectorMath"); vm.operation = "MULTIPLY_ADD"
        vm.inputs[1].default_value = (0.5, 0.5, 0.5); vm.inputs[2].default_value = (0.5, 0.5, 0.5)
        if relieve is not None:
            nt.links.new(relieve, vm.inputs[0])
        else:
            g = nt.nodes.new("ShaderNodeNewGeometry"); nt.links.new(g.outputs["Normal"], vm.inputs[0])
        em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(vm.outputs["Vector"], em.inputs["Color"]); nt.links.new(em.outputs[0], salida.inputs["Surface"])
        vista = "Raw"
    if modo == "tal" and RUGOSIDAD is not None:
        # Prueba: rugosidad constante distinta de la del material (para ver cuánto pesa en el brillo medio).
        for l in list(bsdf.inputs["Roughness"].links):
            nt.links.remove(l)
        bsdf.inputs["Roughness"].default_value = RUGOSIDAD
    try:
        sc.view_settings.view_transform = vista
    except TypeError as e:
        print("[tomas] vista no valida:", e)
    sc.render.dither_intensity = 0.0 if modo == "normal" else 1.0
    return m


for modo, luz, lista in TRABAJOS:
    nombres = list(TOMAS) if lista == "todas" else lista.split(",")
    pon_luz(luz)
    m = pon_modo(modo)
    for nombre in nombres:
        desde, centro, escala, corte = TOMAS[nombre]
        d = Vector(desde).normalized()
        cam.location = Vector(centro) + d * 8.0
        cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
        cam.data.ortho_scale = escala
        cam.data.clip_start = 0.01 if corte is None else 8.0 - corte
        sc.render.filepath = os.path.join(out, "%s_%s_%s_%s.png" % (prefijo, modo, luz, nombre))
        bpy.ops.render.render(write_still=True)
    ob.data.materials[0] = mat0
    bpy.data.materials.remove(m)
    print("[tomas] %s %s %s: %d tomas" % (prefijo, modo, luz, len(nombres)), flush=True)
print("[tomas] hecho", flush=True)
