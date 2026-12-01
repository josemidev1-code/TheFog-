"""Animaciones de Fred sobre su esqueleto de 20 huesos (el de Daniel): andar, pararse, llamar dos veces y esperar.

  blender -b <Fred_Rig.blend o el .blend de Fred ya con malla> -P tools/fred_animaciones.py -- <salida.blend> [carpeta_de_vistas]

Crea (o rehace) cuatro acciones en el armature, a 30 fotogramas por segundo, y guarda el archivo en <salida.blend>:
  Fred_Andar    32 f, bucle. Ciclo in situ a 1,24 m/s (la velocidad de FredLlegada): dos pasos de 0,66 m en 1,067 s.
                Cojea un poco: la pierna derecha pasa menos tiempo apoyada y el tronco carga sobre la izquierda.
  Fred_Parado   30 f, bucle. De pie, los dos pies plantados (el instante entre llegar y llamar).
  Fred_Llamar   66 f. De frente a la puerta, levanta el puño derecho y da dos golpes en la hoja con los nudillos:
                contactos en los fotogramas 20 y 33 (0,667 s y 1,100 s), que es donde van los dos eventos «Golpe».
                El puño es la forma «Puno» de la malla (tools/fred_puno.py); la pone el juego mientras llama.
  Fred_Esperar  225 f, bucle. Descarga el peso de la pierna derecha: cadera caída de ese lado, rodilla floja, talón
                alzado; hacia el final cambia el peso un momento y vuelve. Es lo que se ve por la cámara de la pista.

Cómo están hechas
  · Tronco, cabeza y brazos: giros en grados alrededor de los ejes del cuerpo (X = de derecha a izquierda, Y = de
    delante a atrás, Z = hacia arriba; Fred mira a -Y), relativos al hueso padre. El guion los convierte a la base de
    cada hueso (conjugando con su orientación en reposo), así que valen aunque el esqueleto se ajuste a otra malla.
  · Piernas: se dice dónde pisa cada pie y la cadera baja lo justo para que llegue; muslo, espinilla y pie salen de ahí
    (cinemática inversa). El pie apoyado no resbala: al andar retrocede a la velocidad de marcha, rodando del talón a
    la puntera; de pie, no se mueve aunque la cadera cambie de lado.
  · El reposo es en «A» y cada modelo lo trae a su manera: el guion mide cuánto se abren los brazos y los deja caer
    hasta COLGAR grados (lo justo para que la mano no se meta en el faldón de la chaqueta), y planta los pies a
    ABRE_DE_PIE o ABRE_ANDANDO grados de apertura de pierna, no a la del reposo.
  · Mano derecha: si el archivo trae la malla, mide hacia dónde mira la palma y qué punto de la mano queda más
    adelantado al llamar, y coloca el brazo para que ese punto toque la hoja sin atravesarla.

Signos (para no equivocarse): en los huesos que apuntan hacia abajo (brazos caídos) un giro X negativo los lleva hacia
delante; en los que apuntan hacia arriba (cadera, columna, cuello, cabeza) inclinarse hacia delante es X positivo.
Un giro Y positivo en la cadera levanta su lado derecho; en la columna, la inclina hacia la izquierda de Fred.
Un giro Z positivo lleva el lado izquierdo hacia atrás.

El punto de contacto con la puerta es el acordado con el constructor de la escena (BosqueAsentamiento.Fred): la mano toca
0,43 m por delante del centro del cuerpo, 0,12 m a su derecha (delante del hombro) y a 1,32 m del suelo. Desde el 27/11
Fred se planta DE FRENTE a la hoja, casi en su centro, y llama con el puño hacia el lado del pomo, a 0,40 m de ese canto
(antes esperaba al lado del pomo, con la hoja en diagonal, y daba de revés a 7 cm del canto: Josemi pidió que cogiera
mejor la puerta). La hoja abre hacia fuera: antes de abrirla hay que apartarlo. THE FOG → Bosque → 3 avisa si la
escena deja de coincidir con estos datos. Con [carpeta_de_vistas] deja una tira de fotogramas de cada acción (en
Fred_Llamar, con la hoja dibujada).
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Euler, Matrix, Quaternion, Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SALIDA = args[0] if args else None
VISTAS = args[1] if len(args) > 1 else None

FPS = 30
# Lo acordado con el constructor de la escena (BosqueAsentamiento.Fred y FredLlegada.ContactoPrevisto): respecto al suelo
# bajo el centro del cuerpo; delante = -Y, la derecha de Fred = -X. Entre el pecho y el hombro: a 1,42 m la mano le
# tapaba la cara.
ACORDADO = Vector((-0.12, -0.43, 1.32))
# La hoja, vista desde Fred, que la tiene de frente: el plano que pasa por CONTACTO con esta normal (de la madera hacia él).
HOJA_NORMAL = Vector((0.0, 1.0, 0.0))
# El constructor pone el punto acordado sobre la cara de fuera de la hoja. En Unity el Avatar se queda unos 3-4 mm corto
# respecto a Blender (26/11): el brazo llega ALCANCE metros más allá. La prueba de Play tolera de -15 a +35 mm.
ALCANCE = 0.004
CONTACTO = ACORDADO - HOJA_NORMAL * ALCANCE
HOJA_HACIA_BISAGRA = Vector((1.0, 0.0, 0.0))     # la bisagra queda a la izquierda de Fred
HACIA_BISAGRA, HACIA_POMO = 0.58, 0.40           # lo que sigue la hoja desde el contacto hacia cada canto (0,98 m en total)
GOLPES = (20, 33)
COLGAR = 11.0          # grados que quedan abiertos los brazos al caer junto al cuerpo
ABRE_DE_PIE = 3.0      # apertura de cada pierna (cadera → tobillo) estando de pie
ABRE_ANDANDO = 1.5     # y andando
INCLINA_MANO = 16.0    # al llamar, la mano apunta hacia arriba inclinada estos grados hacia la hoja: tocan los nudillos
MANGA = 0.02           # lo menos que debe quedar entre la madera y la manga por la parte del codo (m); el puño basta con que no la atraviese
RETROCESO = 0.14       # cuánto se aparta la mano de la hoja entre golpe y golpe (m)
V_MARCHA = 1.24        # m/s: la de FredLlegada
CICLO = 32             # fotogramas del ciclo de andar
APOYO = {"L": 0.66, "R": 0.58}   # parte del ciclo que cada pie pasa en el suelo (la derecha, menos: cojea)
ENTRA = {"L": 0.0, "R": 0.50}    # fase del ciclo en la que cada pie apoya el talón
S_MEDIO = 0.37         # en qué punto del apoyo pasa el tobillo bajo la cadera
RODILLA_APOYO = 7.0    # grados que queda doblada la rodilla de la pierna que aguanta el peso
CLARO = 0.035          # cuánto se alza de más el pie en el vuelo (m)

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
MALLA = next((o for o in bpy.data.objects if o.type == "MESH" and not o.name.startswith("vista_")
              and any(m.type == "ARMATURE" for m in o.modifiers)), None)
bpy.context.scene.render.fps = FPS
REPOSO = {b.name: b.matrix_local.copy() for b in arm.data.bones}
PADRE = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
ORDEN = [b.name for b in arm.data.bones]   # los padres van antes que los hijos
LARGO = {b.name: b.length for b in arm.data.bones}
SIGNO = {"L": 1.0, "R": -1.0}              # la izquierda de Fred es +X
EJE_X = Vector((1.0, 0.0, 0.0)); EJE_Z = Vector((0.0, 0.0, 1.0))


def cabeza(h):
    return REPOSO[h].translation.copy()


def cola(h):
    return REPOSO[h] @ Vector((0.0, LARGO[h], 0.0))


def rot(gx=0.0, gy=0.0, gz=0.0):
    """Giro en grados alrededor de los ejes del cuerpo: primero X (cabecear), luego Y (ladearse), luego Z (girar)."""
    return Euler((math.radians(gx), math.radians(gy), math.radians(gz)), "XYZ").to_quaternion()


def base(hueso, q):
    """Giro del hueso en su propia base a partir de un giro en ejes del cuerpo (relativo al padre ya girado)."""
    r = REPOSO[hueso].to_quaternion()
    return r.inverted() @ q @ r


def ortogonal(v, a):
    """v sin su componente a lo largo de a (a, unitario), normalizado."""
    return (v - a * v.dot(a)).normalized()


def marco(a, b):
    """Base con a y b (perpendiculares, unitarios) como dos primeros ejes."""
    return Matrix((a, b, a.cross(b))).transposed()


def suave(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


# ---------------------------------------------------------------- Cinemática directa (para medir sin tocar la escena)

def mundo(pose):
    """Matrices de cada hueso en el espacio del armature para una pose dada."""
    out = {}
    for h in ORDEN:
        q = pose.get(h, Quaternion())
        b = base(h, q).to_matrix().to_4x4()
        loc = pose.get(h + ".loc")
        if loc is not None:
            b = Matrix.Translation(REPOSO[h].to_3x3().inverted() @ loc) @ b
        pa = PADRE[h]
        out[h] = (out[pa] @ REPOSO[pa].inverted() @ REPOSO[h] @ b) if pa else (REPOSO[h] @ b)
    return out


def punta(pose, hueso):
    return mundo(pose)[hueso] @ Vector((0.0, LARGO[hueso], 0.0))


def giro_acumulado(pose, hueso):
    """Cuánto ha girado el hueso respecto a su reposo, en ejes del cuerpo."""
    return (mundo(pose)[hueso].to_3x3() @ REPOSO[hueso].to_3x3().inverted()).to_quaternion()


# ---------------------------------------------------------------- El reposo, medido

def abertura(desde, hasta):
    """Grados que se aparta de la vertical, en el plano frontal, la línea que baja de un punto a otro (positivo hacia +X)."""
    d = hasta - desde
    return math.degrees(math.atan2(d.x, -d.z))


ABRE_BRAZO = {l: abertura(cabeza("upper_arm." + l), cola("forearm." + l)) for l in "LR"}    # hombro → muñeca
ABRE_PIERNA = {l: abertura(cabeza("thigh." + l), cola("shin." + l)) for l in "LR"}          # cadera → tobillo

# Lo primero que hace cada brazo es caer junto al cuerpo (CAE). Ese giro fijo lo arrastran el antebrazo y la mano, así
# que sus giros se escriben descontándolo: si no, el codo doblaría hacia fuera.
CAE = {l: rot(gy=ABRE_BRAZO[l] - SIGNO[l] * COLGAR) for l in "LR"}


def hombro(lado, gx=0.0, gy=0.0, gz=0.0):
    """Hueso del brazo: cae junto al cuerpo y después se mueve en ejes del cuerpo (X adelante/atrás, Y abrir, Z girar)."""
    return rot(gz=gz) @ rot(gy=gy) @ rot(gx=gx) @ CAE[lado]


def codo(lado, gx=0.0, gy=0.0, gz=0.0):
    """Antebrazo o mano: giro en ejes del cuerpo respecto al hueso anterior (gx negativo = doblar hacia delante)."""
    return CAE[lado].inverted() @ rot(gx=gx, gy=gy, gz=gz) @ CAE[lado]


# ---------------------------------------------------------------- Puntos de la malla que importan

def puntos_de(huesos, filtro=None, maximo=400, forma=None):
    """Vértices de la malla que mueve sobre todo alguno de esos huesos: {hueso: [posición en reposo, en el armature]}.
    Con «forma», las posiciones son las de esa forma de la malla (el puño), si la trae. Sin malla, devuelve {}."""
    if MALLA is None:
        return {}
    a_arm = arm.matrix_world.inverted() @ MALLA.matrix_world
    grupo = {g.index: g.name for g in MALLA.vertex_groups}
    out = {h: [] for h in huesos}
    bloque = MALLA.data.shape_keys.key_blocks.get(forma) if forma and MALLA.data.shape_keys else None
    for v in MALLA.data.vertices:
        mejor, peso = None, 0.0
        for g in v.groups:
            if g.weight > peso:
                mejor, peso = grupo.get(g.group), g.weight
        if mejor in out and peso >= 0.5:
            p = a_arm @ (bloque.data[v.index].co if bloque is not None else v.co)
            if filtro is None or filtro(p):
                out[mejor].append(p)
    for h in out:
        if len(out[h]) > maximo:
            paso = len(out[h]) / float(maximo)
            out[h] = [out[h][int(i * paso)] for i in range(maximo)]
    return {h: v for h, v in out.items() if v}


def en_hueso(puntos):
    """{hueso: [posición en reposo]} -> {hueso: [posición en la base del hueso]}, para moverlos luego con él."""
    return {h: [REPOSO[h].inverted() @ p for p in pts] for h, pts in puntos.items()}


# Suelas: lo que está pegado al suelo en reposo.
_suelas = puntos_de(["foot.L", "toe.L", "foot.R", "toe.R"], lambda p: p.z < 0.02, 80)

# Cada pie: tobillo, hacia dónde apunta en planta, y los dos puntos sobre los que rueda (talón y puntera).
PIE = {}
for _l in "LR":
    _a = cabeza("foot." + _l)
    _f = cola("toe." + _l) - _a; _f.z = 0.0; _f.normalize()
    _pts = _suelas.get("foot." + _l, []) + _suelas.get("toe." + _l, [])
    if len(_pts) >= 6:
        _e = [(p - _a).dot(_f) for p in _pts]
        _del, _atr = max(_e), -min(_e)
    else:
        _del, _atr = (cola("toe." + _l) - _a).dot(_f), 0.05
        _pts = [Vector((_a.x, _a.y, 0.0)) - _f * _atr, Vector((_a.x, _a.y, 0.0)) + _f * _del, Vector((_a.x, _a.y, 0.0)) + _f * (_del * 0.6)]
        _suelas["foot." + _l] = _pts[:1]; _suelas["toe." + _l] = _pts[1:]
    PIE[_l] = {"tobillo": _a, "hacia": _f, "eje": Vector((-_f.y, _f.x, 0.0)),
               "talon": Vector((_a.x, _a.y, 0.0)) - _f * max(_atr - 0.004, 0.0),
               "puntera": Vector((_a.x, _a.y, 0.0)) + _f * max(_del - 0.005, 0.05),     # bota de suela dura: rueda sobre el canto
               "largo": _del + _atr}
SUELAS = en_hueso(_suelas)

# La mano que llama (para saber qué punto toca la hoja) y la manga de ese brazo, en dos trozos: el del codo (brazo y
# primera parte del antebrazo), que debe quedar apartado de la madera, y el del puño, que llega con la mano hasta ella.
MANO_QUE_LLAMA = en_hueso(puntos_de(["hand.R"], None, 600, forma="Puno"))     # con el puño cerrado, si la malla lo trae
PUNO_CERRADO = bool(MALLA is not None and MALLA.data.shape_keys and MALLA.data.shape_keys.key_blocks.get("Puno"))
_manga = en_hueso(puntos_de(["forearm.R", "upper_arm.R"], None, 500))
if MANO_QUE_LLAMA and _manga:
    _corte = LARGO["forearm.R"] * 0.6
    CODO_QUE_LLAMA = {"upper_arm.R": _manga.get("upper_arm.R", []), "forearm.R": [q for q in _manga.get("forearm.R", []) if q.y < _corte]}
    PUNO_QUE_LLAMA = {"forearm.R": [q for q in _manga.get("forearm.R", []) if q.y >= _corte]}
    RADIO_CODO = RADIO_PUNO = 0.0
else:
    # Sin malla: puntos del eje de cada hueso, y se les descuenta lo que mide de radio la manga.
    MANO_QUE_LLAMA = {"hand.R": [Vector((0.0, LARGO["hand.R"], 0.0)), Vector((0.0, LARGO["hand.R"] * 0.5, 0.0))]}
    CODO_QUE_LLAMA = {"upper_arm.R": [Vector((0.0, LARGO["upper_arm.R"] * t, 0.0)) for t in (0.5, 1.0)],
                      "forearm.R": [Vector((0.0, LARGO["forearm.R"] * t, 0.0)) for t in (0.3, 0.6)]}
    PUNO_QUE_LLAMA = {"forearm.R": [Vector((0.0, LARGO["forearm.R"], 0.0))]}
    RADIO_CODO, RADIO_PUNO = 0.06, 0.015
CODO_QUE_LLAMA = {h: v for h, v in CODO_QUE_LLAMA.items() if v}
PUNO_QUE_LLAMA = {h: v for h, v in PUNO_QUE_LLAMA.items() if v}


def marco_mano(lado):
    """La mano en reposo, en el espacio del armature: hacia dónde va (muñeca → nudillos) y hacia dónde mira la palma.
    La palma se saca de la malla: es la dirección en que la mano es más delgada, del lado hacia el que se curvan los dedos."""
    h = "hand." + lado
    largo = (cola(h) - cabeza(h)).normalized()
    pts = puntos_de([h], None, 2000).get(h)
    if pts and len(pts) >= 12:
        p = np.array([list(q) for q in pts])
        eje = np.array(list(largo))
        x = p - p.mean(0)
        a_lo_largo = x @ eje
        x = x - np.outer(a_lo_largo, eje)
        w, v = np.linalg.eigh(x.T @ x)
        # v[:, 0] es el propio eje largo (varianza nula tras proyectar); el siguiente es el grosor de la mano.
        n = v[:, 1]
        lejos = a_lo_largo > np.percentile(a_lo_largo, 80)      # las puntas de los dedos
        cerca = a_lo_largo < np.percentile(a_lo_largo, 45)      # el dorso y la palma
        if (x[lejos] @ n).mean() < (x[cerca] @ n).mean():
            n = -n
        palma = Vector(n)
    else:
        palma = Vector((-SIGNO[lado], 0.6, 0.0))                 # sin malla: la palma mira al muslo y algo hacia atrás
    return largo, ortogonal(palma, largo)


MANO_LARGO, MANO_PALMA = marco_mano("R")
# Al llamar: la mano hacia arriba, algo inclinada hacia la hoja, y el dorso hacia la madera (la palma, al contrario).
_v = EJE_Z * math.cos(math.radians(INCLINA_MANO)) - HOJA_NORMAL * math.sin(math.radians(INCLINA_MANO))
MANO_AL_LLAMAR = (marco(_v, ortogonal(HOJA_NORMAL, _v)) @ marco(MANO_LARGO, MANO_PALMA).inverted()).to_quaternion()


def holgura(p):
    """Distancia de un punto a la madera (positiva del lado de Fred, negativa si la atraviesa)."""
    return (p - CONTACTO).dot(HOJA_NORMAL)


# ---------------------------------------------------------------- Piernas: dónde pisa cada pie

def sitio_de_pie(lado, abre):
    """Cuánto hay que desplazar el pie desde su sitio en reposo para que la pierna quede abierta `abre` grados."""
    j, a = cabeza("thigh." + lado), PIE[lado]["tobillo"]
    x = j.x + SIGNO[lado] * math.tan(math.radians(abre)) * (j.z - a.z)
    return Vector((x - a.x, 0.0, 0.0))


def apoyo(lado, t, cabeceo=0.0, giro=0.0):
    """Dónde queda el tobillo y cómo gira el pie cuando, desplazado `t` desde su sitio en reposo, cabecea `cabeceo`
    grados (positivo: talón arriba, rueda sobre la puntera; negativo: puntera arriba, rueda sobre el talón) y se
    abre `giro` grados en planta (positivo: la punta hacia la izquierda de Fred). Devuelve (tobillo, giro del pie)."""
    P = PIE[lado]
    D = Quaternion(EJE_Z, math.radians(giro)) @ Quaternion(P["eje"], math.radians(cabeceo))
    pivote = P["puntera"] if cabeceo >= 0.0 else P["talon"]
    return pivote + t + D @ (P["tobillo"] - pivote), D


DIR = {h: (cola(h) - cabeza(h)).normalized() for h in ORDEN if h.startswith(("thigh", "shin"))}
BISAGRA = {h: ortogonal(EJE_X, d) for h, d in DIR.items()}    # el eje de la rodilla, en reposo


def alcance(lado, rodilla):
    """Distancia de la cadera al tobillo con la rodilla doblada `rodilla` grados."""
    a, b = LARGO["thigh." + lado], LARGO["shin." + lado]
    return math.sqrt(a * a + b * b + 2.0 * a * b * math.cos(math.radians(rodilla)))


def articulacion(pose, lado):
    """Dónde queda la articulación de la cadera de ese lado con la cadera (hips) como esté en la pose."""
    return mundo(pose)["hips"] @ REPOSO["hips"].inverted() @ cabeza("thigh." + lado)


def altura_que_deja(pose, lado, tobillo, rodilla):
    """La altura (desplazamiento z de la cadera) con la que esa pierna llega a su tobillo doblando la rodilla `rodilla` grados."""
    j = articulacion(pose, lado)
    r = alcance(lado, rodilla)
    h2 = (tobillo.x - j.x) ** 2 + (tobillo.y - j.y) ** 2
    return tobillo.z + math.sqrt(max(r * r - h2, 0.0)) - j.z


CORTAS = []    # (acción, fotograma, lado): veces que una pierna no llegó a su pie


def con_piernas(pose, pies, z=None, aviso=None):
    """Completa la pose con las piernas: `pies` = {lado: (tobillo, giro del pie)}; la cadera se pone a la altura `z`
    (desplazamiento sobre el reposo) o, si no se da, a la que deja la pierna que menos alcanza."""
    p = dict(pose)
    loc = Vector(p.get("hips.loc", Vector((0.0, 0.0, 0.0)))); loc.z = 0.0
    p["hips.loc"] = loc
    if z is None:
        z = min(altura_que_deja(p, l, pies[l][0], RODILLA_APOYO) for l in "LR")
    loc = loc.copy(); loc.z = z; p["hips.loc"] = loc
    Dh = giro_acumulado(p, "hips")
    for l in "LR":
        muslo, espinilla = "thigh." + l, "shin." + l
        l1, l2 = LARGO[muslo], LARGO[espinilla]
        J = articulacion(p, l)
        A, Dpie = pies[l]
        a = A - J
        d = a.length
        tope = (l1 + l2) * 0.9995
        if d > tope:
            if aviso is not None and d > tope + 0.002:
                CORTAS.append(aviso + (l, d - tope))
            a = a * (tope / d); d = tope
        d = max(d, abs(l1 - l2) + 0.02)
        u = a.normalized()
        n = ortogonal(EJE_X, u)
        e = n.cross(u)
        if e.y > 0.0:
            e = -e                                          # la rodilla dobla hacia delante
        ca = max(-1.0, min(1.0, (l1 * l1 + d * d - l2 * l2) / (2.0 * l1 * d)))
        K = J + (u * ca + e * math.sqrt(1.0 - ca * ca)) * l1
        d1 = (K - J).normalized(); d2 = (J + u * d - K).normalized()
        m = d1.cross(d2)
        m = n if m.length < 1e-5 else m.normalized()
        if m.dot(n) < 0.0:
            m = -m
        Dm = (marco(d1, ortogonal(m, d1)) @ marco(DIR[muslo], BISAGRA[muslo]).inverted()).to_quaternion()
        De = (marco(d2, ortogonal(m, d2)) @ marco(DIR[espinilla], BISAGRA[espinilla]).inverted()).to_quaternion()
        p[muslo] = Dh.inverted() @ Dm
        p[espinilla] = Dm.inverted() @ De
        p["foot." + l] = De.inverted() @ Dpie
        p["toe." + l] = Quaternion()
    return p


def suela_mas_baja(pose):
    m = mundo(pose)
    return min((m[h] @ q).z for h, pts in SUELAS.items() for q in pts)


# ---------------------------------------------------------------- Poses

def cuerpo():
    """De cintura para arriba, neutro: brazos caídos junto al cuerpo, codos algo flojos, algo cargado de hombros."""
    return {
        "upper_arm.L": hombro("L"), "upper_arm.R": hombro("R"),
        "forearm.L": codo("L", gx=-14), "forearm.R": codo("R", gx=-14),
        "hand.L": codo("L", gx=-6), "hand.R": codo("R", gx=-6),
        "spine": rot(gx=3), "chest": rot(gx=4), "neck": rot(gx=6), "head": rot(gx=2),
    }


def mezcla(a, b, t):
    """Interpola dos poses (diccionarios hueso -> cuaternión; lo que falte es la identidad)."""
    out = {}
    for h in set(a) | set(b):
        qa = a.get(h, Quaternion()); qb = b.get(h, Quaternion())
        if isinstance(qa, Vector) or isinstance(qb, Vector):
            va = qa if isinstance(qa, Vector) else Vector((0, 0, 0)); vb = qb if isinstance(qb, Vector) else Vector((0, 0, 0))
            out[h] = va.lerp(vb, t)
        else:
            out[h] = qa.slerp(qb, t)
    return out


# --- Andar

def pie_andando(lado, fase):
    """Tobillo y giro del pie en la fase `fase` del ciclo de andar (in situ: el suelo retrocede a V_MARCHA)."""
    b = APOYO[lado]
    f = (fase - ENTRA[lado]) % 1.0
    recorre = V_MARCHA * b * CICLO / FPS                    # lo que retrocede el pie mientras está apoyado
    via = sitio_de_pie(lado, ABRE_ANDANDO)

    def apoyado(s):
        if s < 0.14:
            c = -15.0 * (1.0 - suave(s / 0.14))             # entra de talón, la puntera arriba
        elif s < 0.52:
            c = 0.0
        else:
            c = 56.0 * ((s - 0.52) / 0.48) ** 1.5           # sale de puntera, el talón cada vez más alto
        A, D = apoyo(lado, via + Vector((0.0, (s - S_MEDIO) * recorre, 0.0)), c)
        return A, D, c

    if f < b:
        A, D, _c = apoyado(f / b)
        return A, D
    # En el aire: de donde despegó a donde va a apoyar el talón, por arriba.
    u = (f - b) / (1.0 - b)
    A1, _d, c1 = apoyado(1.0); A0, _d, c0 = apoyado(0.0)
    m = V_MARCHA * (1.0 - b) * CICLO / FPS * 0.6            # sale y llega moviéndose hacia atrás, con el suelo
    h00 = 2 * u ** 3 - 3 * u ** 2 + 1; h10 = u ** 3 - 2 * u ** 2 + u; h01 = -2 * u ** 3 + 3 * u ** 2; h11 = u ** 3 - u ** 2
    y = h00 * A1.y + h10 * m + h01 * A0.y + h11 * m
    z = A1.z + (A0.z - A1.z) * suave(u) + CLARO * math.sin(math.pi * u) ** 1.3
    x = A1.x + (A0.x - A1.x) * suave(u)
    c = c1 * (1.0 - suave(u / 0.5)) if u < 0.5 else c0 * suave((u - 0.5) / 0.5)
    return Vector((x, y, z)), Quaternion(PIE[lado]["eje"], math.radians(c))


def tronco_andando(fase):
    """La pose de cintura para arriba y la cadera (sin altura) en la fase `fase` del ciclo."""
    c = math.cos(2 * math.pi * fase)                        # +1 al apoyar el talón izquierdo, -1 al apoyar el derecho
    sobre_izq = math.cos(2 * math.pi * (fase - 0.30))       # +1 = todo el peso en la izquierda, -1 = en la derecha
    p = cuerpo()
    ladeo = -2.2 * sobre_izq - 1.0                          # la cadera del lado que va en el aire cae un poco
    p["hips"] = rot(gx=4, gy=ladeo, gz=-5.0 * c)            # y avanza el lado de la pierna que va delante
    p["hips.loc"] = Vector((0.022 * sobre_izq + 0.008, 0.0, 0.0))
    p["spine"] = rot(gx=4, gy=-ladeo * 0.8 + 1.0, gz=3.2 * c)
    p["chest"] = rot(gx=5, gz=4.0 * c)                      # los hombros, al contrario que la cadera
    p["neck"] = rot(gx=4, gz=-2.0 * c)
    # Los brazos, al contrario que las piernas; el derecho se mueve menos (lo lleva recogido).
    p["upper_arm.L"] = hombro("L", gx=17.0 * c); p["forearm.L"] = codo("L", gx=-16 - 8 * max(0.0, -c))
    p["upper_arm.R"] = hombro("R", gx=-11.0 * c); p["forearm.R"] = codo("R", gx=-22 - 6 * max(0.0, c))
    return p


def ciclo_de_andar():
    """Las CICLO poses del ciclo. La altura de la cadera la dan las piernas (más baja con los dos pies en el suelo, más
    alta al pasar sobre el pie apoyado); se suaviza a lo largo del ciclo y se baja un poco sobre la pierna derecha."""
    fases = [f / float(CICLO) for f in range(CICLO)]
    troncos = [tronco_andando(f) for f in fases]
    pies = [{l: pie_andando(l, f) for l in "LR"} for f in fases]
    limite = lambda i, rodilla: min(altura_que_deja(troncos[i], l, pies[i][l][0], rodilla) for l in "LR")
    z = [limite(i, 10.0) for i in range(CICLO)]
    for _ in range(2):
        z = [0.25 * z[i - 1] + 0.5 * z[i] + 0.25 * z[(i + 1) % CICLO] for i in range(CICLO)]
    out = []
    for i, f in enumerate(fases):
        sobre_der = max(0.0, -math.cos(2 * math.pi * (f - 0.30)))
        zi = min(z[i] - 0.010 * sobre_der, limite(i, 2.0))
        out.append(con_piernas(troncos[i], pies[i], zi, ("Fred_Andar", i)))
    return out


# --- De pie y esperando

def pose_esperar(peso, tronco=0.0):
    """peso = 1: todo el peso en la pierna izquierda, la derecha descargada. peso = -0,35: cambia un momento.
    tronco: grados que se inclina hacia delante (al llamar)."""
    k = peso
    p = cuerpo()
    flojo = max(0.0, k)                                     # cuánto descansa la derecha
    p["hips"] = rot(gx=2 + tronco * 0.4, gy=-5.0 * k, gz=-3.0 * k)   # la cadera cae del lado que descansa (el derecho, con k > 0)
    p["hips.loc"] = Vector((0.045 * k, -0.01 * tronco / 6.0, 0.0))
    p["spine"] = rot(gx=4 + tronco * 0.6, gy=3.5 * k, gz=1.5 * k)    # la columna compensa: los hombros quedan casi a nivel
    p["chest"] = rot(gx=5 + tronco, gy=1.0 * k, gz=1.5 * k)
    p["neck"] = rot(gx=7, gy=0.5 * k)
    p["head"] = rot(gx=3, gz=-4.0 * k)
    p["upper_arm.L"] = hombro("L", gx=-2, gy=-1.5 * k); p["upper_arm.R"] = hombro("R", gx=-4, gy=-1.5 * k)
    # Izquierda: plantada. Derecha: algo adelantada y abierta, el talón sin peso; la rodilla se afloja sola.
    pies = {"L": apoyo("L", sitio_de_pie("L", ABRE_DE_PIE)),
            "R": apoyo("R", sitio_de_pie("R", ABRE_DE_PIE) + Vector((-0.012 * flojo, -0.045 * flojo, 0.0)), 11.0 * flojo, -8.0 * flojo)}
    return con_piernas(p, pies)


# --- Llamar

def mas_cerca(pose, puntos):
    """El punto de `puntos` ({hueso: [en su base]}) que queda más cerca de la madera: (posición, holgura, hueso)."""
    m = mundo(pose)
    mejor = None
    for h, pts in puntos.items():
        for q in pts:
            w = m[h] @ q
            d = holgura(w)
            if mejor is None or d < mejor[1]:
                mejor = (w, d, h)
    return mejor


def manga(pose):
    """Lo que le sobra a la manga del brazo que llama: el codo debe quedar a MANGA de la madera y el puño no atravesarla.
    Negativo = se arrima demasiado (o se mete)."""
    codo_ = mas_cerca(pose, CODO_QUE_LLAMA)[1] - RADIO_CODO - MANGA if CODO_QUE_LLAMA else 1.0
    puno = mas_cerca(pose, PUNO_QUE_LLAMA)[1] - RADIO_PUNO if PUNO_QUE_LLAMA else 1.0
    return min(codo_, puno)


_bases = {}


def pose_brazo_llamar(hombro_x, hombro_z, flexion, tronco, abre=0.0):
    """El brazo derecho levantado hacia la hoja: giros del hombro (adelante, hacia dentro y abrir), flexión del codo y la
    mano con el dorso hacia la hoja."""
    if tronco not in _bases:
        b = pose_esperar(0.0, tronco)
        b["chest"] = rot(gx=5 + tronco, gz=-6); b["neck"] = rot(gx=2); b["head"] = rot(gx=-2, gz=4)
        _bases[tronco] = b
    p = dict(_bases[tronco])
    p["upper_arm.R"] = hombro("R", gx=hombro_x, gy=abre, gz=hombro_z)
    p["forearm.R"] = codo("R", gx=-flexion)
    # La mano no sigue al antebrazo: se le da su orientación en el mundo (hacia arriba, el dorso a la hoja).
    p["hand.R"] = Quaternion()
    p["hand.R"] = giro_acumulado(p, "forearm.R").inverted() @ MANO_AL_LLAMAR
    return p


def busca_brazo(muneca, tronco):
    """Los cuatro ángulos del brazo (hombro adelante, hacia dentro, codo y abrir) que llevan la muñeca (punta de
    forearm.R) al objetivo: rejilla gruesa y luego descenso de coordenadas. Como sobra un grado de libertad (por dónde
    va el codo), entre las soluciones se prefiere la de brazo menos forzado y se descartan las que arriman la manga a
    la madera: la hoja le queda en diagonal a la derecha y el codo no puede abrirse hacia ella."""

    def pose_de(v):
        return pose_brazo_llamar(-v[0], v[1], v[2], tronco, v[3])

    def distancia(v):
        return (punta(pose_de(v), "forearm.R") - muneca).length

    def error(v):
        p = pose_de(v)
        return ((punta(p, "forearm.R") - muneca).length + 0.0004 * abs(v[1]) + 0.0002 * abs(v[0] - 40.0) + 0.0003 * abs(v[3])
                + 2.0 * max(0.0, -manga(p)))

    mejor, e = None, 1e9
    for hx in range(10, 111, 10):
        for hz in range(-20, 41, 10):
            for co in range(20, 141, 10):
                for ab in (-15, 0, 15, 30):
                    ev = error([hx, hz, co, ab])
                    if ev < e:
                        mejor, e = [float(hx), float(hz), float(co), float(ab)], ev
    paso = 8.0
    while paso > 0.05:
        cambio = False
        for i in range(4):
            for s_ in (paso, -paso):
                v = list(mejor); v[i] += s_
                if not (5.0 <= v[2] <= 150.0 and -10.0 <= v[0] <= 150.0 and -60.0 <= v[1] <= 70.0 and -25.0 <= v[3] <= 50.0):
                    continue
                ev = error(v)
                if ev < e - 1e-6:
                    mejor, e, cambio = v, ev, True
        if not cambio:
            paso *= 0.5
    return mejor, distancia(mejor)


def coloca_mano(objetivo, tronco):
    """Ángulos del brazo con los que el punto de la mano más cercano a la madera queda en `objetivo`: se busca la muñeca,
    se mira qué punto de la mano va delante y se corrige la muñeca con lo que falte.
    Devuelve (ángulos, pose, error en m)."""
    muneca = objetivo - MANO_AL_LLAMAR @ MANO_LARGO * LARGO["hand.R"]
    for _ in range(6):
        angulos, _e = busca_brazo(muneca, tronco)
        pose = pose_brazo_llamar(-angulos[0], angulos[1], angulos[2], tronco, angulos[3])
        toca = mas_cerca(pose, MANO_QUE_LLAMA)[0]
        falta = objetivo - toca
        if falta.length < 0.0008:
            break
        muneca = muneca + falta
    return angulos, pose, falta.length


# ---------------------------------------------------------------- Escribir acciones

def nueva_accion(nombre):
    viejo = bpy.data.actions.get(nombre)
    if viejo:
        bpy.data.actions.remove(viejo)
    a = bpy.data.actions.new(nombre)
    a.use_fake_user = True
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = a
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = Quaternion(); pb.location = Vector((0, 0, 0)); pb.scale = Vector((1, 1, 1))
    return a


ULTIMO = {}


def clave(fotograma, pose):
    for pb in arm.pose.bones:
        h = pb.name
        q = base(h, pose.get(h, Quaternion()))
        if h in ULTIMO and ULTIMO[h].dot(q) < 0.0:          # mismo hemisferio que la clave anterior: sin vueltas de más
            q = -q
        ULTIMO[h] = q.copy()
        pb.rotation_quaternion = q
        pb.keyframe_insert("rotation_quaternion", frame=fotograma)
        if h == "hips":
            loc = pose.get("hips.loc", Vector((0, 0, 0)))
            pb.location = REPOSO[h].to_3x3().inverted() @ loc
            pb.keyframe_insert("location", frame=fotograma)


POSES = {}


def accion(nombre, fotogramas, pose_en, bucle):
    a = nueva_accion(nombre)
    ULTIMO.clear()
    POSES[nombre] = []
    for f in range(0, fotogramas + 1):
        p = pose_en(f)
        POSES[nombre].append(p)
        clave(f, p)
    a.frame_range = (0, fotogramas)
    a.use_frame_range = True
    a.use_cyclic = bucle
    return a


# --- Andar
ANDAR = ciclo_de_andar()
accion("Fred_Andar", CICLO, lambda f: ANDAR[f % CICLO], True)

# --- Parado (respira apenas)
P_BASE = pose_esperar(0.0)
accion("Fred_Parado", 30, lambda f: mezcla(P_BASE, dict(P_BASE, chest=rot(gx=7.5)), 0.5 - 0.5 * math.cos(2 * math.pi * f / 30.0)), True)

# --- Llamar
TRONCO = 2.5       # grados que se inclina el tronco hacia la puerta al llamar (27/11: con 6 se echaba encima)
angulos, P_TOCA, err = coloca_mano(CONTACTO, TRONCO)
arriba, P_ARRIBA, err_arriba = coloca_mano(CONTACTO + HOJA_NORMAL * RETROCESO + Vector((0.0, 0.0, 0.025)), TRONCO * 0.5)
# Para subir y bajar la mano sin barrer la hoja: primero la recoge delante del pecho, con el codo doblado.
recoge, P_RECOGE, _e = coloca_mano(Vector((-0.10, -0.24, 1.17)), 0.0)


def por_el_pecho(a, b, t):
    """De la pose a a la b pasando por la mano recogida, sin pararse en ella."""
    return mezcla(mezcla(a, P_RECOGE, suave(t / 0.7)), b, suave((t - 0.3) / 0.7))


def pose_llamar(f):
    g1, g2 = GOLPES
    if f <= 12:
        return por_el_pecho(P_BASE, P_ARRIBA, f / 12.0)
    if f <= g1:                                             # primer golpe: rápido al final
        return mezcla(P_ARRIBA, P_TOCA, ((f - 12) / float(g1 - 12)) ** 2.2)
    if f <= g1 + 6:
        return mezcla(P_TOCA, P_ARRIBA, suave((f - g1) / 6.0) * 0.8)
    if f <= g2:
        return mezcla(mezcla(P_TOCA, P_ARRIBA, 0.8), P_TOCA, ((f - g1 - 6) / float(g2 - g1 - 6)) ** 2.2)
    if f <= g2 + 8:
        return mezcla(P_TOCA, P_ARRIBA, suave((f - g2) / 8.0))
    return por_el_pecho(P_ARRIBA, P_BASE, (f - g2 - 8) / float(66 - g2 - 8))


accion("Fred_Llamar", 66, pose_llamar, False)


# --- Esperar
def pose_espera_en(f):
    t = f / FPS
    entra = suave(t / 1.2)                                  # del parado a la pierna descargada
    cambio = suave((t - 5.0) / 0.6) * (1.0 - suave((t - 6.1) / 0.6))
    sale = 1.0 - suave((t - 6.9) / 0.6)                     # vuelve al parado para cerrar el bucle
    return pose_esperar((1.0 + (-0.35 - 1.0) * cambio) * entra * sale)


accion("Fred_Esperar", 225, pose_espera_en, True)

# ---------------------------------------------------------------- Lo que ha salido, medido

def angulo_rodilla(pose, lado):
    m = mundo(pose)
    a = (m["thigh." + lado].to_3x3() @ Vector((0, 1, 0))).normalized()
    b = (m["shin." + lado].to_3x3() @ Vector((0, 1, 0))).normalized()
    return math.degrees(a.angle(b))


print("[fred] reposo medido: brazos abiertos %.1f y %.1f grados (izq., der.), se dejan a %.1f; piernas abiertas %.1f y %.1f, se plantan a %.1f de pie y %.1f andando; malla: %s"
      % (ABRE_BRAZO["L"], -ABRE_BRAZO["R"], COLGAR, ABRE_PIERNA["L"], -ABRE_PIERNA["R"], ABRE_DE_PIE, ABRE_ANDANDO, MALLA.name if MALLA else "no hay (medidas sobre los huesos)"))
print("[fred] pies: largo de suela %.3f y %.3f m; apuntan %.1f y %.1f grados hacia fuera"
      % (PIE["L"]["largo"], PIE["R"]["largo"], math.degrees(math.atan2(PIE["L"]["hacia"].x, -PIE["L"]["hacia"].y)), -math.degrees(math.atan2(PIE["R"]["hacia"].x, -PIE["R"]["hacia"].y))))
print("[fred] mano derecha en reposo: va hacia (%.2f, %.2f, %.2f) y la palma mira a (%.2f, %.2f, %.2f)"
      % (MANO_LARGO.x, MANO_LARGO.y, MANO_LARGO.z, MANO_PALMA.x, MANO_PALMA.y, MANO_PALMA.z))
toca = mas_cerca(P_TOCA, MANO_QUE_LLAMA)[0]
nudillo = punta(P_TOCA, "hand.R")
print("[fred] brazo al llamar: hombro adelante %.1f, hacia dentro %.1f, abierto %.1f, codo %.1f grados; la mano toca en (%.3f, %.3f, %.3f), a %.1f mm del contacto acordado (%.2f, %.2f, %.2f); el nudillo (cola de hand.R) queda en (%.3f, %.3f, %.3f); a la manga le sobran %.0f mm"
      % (angulos[0], angulos[1], angulos[3], angulos[2], toca.x, toca.y, toca.z, err * 1000.0, CONTACTO.x, CONTACTO.y, CONTACTO.z, nudillo.x, nudillo.y, nudillo.z, manga(P_TOCA) * 1000.0))
# La hoja: nada del brazo debe pasarla en ningún fotograma, y en los golpes la mano tiene que estar en la madera.
mano = [mas_cerca(p, MANO_QUE_LLAMA)[1] for p in POSES["Fred_Llamar"]]
mangas = [manga(p) for p in POSES["Fred_Llamar"]]
print("[fred] Fred_Llamar: la mano %s la hoja (lo más que se mete: %.1f mm, fotograma %d); en los golpes queda a %.1f y %.1f mm de la madera; a la manga le sobran al menos %.0f mm (fotograma %d)"
      % ("NO atraviesa" if min(mano) > -0.003 else "ATRAVIESA", max(0.0, -min(mano)) * 1000.0, mano.index(min(mano)), mano[GOLPES[0]] * 1000.0, mano[GOLPES[1]] * 1000.0,
         min(mangas) * 1000.0, mangas.index(min(mangas))))
quieto = [manga(p) for n in ("Fred_Parado", "Fred_Esperar") for p in POSES[n]]
print("[fred] parado y esperando, a la manga derecha le sobran entre %.0f y %.0f mm hasta la madera (negativo: la toca)" % (min(quieto) * 1000.0, max(quieto) * 1000.0))
print("[fred] eventos «Golpe» de Fred_Llamar: %.3f s y %.3f s (fotogramas %d y %d a %d fps)" % (GOLPES[0] / FPS, GOLPES[1] / FPS, GOLPES[0], GOLPES[1], FPS))

# Andar: cuánto resbala el pie apoyado (su punto de apoyo debería retroceder justo a la velocidad de marcha).
resbala = []
for l in "LR":
    for i in range(CICLO):
        fa = ((i / float(CICLO)) - ENTRA[l]) % 1.0; fb = (((i + 1) / float(CICLO)) - ENTRA[l]) % 1.0
        if not (fa < APOYO[l] and fb < APOYO[l] and fb > fa):
            continue
        # Los puntos que pisan: el talón hasta que se levanta (0,52 del apoyo) y la puntera desde que baja (0,14).
        pisan = (["talon"] if fb / APOYO[l] <= 0.52 else []) + (["puntera"] if fa / APOYO[l] >= 0.14 else [])
        ma, mb = mundo(ANDAR[i])["foot." + l], mundo(ANDAR[(i + 1) % CICLO])["foot." + l]
        for nombre in pisan:
            q = REPOSO["foot." + l].inverted() @ PIE[l][nombre]
            pa, pb_ = ma @ q, mb @ q
            resbala.append(abs((pb_.y - pa.y) * FPS - V_MARCHA) + abs(pb_.x - pa.x) * FPS)
rod = [angulo_rodilla(p, l) for p in ANDAR for l in "LR"]
cad = [mundo(p)["hips"].translation.z for p in ANDAR]
print("[fred] Fred_Andar: %.2f m/s, pasos de %.2f m; el pie apoyado resbala %.3f m/s de media y %.3f de máximo; cadera entre %.3f y %.3f m; rodillas entre %.0f y %.0f grados; suela más baja %.1f mm, piernas que no llegan: %d"
      % (V_MARCHA, V_MARCHA * CICLO / FPS / 2.0, sum(resbala) / len(resbala), max(resbala), min(cad), max(cad), min(rod), max(rod),
         min(suela_mas_baja(p) for p in ANDAR) * 1000.0, len([c for c in CORTAS if c[0] == "Fred_Andar"])))
if CORTAS:
    print("[fred]   no llegan:", ", ".join("%s f%d %s %.0f mm" % c for c in CORTAS[:12]))
tob = abs((mundo(P_BASE)["foot.L"].translation - mundo(P_BASE)["foot.R"].translation).x)
print("[fred] de pie: tobillos a %.2f m uno de otro (en reposo, a %.2f m); rodillas %.0f y %.0f grados; suela más baja %.1f mm. Esperando: rodilla derecha hasta %.0f grados, suela más baja %.1f mm"
      % (tob, abs(cabeza("foot.L").x - cabeza("foot.R").x), angulo_rodilla(P_BASE, "L"), angulo_rodilla(P_BASE, "R"), suela_mas_baja(P_BASE) * 1000.0,
         max(angulo_rodilla(p, "R") for p in POSES["Fred_Esperar"]), min(suela_mas_baja(p) for p in POSES["Fred_Esperar"]) * 1000.0))

# ---------------------------------------------------------------- Vistas de comprobación (opcional)
if VISTAS:
    os.makedirs(VISTAS, exist_ok=True)
    sc = bpy.context.scene
    # Si el archivo no trae malla, se viste el esqueleto con cajas para poder verlo.
    if not any(o.type == "MESH" for o in bpy.data.objects):
        for b in arm.data.bones:
            if b.name == "root":
                continue
            grosor = {"head": 0.17, "chest": 0.30, "spine": 0.27, "hips": 0.30, "neck": 0.09}.get(b.name, 0.085)
            bpy.ops.mesh.primitive_cube_add(size=1.0)
            caja = bpy.context.active_object
            caja.name = "vista_" + b.name
            caja.scale = (grosor, b.length, grosor * (0.6 if b.name in ("chest", "spine", "hips") else 1.0))
            caja.parent = arm; caja.parent_type = "BONE"; caja.parent_bone = b.name
            caja.matrix_parent_inverse = Matrix.Identity(4)
            caja.location = (0.0, -b.length * 0.5, 0.0)
    # La hoja de la puerta (solo se enseña en Fred_Llamar) y el suelo.
    _c = CONTACTO - HOJA_NORMAL * 0.02 + HOJA_HACIA_BISAGRA * (HACIA_BISAGRA - HACIA_POMO) * 0.5
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(_c.x, _c.y, 1.0))
    hoja = bpy.context.active_object; hoja.name = "vista_hoja"; hoja.scale = (HACIA_BISAGRA + HACIA_POMO, 0.04, 2.0)
    hoja.rotation_euler = (0.0, 0.0, math.atan2(-HOJA_NORMAL.x, HOJA_NORMAL.y))
    bpy.ops.mesh.primitive_plane_add(size=3.0, location=(0.0, 0.0, -0.001))
    bpy.context.active_object.name = "vista_suelo"
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE" if MALLA else "MATERIAL"
    sc.render.resolution_x = 360; sc.render.resolution_y = 520
    sc.render.film_transparent = False
    cam = bpy.data.objects.new("cam_vistas", bpy.data.cameras.new("cam_vistas"))
    sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.3

    def camara(desde, hacia=(0.0, 0.0, 0.95), escala=2.3):
        cam.location = desde
        cam.data.ortho_scale = escala
        d = Vector(hacia) - Vector(desde)
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

    tiras = {"Fred_Andar": [0, 4, 8, 12, 16, 20, 24, 28], "Fred_Parado": [0, 15], "Fred_Llamar": [0, 6, 12, 17, 20, 26, 33, 41, 50, 58, 66],
             "Fred_Esperar": [0, 36, 120, 150, 165, 185, 210, 225]}
    tomas = [("lado", (-6.0, 0.0, 1.0), (0.0, 0.0, 0.95), 2.3), ("frente", (0.0, -6.0, 1.0), (0.0, 0.0, 0.95), 2.3),
             ("tres_cuartos", (-4.0, -4.5, 2.2), (0.0, 0.0, 0.95), 2.3)]
    # Al llamar, la hoja taparía las vistas de frente: se mira desde su lado de la puerta, y la mano de cerca.
    _canto = CONTACTO - HOJA_HACIA_BISAGRA * 5.0 + HOJA_NORMAL * 0.25      # mirando a lo largo de la madera, desde el lado del pomo
    _fred = CONTACTO + HOJA_NORMAL * 5.0 + HOJA_HACIA_BISAGRA * 1.5 + Vector((0.0, 0.0, 0.6))
    _cerca = CONTACTO + HOJA_NORMAL * 0.10 + Vector((0.0, 0.0, -0.05))
    tomas_llamar = [("canto", tuple(_canto), (CONTACTO.x, CONTACTO.y, 0.95), 2.3), ("desde_fred", tuple(_fred), (0.0, 0.0, 0.95), 2.3),
                    ("mano", tuple(_canto + Vector((0.0, 0.0, 0.4))), tuple(_cerca), 0.75),
                    ("mano_arriba", (CONTACTO.x + 0.1, CONTACTO.y + 0.1, 6.0), tuple(_cerca), 0.9)]
    _puno = MALLA.data.shape_keys.key_blocks.get("Puno") if PUNO_CERRADO else None
    for nombre, fotogramas in tiras.items():
        arm.animation_data.action = bpy.data.actions[nombre]
        hoja.hide_render = nombre != "Fred_Llamar"
        if _puno is not None:
            _puno.value = 1.0 if nombre == "Fred_Llamar" else 0.0      # en el juego lo cierra FredLlegada mientras llama
        for vista, desde, hacia, escala in (tomas_llamar if nombre == "Fred_Llamar" else tomas):
            camara(desde, hacia, escala)
            for f in fotogramas:
                sc.frame_set(f)
                sc.render.filepath = os.path.join(VISTAS, "%s_%s_%03d.png" % (nombre, vista, f))
                bpy.ops.render.render(write_still=True)
    if _puno is not None:
        _puno.value = 0.0
    for o in [o for o in bpy.data.objects if o.name.startswith("vista_")] + [cam]:
        bpy.data.objects.remove(o, do_unlink=True)
    print("[fred] vistas en", VISTAS)

arm.animation_data.action = bpy.data.actions["Fred_Esperar"]
bpy.context.scene.frame_set(0)
if SALIDA:
    bpy.ops.wm.save_as_mainfile(filepath=SALIDA)
    print("[fred] guardado", SALIDA)
