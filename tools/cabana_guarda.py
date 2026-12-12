"""Construye la casa del guarda (Edificios/Cabana_Guarda.fbx): una casa forestal de planta casi cuadrada hecha con las
mismas piezas y texturas que la cabaña del pack (Edificios/Cabana.fbx).

  blender -b --factory-startup -P tools/cabana_guarda.py -- <Cabana.fbx> <Cabana_Guarda.fbx> [<copia.blend>]

Del pack se conservan tal cual la puerta de entrada con su marco, la estufa con su tubo y las ventanas (se copian a los
huecos nuevos). Los muros de troncos, el suelo, el porche, el tejado, las correas, los tabiques y el techo del fondo se
generan aquí, con los materiales del pack (Wood_03 troncos, Wood_04 tablas, Rooftile) y la misma
densidad de textura (0,52 repeticiones por metro; el tejado 0,31 × 0,61). No se crea ni se cambia ninguna textura.

Todo se escribe en las coordenadas locales que usa el constructor de Unity (BosqueCabana.cs / MundoBosque.cs):
x hacia la puerta, y hacia arriba, z de lado. En Blender eso es (-x, -z, y).
El frente no se mueve respecto a la cabaña del pack: la pared de la puerta sigue en x de 1,66 a 2,02 y el hueco de la
puerta en z de -0,43 a 0,55, así que la bisagra, el porche y las referencias de Fred siguen valiendo.

Planta (interior de 8,66 × 7,80 m; x de -7,00 a 1,66; z de -3,90 a 3,90):

    fondo (x = -7,00)
    +---------------------+----+------------------+
    |                     | p  |      BAÑO        |
    |     DORMITORIO      | a  +------------------+  x = -4,60
    |                     | s  |    DESPENSA      |
    +----------------  ---+ i. +------------------+  x = -2,66  (tabique mayor, sube hasta el tejado)
    |                              | (murete)     |
    |          SALÓN                    COCINA    |
    |                                             |
    +------------------[puerta]-------------------+  x = 1,66
    z = 3,90          z = 0,06                z = -3,90

Las medidas de esta planta están repetidas en Assets/Scripts/Entorno/MundoBosque.cs (clase PlantaCasa): si se cambia
una aquí, se cambia allí.
"""
import math
import sys

import bpy
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index("--") + 1:]
SRC, DST = args[0], args[1]
BLEND = args[2] if len(args) > 2 else None

# ------------------------------------------------------------------ Medidas (coordenadas locales de la casa)
XF_IN, XF_OUT = 1.66, 2.02          # pared de la puerta (igual que en el pack)
XB_IN, XB_OUT = -7.00, -7.36        # pared del fondo
Z_IN, Z_OUT = 3.90, 4.28            # paredes laterales (a los dos lados)
SUELO = -0.03                       # cara de arriba de las tablas del suelo
BAJO = -0.35                        # hasta dónde bajan muros y tarima por fuera
ALERO = 2.60                        # altura de la cara de abajo del tejado en el alero
VUELO = 4.60                        # medio ancho del tejado (alero)
PEND = 0.424                        # pendiente del tejado (23 grados)
GROSOR_TEJADO = 0.08
X_TEJADO = (-7.62, 4.22)            # el tejado cubre también el porche
PORCHE_X = 4.02                     # borde de la tarima del porche
X_POSTES = 3.83
DENS = 0.52                         # repeticiones de textura por metro (medido en el pack)

X_TAB = (-2.72, -2.60)              # tabique mayor: separa la zona de día (delante) de la de noche (fondo)
Z_PAS = (-1.00, 0.10)               # pasillo (ancho libre)
Z_TAB_DORM = (0.10, 0.20)           # tabique dormitorio | pasillo
Z_TAB_SERV = (-1.10, -1.00)         # tabique pasillo | baño y despensa
X_TAB_BANO = (-4.66, -4.54)         # tabique baño | despensa
X_MURETE = (-2.60, -1.10)           # murete entre salón y cocina (sigue la línea del tabique de servicio)
ALTO_TAB = 2.60                     # los tabiques del fondo llegan al techo de tablas
PUERTA_INT = 0.95                   # ancho de los huecos de las puertas interiores
ALTO_PUERTA_INT = 2.05

