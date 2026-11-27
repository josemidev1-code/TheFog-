"""Une la malla de juego de Fred a su esqueleto y le pone los pesos. Deja el archivo de trabajo Fred.blend.

  blender -b --factory-startup --disable-autoexec -P tools/fred_montar.py -- <Fred_Malla.blend> <Fred_Rig_Ajustado.blend> <Fred.blend>

Trae la malla «Fred» y el esqueleto «Fred_Rig» (20 huesos, sin clavículas ni dedos), los enlaza y guarda en
<Fred.blend>, con Fred_Color.png y Fred_Normal.png copiadas al lado y un pesos.json con el recuento. Después se le
pasan tools/fred_animaciones.py y tools/fred_exportar.py. No hay ningún paso a mano.

Cómo salen los pesos
  1. Pesos automáticos de Blender. De ellos solo se aprovecha UNA cosa: cuánto de cada vértice es de la cadera y
     cuánto de cada pierna (lo que cuesta acertar con reglas). Se suaviza y se le ponen topes.
  2. Lo demás del reparto entre tronco, brazos y piernas sale de reglas sobre las zonas de este modelo:
       · la piel de la mano va entera con la mano y el puño del jersey no lleva nada de mano: corte seco, porque al
         llamar la mano gira más de 100 grados dentro de la manga;
       · tronco y brazo se reparten en una rampa de 12 cm centrada en el plano de la sisa (no hay clavícula y la
         manga va pegada al tronco hasta la axila); por debajo de la axila, la manga suelta es toda del brazo y el
         costado y el faldón de la chaqueta no llevan brazo;
       · el faldón de la chaqueta (por encima de z = 0,84) lleva poco muslo: va con la cadera;
       · por debajo de la entrepierna todo es de la pierna; la cabeza y las botas no se mezclan con nada.
  3. Dentro de cada cadena el reparto es una rampa a lo largo del hueso, igual a los dos lados: cadera, columna, pecho,
     cuello y cabeza por alturas; brazo y antebrazo en 10 cm alrededor del codo; muslo y espinilla en 12 cm alrededor
     de la rodilla; espinilla y bota en la caña (la bota, rígida por debajo de z = 0,095); puntera en la base de los
     dedos.
  4. Como mucho cuatro huesos por vértice, pesos normalizados, nada sobre «root» y nada cruzado de lado.

Las medidas (alturas, planos) son las de este modelo: Fred de pie en el origen, pies en z = 0, mira a -Y, su derecha
es -X. Si cambia la malla hay que repasarlas; si solo cambia el esqueleto, no: las articulaciones se leen de él.
"""
import json
import os
import shutil
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
MALLA, RIG, SALIDA = [os.path.abspath(a) for a in argv[:3]]

TORSO = ["hips", "spine", "chest", "neck", "head"]
BRAZO = ["upper_arm", "forearm", "hand"]
PIERNA = ["thigh", "shin", "foot", "toe"]
Z_FALDON = 0.84        # bajo de la chaqueta
Z_ENTREPIERNA = 0.70   # por debajo, todo pierna
Z_BOTA = 0.095         # por debajo, bota rígida
Z_AXILA = 1.158        # por debajo, la manga va suelta del costado
MUSLO_EN_FALDON = 0.35
ANCHO_SISA = 0.12      # ancho de la rampa entre tronco y brazo, centrada en el plano de la sisa


def di(texto):
    print("[montar] " + texto, flush=True)


def S(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


def unit(v):
    return v / np.linalg.norm(v)


# ------------------------------------------------------------------------------------------- traer las dos piezas
bpy.ops.wm.read_factory_settings(use_empty=True)


def traer(ruta, nombre):
    with bpy.data.libraries.load(ruta, link=False) as (de, a):
        if nombre not in de.objects:
            raise SystemExit("[montar] %s no tiene el objeto «%s»" % (ruta, nombre))
        a.objects = [nombre]
    bpy.context.scene.collection.objects.link(a.objects[0])
    return a.objects[0]


arm = traer(RIG, "Fred_Rig")
malla = traer(MALLA, "Fred")
me = malla.data
os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=SALIDA)
for img in bpy.data.images:
    if img.name in ("Fred_Color", "Fred_Normal"):
        origen = os.path.join(os.path.dirname(MALLA), img.name + ".png")
        destino = os.path.join(os.path.dirname(SALIDA), img.name + ".png")
        if os.path.abspath(origen) != os.path.abspath(destino):
            shutil.copyfile(origen, destino)
        img.filepath = "//" + img.name + ".png"
        img.reload()

# ------------------------------------------------------------------------------------------- pesos automáticos
bpy.ops.object.select_all(action="DESELECT")
malla.select_set(True)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type="ARMATURE_AUTO")

huesos = [b.name for b in arm.data.bones]
col = {nombre: i for i, nombre in enumerate(huesos)}
n = len(me.vertices)
co = np.empty(n * 3)
me.vertices.foreach_get("co", co)
co = co.reshape(n, 3)
x, y, z = co[:, 0], co[:, 1], co[:, 2]
ne = len(me.edges)
ed = np.empty(ne * 2, dtype=np.int32)
me.edges.foreach_get("vertices", ed)
ed = ed.reshape(ne, 2)

W0 = np.zeros((n, len(huesos)))
nombre_grupo = {g.index: g.name for g in malla.vertex_groups}
for v in me.vertices:
    for g in v.groups:
        c = col.get(nombre_grupo[g.group])
        if c is not None:
            W0[v.index, c] = g.weight
W0[:, col["root"]] = 0.0
sin_calor = int((W0.sum(1) < 1e-6).sum())
cab = {b.name: np.array(b.head_local) for b in arm.data.bones}
cola = {b.name: np.array(b.tail_local) for b in arm.data.bones}


def dist_a_hueso(nombre):
    a, b = cab[nombre], cola[nombre]
    t = np.clip(((co - a) @ (b - a)) / ((b - a) @ (b - a)), 0.0, 1.0)
    return np.linalg.norm(co - (a + np.outer(t, b - a)), axis=1)


if sin_calor:
    # Los pesos automáticos fallan a veces en mallas cerradas con partes pegadas: reparto por cercanía al hueso.
    di("AVISO: %d vértices sin pesos automáticos; se reparten por cercanía a los huesos" % sin_calor)
    d = np.stack([dist_a_hueso(h) if h != "root" else np.full(n, 9.0) for h in huesos], axis=1)
    cerca = np.exp(-(d - d.min(1, keepdims=True)) / 0.03)
    faltan = W0.sum(1) < 1e-6
    W0[faltan] = cerca[faltan]
W0 /= W0.sum(1, keepdims=True)

# ------------------------------------------------------------------------------------------- color (para la piel)
nl = len(me.loops)
lv = np.empty(nl, dtype=np.int32)
me.loops.foreach_get("vertex_index", lv)
uv = np.empty(nl * 2)
me.uv_layers["UVMap"].data.foreach_get("uv", uv)
uv = uv.reshape(nl, 2)
img = bpy.data.images["Fred_Color"]
ancho, alto = img.size
px = np.empty(ancho * alto * 4, dtype=np.float32)
img.pixels.foreach_get(px)
px = px.reshape(alto, ancho, 4)
tx = px[np.clip((uv[:, 1] * alto).astype(int), 0, alto - 1), np.clip((uv[:, 0] * ancho).astype(int), 0, ancho - 1), :3]
color = np.zeros((n, 3))
veces = np.zeros(n)
np.add.at(color, lv, tx)
np.add.at(veces, lv, 1)
color /= veces[:, None]
color_piel = (color[:, 0] - color[:, 2] > 0.15) & (color[:, 0] > 0.36)


def crecer(mascara, semillas):
    """Los vértices de «mascara» unidos por aristas a alguna semilla sin salir de la máscara."""
    dentro = semillas & mascara
    a, b = ed[:, 0], ed[:, 1]
    while True:
        antes = int(dentro.sum())
        na = dentro[a] & mascara[b]
        nb = dentro[b] & mascara[a]
        dentro[b[na]] = True
        dentro[a[nb]] = True
        if int(dentro.sum()) == antes:
            return dentro


# ------------------------------------------------------------------------------------------- zonas y reparto
G = {"torso": W0[:, [col[h] for h in TORSO]].sum(1)}
zona = {}
for s, suf in ((1.0, "L"), (-1.0, "R")):
    G["brazo" + suf] = W0[:, [col[h + "." + suf] for h in BRAZO]].sum(1)
    G["pierna" + suf] = W0[:, [col[h + "." + suf] for h in PIERNA]].sum(1)
    # Piel de la mano: más allá del puño del jersey. El puño acaba casi en el plano de la muñeca; el color afina el corte.
    mu, dedos = cab["hand." + suf], cola["hand." + suf]
    t_mano = (co - mu) @ unit(dedos - mu)
    fuera = x * s
    cand = (fuera > 0.30) & (z < 1.0)
    piel = crecer(cand & ((t_mano > 0.03) | ((t_mano > -0.01) & color_piel)), cand & (t_mano > 0.03))
    # Brazo: lo que queda fuera del plano de la sisa (casi vertical) y está unido a la mano.
    A = np.array([0.238 * s, 0.0, 1.15])
    d = np.array([0.205 * s, 0.0, 1.45]) - A
    nrm = unit(np.array([d[2], 0.0, -d[0]]))
    if nrm[0] * s < 0:
        nrm = -nrm
    sisa = (co - A) @ nrm          # > 0: fuera del tronco
    # Por debajo de la axila el plano no vale (la ranura entre manga y costado es de milímetros y lo cruza): ahí la
    # manga es lo que sigue unido a la mano sin subir de la axila, y el costado, lo demás.
    suelta = crecer((z < Z_AXILA - 0.005) | piel, piel)
    arriba = crecer(((sisa > 0.0) & (z > 0.60) & (z < 1.50)) | suelta, piel) & (z >= Z_AXILA - 0.005)
    brazo = (suelta | arriba) & ~piel
    zona[suf] = {"piel": piel, "brazo": brazo, "sisa": sisa, "lado": S((fuera + 0.02) / 0.04)}