HUECO_PUERTA = (-0.43, 0.55, SUELO, 2.25)                   # z0, z1, y0, y1 (pared de la puerta)
VENT_Y = (1.03, 2.25)
V_PEQ, V_GRANDE = 0.92, 1.56                                # anchos de hueco de las dos ventanas del pack
# Ventanas: (nombre, pared, centro a lo largo de la pared, tipo)
VENTANAS = [
    ("Salon_frente",  "frente", 2.45, "peq"),
    ("Cocina_frente", "frente", -2.50, "peq"),
    ("Salon_lado",    "z+", 0.20, "grande"),
    ("Dormitorio",    "z+", -4.90, "grande"),
    ("Cocina_lado",   "z-", -0.85, "grande"),
    ("Bano",          "z-", -5.60, "peq"),
    ("Pasillo",       "fondo", -0.45, "peq"),
]
ESTUFA = (-2.02, 3.32)              # centro de la estufa: rincón del salón entre el tabique mayor y la pared z+
ESTUFA_BOCA = (1.0, -1.0)           # hacia dónde mira la boca (x, z): al centro del salón
TIRANTES_X = (-1.18, 0.24)          # vigas de lado a lado sobre la zona de día


def techo_y(z):
    """Altura de la cara de abajo del tejado sobre un punto a z del eje."""
    return ALERO + (VUELO - abs(z)) * PEND


# ------------------------------------------------------------------ Malla
def B(p):
    """De coordenadas locales de la casa (x, y, z) a Blender."""
    return Vector((-p[0], -p[2], p[1]))


class Malla:
    def __init__(self, nombre, materiales):
        self.nombre = nombre
        self.mats = materiales            # lista de nombres
        self.v, self.caras, self.mi, self.uv = [], [], [], []

    def cara(self, pts, normal, mat, modo="troncos"):
        """Un polígono plano con los puntos en coordenadas locales; «normal» (local) dice hacia dónde mira."""
        pb = [B(p) for p in pts]
        nb = B(normal).normalized()
        n = Vector((0, 0, 0))
        for i in range(len(pb)):
            a, b = pb[i], pb[(i + 1) % len(pb)]
            n += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
        if n.dot(nb) < 0:
            pb.reverse()
        i0 = len(self.v)
        self.v += [tuple(p) for p in pb]
        self.caras.append(list(range(i0, i0 + len(pb))))
        self.mi.append(self.mats.index(mat))
        self.uv += [self._uv(p, nb, modo) for p in pb]

    @staticmethod
    def _uv(p, n, modo):
        # Ejes de la textura sobre la cara. En vertical: «h» es la horizontal de la pared y «arriba» el eje z de Blender.
        if abs(n.z) > 0.9:                       # suelos, techos y tapas: tablas a lo largo de x
            u, v = p.x, p.y
            if modo == "cruzado": u, v = p.y, p.x
            return (u * DENS, v * DENS)
        if modo == "tejado":
            lado = math.copysign(1.0, n.y) if abs(n.y) > 1e-6 else 1.0
            s = math.hypot(1.0, PEND)
            return (p.x * 0.31, lado * p.y * s * 0.61)
        h = p.x if abs(n.y) >= abs(n.x) else p.y
        if abs(n.z) > 0.2:                       # faldones y caras inclinadas
            return (p.x * DENS, math.hypot(p.y, p.z) * DENS)
        if modo == "vertical":                   # tablas de pie
            return (p.z * DENS, h * DENS)
        return (h * DENS, p.z * DENS)            # troncos o tablas tumbadas

    def caja(self, x0, x1, y0, y1, z0, z1, mat, modo="troncos", sin=""):
        """Caja recta. «sin»: caras que no se ponen, con las letras x X y Y z Z (minúscula = lado menor)."""
        x0, x1 = min(x0, x1), max(x0, x1); y0, y1 = min(y0, y1), max(y0, y1); z0, z1 = min(z0, z1), max(z0, z1)
        if "x" not in sin: self.cara([(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], (-1, 0, 0), mat, modo)
        if "X" not in sin: self.cara([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], (1, 0, 0), mat, modo)
        if "y" not in sin: self.cara([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], (0, -1, 0), mat, modo)
        if "Y" not in sin: self.cara([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], (0, 1, 0), mat, modo)
        if "z" not in sin: self.cara([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)], (0, 0, -1), mat, modo)
        if "Z" not in sin: self.cara([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], (0, 0, 1), mat, modo)

    def pared(self, eje, c0, c1, s0, s1, y0, y1, huecos=(), mat="Wood_03", modo="troncos", mat2=None, modo2=None,
              tapas="sST", mat_canto=None):
        """
        Un muro recto con huecos. «eje» es el eje del grosor ('x': el muro corre a lo largo de z; 'z': a lo largo de x),
        c0..c1 el grosor, s0..s1 el largo y y0..y1 el alto. Cada hueco es (s0, s1, y0, y1).
        La cara de c0 lleva mat/modo y la de c1 mat2/modo2 (por defecto, iguales). «tapas»: s y S los cantos de los
        extremos, T el de arriba. Los cantos de los huecos llevan mat_canto (por defecto, el de la cara de c0).
        """
        mat2 = mat2 or mat; modo2 = modo2 or modo; mat_canto = mat_canto or mat
        c0, c1 = min(c0, c1), max(c0, c1)
        ss = sorted({s0, s1} | {h[0] for h in huecos} | {h[1] for h in huecos})
        ys = sorted({y0, y1} | {h[2] for h in huecos} | {h[3] for h in huecos})

        def P(c, s, y):
            return (c, y, s) if eje == "x" else (s, y, c)

        nrm = (lambda sg: (sg, 0, 0)) if eje == "x" else (lambda sg: (0, 0, sg))
        for i in range(len(ss) - 1):
            for j in range(len(ys) - 1):
                sm, ym = (ss[i] + ss[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
                if sm < s0 or sm > s1 or ym < y0 or ym > y1: continue
                if any(h[0] < sm < h[1] and h[2] < ym < h[3] for h in huecos): continue
                a, b, c, d = (ss[i], ys[j]), (ss[i + 1], ys[j]), (ss[i + 1], ys[j + 1]), (ss[i], ys[j + 1])
                self.cara([P(c0, *q) for q in (a, b, c, d)], nrm(-1), mat, modo)
                self.cara([P(c1, *q) for q in (a, b, c, d)], nrm(1), mat2, modo2)
        ns = (lambda sg: (0, 0, sg)) if eje == "x" else (lambda sg: (sg, 0, 0))
        for h in huecos:                          # cantos del hueco (jambas, dintel y alféizar o umbral)
            self.cara([P(c0, h[0], h[2]), P(c1, h[0], h[2]), P(c1, h[0], h[3]), P(c0, h[0], h[3])], ns(1), mat_canto, "vertical")
            self.cara([P(c0, h[1], h[2]), P(c1, h[1], h[2]), P(c1, h[1], h[3]), P(c0, h[1], h[3])], ns(-1), mat_canto, "vertical")
            if h[3] < y1 - 1e-4:
                self.cara([P(c0, h[0], h[3]), P(c1, h[0], h[3]), P(c1, h[1], h[3]), P(c0, h[1], h[3])], (0, -1, 0), mat_canto)
            if h[2] > y0 + 1e-4:
                self.cara([P(c0, h[0], h[2]), P(c1, h[0], h[2]), P(c1, h[1], h[2]), P(c0, h[1], h[2])], (0, 1, 0), mat_canto)
        if "s" in tapas: self.cara([P(c0, s0, y0), P(c1, s0, y0), P(c1, s0, y1), P(c0, s0, y1)], ns(-1), mat_canto, modo)
        if "S" in tapas: self.cara([P(c0, s1, y0), P(c1, s1, y0), P(c1, s1, y1), P(c0, s1, y1)], ns(1), mat_canto, modo)
        if "T" in tapas: self.cara([P(c0, s0, y1), P(c1, s0, y1), P(c1, s1, y1), P(c0, s1, y1)], (0, 1, 0), mat_canto, modo)

    def hexagono(self, a, b, radio, mat="Wood_03", tapas=True):
        """Poste o viga de seis caras entre dos puntos (locales), como los del porche del pack."""
        a, b = Vector(a), Vector(b)
        eje = (b - a).normalized()
        ref = Vector((0, 1, 0)) if abs(eje.y) < 0.9 else Vector((1, 0, 0))
        u = eje.cross(ref).normalized(); w = eje.cross(u).normalized()
        anillo = [u * math.cos(k * math.pi / 3) * radio + w * math.sin(k * math.pi / 3) * radio for k in range(6)]
        for k in range(6):
            p, q = anillo[k], anillo[(k + 1) % 6]
            self.cara([tuple(a + p), tuple(a + q), tuple(b + q), tuple(b + p)], tuple(p + q), mat,
                      "vertical" if abs(eje.y) > 0.9 else "troncos")
        if tapas:
            self.cara([tuple(a + p) for p in anillo], tuple(-eje), mat)
            self.cara([tuple(b + p) for p in anillo], tuple(eje), mat)

    def objeto(self, mats_blender):
        me = bpy.data.meshes.new(self.nombre)
        me.from_pydata(self.v, [], self.caras)
        for nombre in self.mats:
            me.materials.append(mats_blender[nombre])
        me.polygons.foreach_set("material_index", self.mi)
        capa = me.uv_layers.new(name="UVMap")
        for li, uv in enumerate(self.uv):
            capa.data[li].uv = uv
        me.update()
        ob = bpy.data.objects.new(self.nombre, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


# ------------------------------------------------------------------ Pack: lo que se conserva
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
pack = {o.name: o for o in bpy.context.scene.objects}
mats = {}
for m in bpy.data.materials:
    mats.setdefault(m.name.split(".")[0], m)
for falta in ("Wood_03", "Wood_04", "Rooftile", "Glass"):
    if falta not in mats:
        raise SystemExit("[cabana] El pack no trae el material " + falta)


def copia(src, nombre, M):
    o = src.copy()
    o.data = src.data.copy()
    o.name = nombre
    o.data.name = nombre
    bpy.context.scene.collection.objects.link(o)
    o.matrix_world = M @ src.matrix_world
    return o


def giro_y_traslado(centro_src_b, normal_src_b, centro_dst_local, normal_dst_local):
    """Matriz (en Blender) que lleva una pieza de un muro a otro: gira sobre la vertical y traslada."""
    nd = B(normal_dst_local)
    ang = math.atan2(nd.y, nd.x) - math.atan2(normal_src_b[1], normal_src_b[0])
    return Matrix.Translation(B(centro_dst_local)) @ Matrix.Rotation(ang, 4, "Z") @ Matrix.Translation(-Vector(centro_src_b))


# Ventana pequeña del pack (pared de la puerta): marco con cruceta, cristal y cerco. Ventana grande (pared lateral).
PEQ = (("Windows_040", "Marco"), ("Cube_029", "Cristal"), ("Windows_C_003", "Cerco"))
PEQ_CENTRO, PEQ_NORMAL = (-1.84, 1.63, 1.64), (-1.0, 0.0)
GRANDE = (("Windows_C", "Ventana"),)
GRANDE_CENTRO, GRANDE_NORMAL = (0.80, 2.54, 1.64), (0.0, 1.0)
PAREDES = {   # centro del grosor y normal hacia fuera (x, z)
    "frente": ((XF_IN + XF_OUT) / 2, (1, 0)), "fondo": ((XB_IN + XB_OUT) / 2, (-1, 0)),
    "z+": ((Z_IN + Z_OUT) / 2, (0, 1)), "z-": (-(Z_IN + Z_OUT) / 2, (0, -1)),
}
huecos = {"frente": [HUECO_PUERTA], "fondo": [], "z+": [], "z-": []}
for nombre, pared, s, tipo in VENTANAS:
    ancho = V_PEQ if tipo == "peq" else V_GRANDE
    huecos[pared].append((s - ancho / 2, s + ancho / 2, VENT_Y[0], VENT_Y[1]))
    medio, n = PAREDES[pared]
    centro = (medio, 1.64, s) if pared in ("frente", "fondo") else (s, 1.64, medio)
    piezas, c0, n0 = (PEQ, PEQ_CENTRO, PEQ_NORMAL) if tipo == "peq" else (GRANDE, GRANDE_CENTRO, GRANDE_NORMAL)
    M = giro_y_traslado(c0, n0, centro, (n[0], 0, n[1]))
    for src, pieza in piezas:
        # Los nombres empiezan como en el pack (Windows…): el constructor de Unity reconoce así la estructura.
        copia(pack[src], "Windows_" + nombre + ("_" + pieza if len(piezas) > 1 else ""), M)

# La estufa: al rincón del salón, con la boca hacia el centro de la habitación.
estufa = pack["oven_003"]
pts = [estufa.matrix_world @ v.co for v in estufa.data.vertices]
bajos = [p for p in pts if p.z < 1.2]                          # el cuerpo (el tubo sube hasta 4,5 m)
cx = (min(p.x for p in bajos) + max(p.x for p in bajos)) / 2
cy = (min(p.y for p in bajos) + max(p.y for p in bajos)) / 2
# En el pack el cuerpo mide 0,61 de fondo a lo largo de x y 1,00 de ancho a lo largo de y... se orienta por la boca:
# la cara con la puerta de la estufa es la que mira a -y de Blender (z+ local hacia el centro de la cabaña del pack).
BOCA_PACK = (0.0, 1.0)                                        # (x, y) de Blender hacia donde mira la boca en el pack
bd = B((ESTUFA_BOCA[0], 0, ESTUFA_BOCA[1]))
ang = math.atan2(bd.y, bd.x) - math.atan2(BOCA_PACK[1], BOCA_PACK[0])
estufa.matrix_world = (Matrix.Translation(B((ESTUFA[0], 0, ESTUFA[1]))) @ Matrix.Rotation(ang, 4, "Z")
                       @ Matrix.Translation(Vector((-cx, -cy, 0)))) @ estufa.matrix_world

conservar = {"Door_002", "Cube_024", "oven_003"}
for nombre, o in pack.items():
    if nombre not in conservar:
        bpy.data.objects.remove(o, do_unlink=True)

# ------------------------------------------------------------------ Estructura: muros, suelo y porche («hut»)
W3, W4, TEJA = "Wood_03", "Wood_04", "Rooftile"
hut = Malla("hut", [W4, W3])
# Paredes de la puerta y del fondo, de lado a lado; por encima del alero, el hastial de tablas de pie.
for (c_in, c_out), pared in (((XF_IN, XF_OUT), "frente"), ((XB_IN, XB_OUT), "fondo")):
    hut.pared("x", c_in, c_out, -Z_OUT, Z_OUT, BAJO, ALERO, huecos[pared], W3, tapas="sS")
    for c, sg in ((c_in, -1 if c_in < c_out else 1), (c_out, 1 if c_in < c_out else -1)):
        hut.cara([(c, ALERO, -Z_OUT), (c, ALERO, Z_OUT), (c, techo_y(Z_OUT) + 0.03, Z_OUT), (c, techo_y(0) + 0.03, 0),
                  (c, techo_y(Z_OUT) + 0.03, -Z_OUT)], (sg, 0, 0), W3, "vertical")
# Paredes laterales, entre las otras dos. Suben hasta meterse en el tejado: más por dentro que por fuera.
for sg, pared in ((1, "z+"), (-1, "z-")):
    hut.pared("z", sg * Z_IN, sg * Z_OUT, XB_IN, XF_IN, BAJO, ALERO, huecos[pared], W3, tapas="")
    hut.cara([(XB_IN, ALERO, sg * Z_IN), (XF_IN, ALERO, sg * Z_IN), (XF_IN, techo_y(Z_IN) + 0.03, sg * Z_IN),
              (XB_IN, techo_y(Z_IN) + 0.03, sg * Z_IN)], (0, 0, -sg), W3)
    hut.cara([(XB_OUT, ALERO, sg * Z_OUT), (XF_OUT, ALERO, sg * Z_OUT), (XF_OUT, techo_y(Z_OUT) + 0.03, sg * Z_OUT),
              (XB_OUT, techo_y(Z_OUT) + 0.03, sg * Z_OUT)], (0, 0, sg), W3)
# Suelo de tablas (de pared a pared) y su cara de abajo.
hut.caja(XB_IN, XF_IN, BAJO, SUELO, -Z_IN, Z_IN, W4, sin="xXzZ")
# Porche: tarima a todo lo ancho, cuatro postes y la viga que los une.
hut.caja(XF_OUT, PORCHE_X, BAJO, SUELO, -Z_OUT, Z_OUT, W4, sin="x")
for z in (-4.06, -1.40, 1.40, 4.06):
    hut.hexagono((X_POSTES, SUELO - 0.02, z), (X_POSTES, 2.65, z), 0.14)
hut.hexagono((X_POSTES, 2.49, -4.24), (X_POSTES, 2.49, 4.24), 0.11)
for z in (-4.06, 4.06):                                       # dos vigas cortas del poste de esquina a la fachada
    hut.hexagono((XF_OUT, 2.49, z), (X_POSTES, 2.49, z), 0.10)
hut_ob = hut.objeto(mats)

# ------------------------------------------------------------------ Tejado («Cube_018») y correas («Cube_025»)
tej = Malla("Cube_018", [TEJA])
x0, x1 = X_TEJADO
for sg in (1, -1):
    za, zb = 0.0, sg * VUELO
    ya, yb = techo_y(0), techo_y(VUELO)
    g = GROSOR_TEJADO
    nl = (0, 1, sg * PEND)                                    # normal del faldón hacia arriba
    tej.cara([(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], (0, -1, -sg * PEND), TEJA, "tejado")
    tej.cara([(x0, ya + g, za), (x1, ya + g, za), (x1, yb + g, zb), (x0, yb + g, zb)], nl, TEJA, "tejado")
    tej.cara([(x0, yb, zb), (x1, yb, zb), (x1, yb + g, zb), (x0, yb + g, zb)], (0, 0, sg), TEJA, "tejado")
    for x, sx in ((x0, -1), (x1, 1)):
        tej.cara([(x, ya, za), (x, ya + g, za), (x, yb + g, zb), (x, yb, zb)], (sx, 0, 0), TEJA, "tejado")
tej_ob = tej.objeto(mats)

cor = Malla("Cube_025", [W3])
for z in (0.0, -1.50, 1.50, -3.00, 3.00, -4.42, 4.42):       # correas a lo largo de la casa, pegadas al tejado
    arriba = techo_y(abs(z) + 0.055) + 0.02
    cor.caja(x0 + 0.08, x1 - 0.08, arriba - 0.16, arriba, z - 0.055, z + 0.055, W3)
for x in TIRANTES_X:                                         # cerchas de la zona de día: tirante y pendolón
    cor.caja(x - 0.08, x + 0.08, 2.44, 2.62, -Z_IN, Z_IN, W3, sin="zZ")
    cor.caja(x - 0.07, x + 0.07, 2.62, techo_y(0) - 0.12, -0.07, 0.07, W3, modo="vertical", sin="yY")
    for sg in (1, -1):                                        # dos jabalcones del pendolón a los pares
        a, b = Vector((x, 2.70, sg * 0.07)), Vector((x, techo_y(1.50) - 0.16, sg * 1.50))
        cor.hexagono(tuple(a), tuple(b), 0.06, W3, tapas=False)
cor_ob = cor.objeto(mats)

# ------------------------------------------------------------------ Tabiques (tablas de pie) y techo del fondo
TABLA = W4   # tablas grises de pie: las mismas del suelo. (Wood_02, más anaranjada, desentonaba con la paleta apagada.)
tab = Malla("Tabiques", [W4, W3])
PI = PUERTA_INT
# Tabique mayor: de pared a pared; se abre al pasillo sin puerta. Por encima del techo del fondo cierra el desván.
tab.pared("x", X_TAB[0], X_TAB[1], -Z_IN, Z_IN, SUELO, ALTO_TAB, [(Z_PAS[0], Z_PAS[1], SUELO, 2.20)], TABLA, "vertical",
          tapas="", mat_canto=W3)
tab.cara([(X_TAB[1], ALTO_TAB, -Z_IN), (X_TAB[1], ALTO_TAB, Z_IN), (X_TAB[1], techo_y(Z_IN), Z_IN), (X_TAB[1], techo_y(0), 0),
          (X_TAB[1], techo_y(Z_IN), -Z_IN)], (1, 0, 0), TABLA, "vertical")
tab.cara([(X_TAB[0], ALTO_TAB, -Z_IN), (X_TAB[0], ALTO_TAB, Z_IN), (X_TAB[0], techo_y(Z_IN), Z_IN), (X_TAB[0], techo_y(0), 0),
          (X_TAB[0], techo_y(Z_IN), -Z_IN)], (-1, 0, 0), TABLA, "vertical")
# Dormitorio | pasillo: la puerta, cerca del salón.
PUERTA_DORM = (-3.85, -3.85 + PI)
tab.pared("z", Z_TAB_DORM[0], Z_TAB_DORM[1], XB_IN, X_TAB[0], SUELO, ALTO_TAB, [(PUERTA_DORM[0], PUERTA_DORM[1], SUELO, ALTO_PUERTA_INT)],
          TABLA, "vertical", tapas="", mat_canto=W3)
# Pasillo | despensa y baño: dos puertas.
PUERTA_DESP = (-4.10, -4.10 + PI)
PUERTA_BANO = (-6.25, -6.25 + PI)
tab.pared("z", Z_TAB_SERV[0], Z_TAB_SERV[1], XB_IN, X_TAB[0], SUELO, ALTO_TAB,
          [(PUERTA_BANO[0], PUERTA_BANO[1], SUELO, ALTO_PUERTA_INT), (PUERTA_DESP[0], PUERTA_DESP[1], SUELO, ALTO_PUERTA_INT)],
          TABLA, "vertical", tapas="", mat_canto=W3)
# Baño | despensa.
tab.pared("x", X_TAB_BANO[0], X_TAB_BANO[1], -Z_IN, Z_TAB_SERV[0], SUELO, ALTO_TAB, [], TABLA, "vertical", tapas="")
# Murete entre salón y cocina, con su remate y un poste en el extremo, bajo el primer tirante.
tab.pared("z", Z_TAB_SERV[0], Z_TAB_SERV[1], X_MURETE[0], X_MURETE[1] - 0.08, SUELO, 2.44, [], TABLA, "vertical", tapas="T", mat_canto=W3)
tab.caja(X_MURETE[1] - 0.16, X_MURETE[1], SUELO, 2.44, Z_TAB_SERV[0] - 0.03, Z_TAB_SERV[1] + 0.03, W3, modo="vertical", sin="yY")
tab_ob = tab.objeto(mats)

tch = Malla("Techo", [W4, W3])
# Techo de tablas sobre dormitorio, pasillo, baño y despensa (encima queda el desván, cerrado).
tch.caja(XB_IN, X_TAB[0], ALTO_TAB, ALTO_TAB + 0.06, -Z_IN, Z_IN, W4, sin="xXzZ")
for x in (-3.70, -4.80, -5.90):                              # viguetas vistas
    tch.caja(x - 0.06, x + 0.06, ALTO_TAB - 0.14, ALTO_TAB, -Z_IN, Z_IN, W3, sin="YzZ")
# Trampilla del desván, en el techo del pasillo: un cerco de listones y la tapa con las tablas cruzadas.
TRAMPILLA = (-4.62, -3.90, -0.84, -0.06)                      # x0, x1, z0, z1
tx0, tx1, tz0, tz1 = TRAMPILLA
tch.cara([(tx0, ALTO_TAB - 0.025, tz0), (tx1, ALTO_TAB - 0.025, tz0), (tx1, ALTO_TAB - 0.025, tz1), (tx0, ALTO_TAB - 0.025, tz1)],
         (0, -1, 0), W4, "cruzado")
for a, b, c, d in ((tx0 - 0.06, tx0, tz0 - 0.06, tz1 + 0.06), (tx1, tx1 + 0.06, tz0 - 0.06, tz1 + 0.06),
                   (tx0, tx1, tz0 - 0.06, tz0), (tx0, tx1, tz1, tz1 + 0.06)):
    tch.caja(a, b, ALTO_TAB - 0.05, ALTO_TAB, c, d, W3, sin="Y")
tch_ob = tch.objeto(mats)

# ------------------------------------------------------------------ Exportar (mismos ajustes que tools/bosque_split_edificios.py)
if BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
bpy.ops.object.select_all(action="DESELECT")
objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = objs[0]
bpy.ops.export_scene.fbx(
    filepath=DST, use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    path_mode="STRIP", embed_textures=False, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)
print("[cabana] hecho: %s   %d piezas, %d triángulos" % (DST, len(objs), tris))
for o in sorted(objs, key=lambda o: o.name):
    print("[cabana]   %-28s %4d caras" % (o.name, len(o.data.polygons)))