cabeza = (z - 1.50 - 0.10 * y) > 0.0
bota = z < Z_BOTA
manos = zona["L"]["piel"] | zona["R"]["piel"]
brazos = zona["L"]["brazo"] | zona["R"]["brazo"]
fijos = cabeza | bota | manos


def restringir():
    """Topes y mínimos del reparto por zonas. Son funciones continuas: se pueden volver a aplicar tras suavizar."""
    for suf in ("L", "R"):
        zn = zona[suf]
        otro = zona["R" if suf == "L" else "L"]
        ga, gl = G["brazo" + suf], G["pierna" + suf]
        # Brazo: no sale de los pesos automáticos sino de la distancia al plano de la sisa, en una rampa ancha (la
        # manga va pegada al tronco hasta la axila y esa tela tiene que estirarse repartida, no en un pliegue). Por
        # debajo de la axila la rampa se abre en dos: la manga suelta pasa a ser toda del brazo y el costado, nada,
        # en unos 4 cm; así el pico de la axila no se queda atrás ni se va con el brazo.
        manga = zn["brazo"] | zn["piel"]
        bajo = 1.5 * np.maximum(Z_AXILA - z, 0.0)
        ga[:] = S((np.where(manga, zn["sisa"] + bajo, zn["sisa"] - bajo) + 0.5 * ANCHO_SISA) / ANCHO_SISA)
        ga[otro["brazo"] | otro["piel"] | cabeza | (~manga & (z < Z_FALDON))] = 0.0
        ga[zn["piel"]] = 1.0
        # Pierna. Nada en brazos ni manos; poco en el faldón; todo por debajo de la entrepierna; y cada una en su lado.
        gl[brazos | manos | cabeza] = 0.0
        tope = np.where(z >= Z_FALDON, MUSLO_EN_FALDON * (1.0 - S((z - Z_FALDON) / 0.10)), 1.0)
        gl[:] = np.minimum(gl, tope) * zn["lado"]
        bajo = (z < Z_ENTREPIERNA) & ~brazos & ~manos
        gl[bajo] = zn["lado"][bajo]
    resto = G["brazoL"] + G["brazoR"] + G["piernaL"] + G["piernaR"]
    pasa = resto > 1.0
    for k in ("brazoL", "brazoR", "piernaL", "piernaR"):
        G[k][pasa] /= resto[pasa]
    G["torso"][:] = np.clip(1.0 - np.minimum(resto, 1.0), 0.0, 1.0)


restringir()
grado = np.zeros(n)
np.add.at(grado, ed[:, 0], 1)
np.add.at(grado, ed[:, 1], 1)
for _ in range(6):
    for k in ("piernaL", "piernaR"):
        suma = np.zeros(n)
        np.add.at(suma, ed[:, 0], G[k][ed[:, 1]])
        np.add.at(suma, ed[:, 1], G[k][ed[:, 0]])
        G[k][:] = np.where(fijos, G[k], 0.5 * G[k] + 0.5 * suma / grado)
    restringir()

# ------------------------------------------------------------------------------------------- dentro de cada cadena
W = np.zeros_like(W0)
# Tronco, de arriba abajo. La cabeza, rígida por encima del plano de la base del cuello; el cuello, solo en el cuello
# de la camisa (no en los hombros, que están a la misma altura).
d_cab = z - 1.50 - 0.10 * y
r_cuello = np.hypot(x, y - 0.03)
resto = G["torso"].copy()
for hueso, parte in (("head", S((d_cab + 0.04) / 0.04)),
                     ("neck", S((d_cab + 0.10) / 0.05) * (1.0 - S((r_cuello - 0.11) / 0.05))),
                     ("chest", S((z - 1.17) / 0.12)),
                     ("spine", S((z - 0.99) / 0.12))):
    W[:, col[hueso]] = resto * parte
    resto = resto * (1.0 - parte)
W[:, col["hips"]] = resto

for suf in ("L", "R"):
    zn = zona[suf]
    # Brazo: rampa de 10 cm centrada en el codo, medida a lo largo de la bisectriz de brazo y antebrazo.
    hombro, codo, mu = cab["upper_arm." + suf], cab["forearm." + suf], cab["hand." + suf]
    ante = S(((co - codo) @ unit(unit(codo - hombro) + unit(mu - codo)) + 0.05) / 0.10)
    ga = G["brazo" + suf]
    W[:, col["hand." + suf]] = np.where(zn["piel"], ga, 0.0)
    W[:, col["forearm." + suf]] = np.where(zn["piel"], 0.0, ga * ante)
    W[:, col["upper_arm." + suf]] = np.where(zn["piel"], 0.0, ga * (1.0 - ante))
    # Pierna: rampa de 12 cm en la rodilla; la bota entera con el pie; la puntera, desde la base de los dedos.
    cadera, rodilla, tobillo = cab["thigh." + suf], cab["shin." + suf], cab["foot." + suf]
    dedos, punta = cab["toe." + suf], cola["toe." + suf]
    espinilla = S(((co - rodilla) @ unit(unit(rodilla - cadera) + unit(tobillo - rodilla)) + 0.06) / 0.12)
    pie = 1.0 - S((z - Z_BOTA) / 0.06)
    puntera = S(((co - dedos) @ unit(punta - dedos) + 0.015) / 0.03)
    gl = G["pierna" + suf]
    W[:, col["toe." + suf]] = gl * pie * puntera
    W[:, col["foot." + suf]] = gl * pie * (1.0 - puntera)
    W[:, col["shin." + suf]] = gl * (1.0 - pie) * espinilla
    W[:, col["thigh." + suf]] = gl * (1.0 - pie) * (1.0 - espinilla)

# Cuatro huesos como mucho, sin migajas, y que sumen 1.
W[W < 0.01] = 0.0
orden = np.argsort(-W, axis=1)
np.put_along_axis(W, orden[:, 4:], 0.0, axis=1)
W /= W.sum(1, keepdims=True)

# ------------------------------------------------------------------------------------------- escribir y guardar
malla.vertex_groups.clear()
for hueso in huesos:
    grupo = malla.vertex_groups.new(name=hueso)
    c = col[hueso]
    for i in np.nonzero(W[:, c] > 0.0)[0]:
        grupo.add([int(i)], float(W[i, c]), "REPLACE")
for mod in malla.modifiers:
    if mod.type == "ARMATURE":
        mod.use_deform_preserve_volume = False
bpy.ops.outliner.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
bpy.ops.wm.save_mainfile()

por_vertice = (W > 0).sum(1)
cruzados = sum(int(((W[:, col[h + "." + suf]] > 0) & (x * s < -0.02)).sum())
               for s, suf in ((1.0, "L"), (-1.0, "R")) for h in BRAZO + PIERNA)
informe = {
    "vertices": n, "pesos_automaticos_fallidos": sin_calor,
    "huesos_por_vertice_max": int(por_vertice.max()),
    "huesos_por_vertice": {str(k): int((por_vertice == k).sum()) for k in range(1, 5)},
    "vertices_sin_peso": int((por_vertice == 0).sum()),
    "peso_sobre_root": float(W[:, col["root"]].sum()),
    "cruzados_de_lado": cruzados,
    "piel_de_mano": {suf: int(zona[suf]["piel"].sum()) for suf in ("L", "R")},
    "manga_y_puno": {suf: int(zona[suf]["brazo"].sum()) for suf in ("L", "R")},
    "por_hueso": {h: {"vertices": int((W[:, col[h]] > 0).sum()), "sobre_todo": int((W[:, col[h]] > 0.5).sum())}
                  for h in huesos},
}
with open(os.path.join(os.path.dirname(SALIDA), "pesos.json"), "w", encoding="utf-8") as f:
    json.dump(informe, f, ensure_ascii=False, indent=1)
di("guardado %s: %d vértices, máximo %d huesos por vértice, %d sin peso, %d cruzados de lado; piel de mano %s" % (
    SALIDA, n, informe["huesos_por_vertice_max"], informe["vertices_sin_peso"], cruzados, informe["piel_de_mano"]))
di("por hueso (vértices / sobre todo): " + ", ".join(
    "%s %d/%d" % (h, v["vertices"], v["sobre_todo"]) for h, v in informe["por_hueso"].items()))
