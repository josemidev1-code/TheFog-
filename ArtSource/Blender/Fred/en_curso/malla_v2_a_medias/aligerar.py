"""Convierte el original de Fred (Tripo, 4,9 M de triángulos) en la malla de juego, con sus texturas horneadas.

  blender -b --factory-startup -P aligerar.py -- <Fred_ref.blend> <carpeta_salida> [triangulos]

Parte siempre del original entero (objeto «Fred_original» de Fred_ref.blend) y deja en <carpeta_salida>:
  Fred_Malla.blend   un solo objeto, la malla «Fred», con el material «Fred» y el mapa UV «UVMap».
  Fred_Color.png     1024 x 1024, sRGB: el color del original horneado (como emisión, sin luz).
  Fred_Normal.png    1024 x 1024, Non-Color: relieve en espacio tangente (Blender/OpenGL, Y+).
  informe.json       recuento, limpieza, UV, desviación respecto al original, reparto por zonas, huecos, horneado.
  vistas/            ligera_cuerpo.png, ligera_detalle.png y ligera_retro.png (si encuentra vistas.py) y ligera_uv.png
                     (el despiece de las UV, cada isla de un color).

No mueve, gira ni escala a Fred: la malla ligera ocupa el mismo sitio que el original (pies en z = 0, mira a -Y,
su derecha es -X). «triangulos» (8.900 si no se dice) es el presupuesto de la reducción; la limpieza de después
quita unas decenas, así que la malla acaba un poco por debajo y nunca por encima.

Pasos:
  1. Copia del original sin UV ni normales personalizadas y reducción uniforme (modificador Decimate) a 250.000
     triángulos (etapa A, la referencia para medir: lo mismo que Fred_media) y a 100.000 (etapa B, de donde sale la
     malla ligera).
  2. Reducción propia por colapso de aristas con cuádricas de error (Garland y Heckbert), medida en un espacio
     escalado por la «longitud de arista deseada» de cada sitio: más fina en la cara, las manos y donde dobla
     (hombros, codos, muñecas, caderas, entrepierna, rodillas, tobillos, cuello), más gruesa en los paños lisos.
     Cada zona del cuerpo tiene su cupo de triángulos: el reparto sale el que se pide, no «más o menos».
  3. El original tiene 116 asas (túneles diminutos: casi todos en el pelo, algunos entre los dedos y en los
     bolsillos). Según avanza la reducción se cortan por su sección de tres aristas y se tapan los dos lados: la
     malla acaba con la topología de una esfera, que es lo que deja desplegar las UV sin sorpresas. A mitad de la
     reducción se aplanan las escamas del pelo (los mechones son láminas finas que, reducidas, quedan en esquirlas).
  4. Limpieza: triángulos largos y finos, nudos (caras que se cruzan, que quedan por dentro o que enseñan el revés);
     sombreado suave con aristas vivas por ángulo.
  5. UV nuevas: pocas islas con las costuras escondidas (cara interior de brazos y piernas, costados, hombros, talón,
     detrás de las orejas), más densidad de textura en la cabeza y las manos, empaquetado con margen. Cada isla se
     comprueba: que sea un disco, que no se pise consigo misma (si se pisa, cortes de alivio o un trozo aparte).
  6. Horneado con Cycles (CPU, «selected to active») desde el original, con una jaula a medida: en cada vértice se
     separa lo justo para quedar por fuera del original sin meterse en la superficie de al lado. El sangrado (16 px)
     y el relleno de los píxeles sin dato se hacen aquí, no en Blender.
  7. Material, comprobaciones (huecos de axilas y entrepierna, desviación, solapes de UV, píxeles sin hornear),
     informe y vistas.

LIMITACIONES: las posiciones de las articulaciones y los planos que separan las zonas están medidos sobre ESTE
modelo (constantes de abajo); con otro personaje hay que revisarlos.

Para depurar: FRED_HASTA=malla|uv para antes y guarda un .blend de ensayo; FRED_CACHE=<carpeta> guarda y reutiliza
la etapa A (ahorra medio minuto por prueba); FRED_DEPURA=1 escribe más detalle; FRED_VISTAS=<ruta de vistas.py>.
"""
import heapq
import json
import math
import os
import subprocess
import sys
import time
from collections import deque

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
REF, OUT = os.path.abspath(argv[0]), os.path.abspath(argv[1])
TRIS = int(argv[2]) if len(argv) > 2 else 8900
TRIS_A = 250000            # etapa A: reducción uniforme, todavía con todo el detalle (referencia para medir)
TRIS_B = 100000            # etapa B: de aquí parte la reducción propia
TEX = 1024                 # lado de las texturas horneadas
MARGEN_PX = 12             # separación entre islas que se pide al empaquetar (el mínimo exigido es 8)
SANGRADO_PX = 16           # sangrado de las texturas más allá del borde de cada isla
PESO_REG = float(os.environ.get("FRED_REG", "0.10"))   # cuánto cuesta mover un vértice a lo largo de la superficie
PESO_PLIEGUE = float(os.environ.get("FRED_PLIEGUE", "1.0"))   # cuánto cuesta que el canto de un pliegue se retire
ANGULO_VIVO = math.radians(60.0)
HASTA = os.environ.get("FRED_HASTA", "")
CACHE = os.environ.get("FRED_CACHE", "")
os.makedirs(OUT, exist_ok=True)
T0 = time.time()
INFORME = {}


def aviso(texto):
    print("[aligerar] %6.0f s  %s" % (time.time() - T0, texto), flush=True)


# ============================================================================================ el modelo
# Articulaciones medidas sobre este modelo (lado izquierdo, +X; el derecho es el simétrico). Hombro, codo, cadera y
# rodilla son el CENTRO de la sección del miembro (medido cortando Fred_media; coincide con las marcas del
# esqueleto): la manga y la pernera son anchas y su superficie queda a 6-12 cm de ese centro.
ART = {
    "hombro": (0.200, 0.063, 1.400), "codo": (0.308, 0.068, 1.110), "muneca": (0.40, 0.00, 0.89), "dedos": (0.42, -0.01, 0.72),
    "cadera": (0.088, 0.015, 0.920), "rodilla": (0.132, 0.034, 0.505), "tobillo": (0.17, 0.04, 0.09),
    "axila": (0.225, 0.05, 1.145),
}
TOBILLO_EJE = (0.154, 0.067, 0.100)      # por donde pasa el eje de la espinilla al llegar a la bota
CUELLO = (0.0, 0.02, 1.50)
ENTREPIERNA = (0.0, 0.01, 0.745)
ZONAS = ["cabeza", "mano_d", "mano_i", "brazo_d", "brazo_i", "tronco", "pierna_d", "pierna_i", "pie_d", "pie_i"]
Z = {n: i for i, n in enumerate(ZONAS)}
# Reparto del presupuesto de triángulos (fracciones del total; suman 1). El lado derecho, algo más: es el que llama
# a la puerta. Respecto a la primera versión, las manos y la cabeza ceden triángulos (tenían el 37 % con el 10 % de
# la superficie) a las piernas y al tronco, que es donde están las rodillas, las caderas y la parte de atrás de los
# hombros.
REPARTO = {"cabeza": float(os.environ.get("FRED_R_CABEZA", "0.192")), "mano_d": float(os.environ.get("FRED_R_MANO_D", "0.070")),
           "mano_i": float(os.environ.get("FRED_R_MANO_I", "0.060")), "brazo_d": float(os.environ.get("FRED_R_BRAZO_D", "0.082")),
           "brazo_i": float(os.environ.get("FRED_R_BRAZO_I", "0.074")), "tronco": float(os.environ.get("FRED_R_TRONCO", "0.252")),
           "pierna_d": float(os.environ.get("FRED_R_PIERNA", "0.095")), "pierna_i": float(os.environ.get("FRED_R_PIERNA", "0.095")),
           "pie_d": float(os.environ.get("FRED_R_PIE", "0.040")), "pie_i": float(os.environ.get("FRED_R_PIE", "0.040"))}
# Longitud de arista deseada en lo liso de cada zona (m). Solo cuenta la proporción dentro de la zona (lo liso
# frente a lo que dobla): el total de cada zona lo fija su cupo.
LARGO_BASE = {"cabeza": 0.014, "mano_d": 0.0105, "mano_i": 0.0115, "brazo_d": 0.032, "brazo_i": 0.034, "tronco": 0.046,
              "pierna_d": 0.044, "pierna_i": 0.044, "pie_d": 0.025, "pie_i": 0.025}


def _unitario(v):
    v = np.array(v, dtype=np.float64)
    return v / np.linalg.norm(v)


def _bisectriz(a, b, c):
    """Dirección media de los tramos a-b y b-c (el eje del miembro al pasar por la articulación b)."""
    a, b, c = (np.array(p, dtype=np.float64) for p in (a, b, c))
    return _unitario(_unitario(b - a) + _unitario(c - b))


# Donde dobla. Cada sitio es un cilindro macizo (centro, eje, medio largo, radio) y dos distancias a él: hasta
# `pleno` la arista deseada es `largo`; de ahí a `fin` vuelve poco a poco a la de la zona.
#   esfera   medio largo 0 y radio 0: lo de siempre, para lo que es delgado (muñeca, tobillo) o un punto (la axila)
#   rodaja   medio largo 0 y radio grande: una banda alrededor del miembro, perpendicular al hueso. Es lo que hace
#            falta en la rodilla, el codo y la cadera: anillos de aristas ALREDEDOR de la articulación, por delante
#            y por detrás, por ancha que sea la pernera. (Con una esfera centrada en el hueso, la primera versión
#            dejaba la corva, el glúteo y la parte de atrás del hombro casi como los paños lisos: la superficie
#            caía fuera de la esfera.)
#   cápsula  medio largo > 0 y radio 0: de la articulación del hombro a la axila, toda la sisa
# `zonas` limita el sitio a esas zonas del mismo lado (la rodaja del codo no debe afinar el costado de la chaqueta).
# `anillos` (0 = nada) encarece, dentro del sitio, mover un vértice A LO LARGO del eje: los pliegues de la pana y
# de la manga van a lo largo del miembro y, sin esto, la reducción guarda muchos vértices por vuelta y pocas
# vueltas, que es justo lo contrario de lo que pide una articulación (triángulos largos que la cruzan).
_EJE_SISA = _unitario(np.array(ART["axila"]) - np.array(ART["hombro"]))
_EJE_CODO = _bisectriz(ART["hombro"], ART["codo"], (0.402, 0.008, 0.889))
_EJE_RODILLA = _bisectriz(ART["cadera"], ART["rodilla"], TOBILLO_EJE)
_L_RODILLA = float(os.environ.get("FRED_L_RODILLA", "0.022"))
_L_CADERA = float(os.environ.get("FRED_L_CADERA", "0.028"))
_AN = float(os.environ.get("FRED_ANILLOS", "0.3"))
#        nombre     largo      centro                                eje               medio  radio  pleno   fin    zonas                 anillos
DOBLA = (
    ("hombro",  0.024,      ART["hombro"],                        None,             0.0,   0.0,   0.105,  0.17,  None,                 0.0),
    ("sisa",    0.027,      tuple(0.5 * (np.array(ART["hombro"]) + np.array(ART["axila"]))),
                                                                  _EJE_SISA,        0.10,  0.0,   0.095,  0.15,  ("tronco", "brazo"),  0.0),
    ("codo",    0.021,      ART["codo"],                          _EJE_CODO,        0.0,   0.12,  0.060,  0.11,  ("brazo",),           _AN),
    ("muneca",  0.013,      ART["muneca"],                        None,             0.0,   0.0,   0.0385, 0.07,  None,                 0.0),
    ("cadera",  _L_CADERA,  (0.090, 0.015, 0.840),                (0.0, 0.0, 1.0),  0.0,   0.20,  0.080,  0.14,  ("tronco", "pierna"), _AN),
    ("rodilla", _L_RODILLA, ART["rodilla"],                       _EJE_RODILLA,     0.0,   0.20,  0.055,  0.12,  ("pierna",),          _AN),
    ("tobillo", 0.020,      ART["tobillo"],                       None,             0.0,   0.0,   0.044,  0.08,  None,                 0.0),
    ("axila",   0.014,      ART["axila"],                         None,             0.0,   0.0,   0.033,  0.06,  None,                 0.0),
)


def lado(p, s):
    """Punto (o dirección) `p` del lado izquierdo llevado al lado `s` (+1 izquierda, -1 derecha)."""
    return np.array([p[0] * s, p[1], p[2]], dtype=np.float64)


# ============================================================================================ mallas como matrices
class Malla:
    """Triángulos de una malla en matrices de numpy, con sus vecindades."""

    def __init__(self, me):
        nv, nf, ne = len(me.vertices), len(me.polygons), len(me.edges)
        co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co)
        self.co = co.reshape(nv, 3).astype(np.float64)
        tri = np.empty(nf * 3, dtype=np.int32); me.polygons.foreach_get("vertices", tri)
        self.tri = tri.reshape(nf, 3)
        ed = np.empty(ne * 2, dtype=np.int32); me.edges.foreach_get("vertices", ed)
        self.ed = ed.reshape(ne, 2)
        ta = np.empty(nf * 3, dtype=np.int32); me.loops.foreach_get("edge_index", ta)
        self.tri_ed = ta.reshape(nf, 3)   # arista j de la cara: une tri[f, j] con tri[f, (j + 1) % 3]
        self.nv, self.nf, self.ne = nv, nf, ne
        self._vecinas = None

    def vecinas(self):
        """Caras vecinas de cada cara por cada una de sus tres aristas (malla cerrada y variedad)."""
        if self._vecinas is None:
            orden = np.argsort(self.tri_ed.ravel(), kind="stable")
            caras = (orden // 3).reshape(self.ne, 2)
            self.ed_caras = caras
            a = caras[self.tri_ed]                       # (nf, 3, 2)
            yo = np.arange(self.nf)[:, None, None]
            self._vecinas = np.where(a[:, :, 0] == yo[:, :, 0], a[:, :, 1], a[:, :, 0])
        return self._vecinas

    def areas(self):
        p = self.co[self.tri]
        return 0.5 * np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1)

    def normales(self):
        p = self.co[self.tri]
        n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
        return n / np.maximum(np.linalg.norm(n, axis=1), 1e-20)[:, None]

    def largos(self):
        """Longitud de las tres aristas de cada cara."""
        p = self.co[self.tri]
        return np.linalg.norm(p[:, [1, 2, 0]] - p, axis=2)


def malla_de(co, tri, nombre, validar=True):
    """Malla de Blender a partir de matrices (vértices y triángulos)."""
    me = bpy.data.meshes.new(nombre)
    nv, nf = len(co), len(tri)
    me.vertices.add(nv); me.loops.add(nf * 3); me.polygons.add(nf)
    me.vertices.foreach_set("co", np.asarray(co, dtype=np.float32).ravel())
    me.loops.foreach_set("vertex_index", np.asarray(tri, dtype=np.int32).ravel())
    me.polygons.foreach_set("loop_start", np.arange(0, nf * 3, 3, dtype=np.int32))
    me.update(calc_edges=True)
    if validar:
        me.validate()
    return me


def crecer(mascara, semillas, ed):
    """Vértices de `mascara` conectados con `semillas` por aristas que no salen de la máscara."""
    dentro = np.zeros(len(mascara), dtype=bool)
    dentro[semillas] = True
    dentro &= mascara
    a, b = ed[:, 0], ed[:, 1]
    ok = mascara[a] & mascara[b]
    a, b = a[ok], b[ok]
    while True:
        antes = int(dentro.sum())
        na = dentro[a] & ~dentro[b]
        nb = dentro[b] & ~dentro[a]
        dentro[b[na]] = True
        dentro[a[nb]] = True
        if int(dentro.sum()) == antes:
            return dentro


def suav(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


# ============================================================================================ zonas del cuerpo
def zonas_vertices(co, ed):
    """Zona de cada vértice (índice en ZONAS), por planos y por conexión.

    mano    más allá del plano de la muñeca (perpendicular al antebrazo)
    brazo   lo que queda fuera del plano de la sisa (casi vertical) y está unido a la mano
    pie     por debajo del tobillo;  pierna: de ahí a un poco por encima de la entrepierna
    cabeza  por encima del plano del cuello;  tronco: lo demás
    """
    z = np.full(len(co), Z["tronco"], dtype=np.int32)
    x, y, zz = co[:, 0], co[:, 1], co[:, 2]
    for s, suf in ((-1.0, "_d"), (1.0, "_i")):
        W, T = lado(ART["muneca"], s), lado(ART["dedos"], s)
        u = (T - W) / np.linalg.norm(T - W)
        fuera = x * s
        m_mano = ((co - W) @ u > 0.0) & (fuera > 0.30)
        A = np.array([0.238 * s, 0.0, 1.15]); B = np.array([0.205 * s, 0.0, 1.45])
        d = B - A
        nrm = np.array([d[2], 0.0, -d[0]]); nrm /= np.linalg.norm(nrm)
        if nrm[0] * s < 0:
            nrm = -nrm
        m_brazo = ((co - A) @ nrm > 0.0) & (zz > 0.60) & (zz < 1.50)
        m_brazo = crecer(m_brazo | m_mano, np.nonzero(m_mano)[0], ed) & ~m_mano
        z[m_brazo] = Z["brazo" + suf]
        z[m_mano] = Z["mano" + suf]
        z[(zz < 0.105) & (fuera > 0.0)] = Z["pie" + suf]
        z[(zz >= 0.105) & (zz < 0.80) & (fuera > 0.0) & (fuera < 0.30)] = Z["pierna" + suf]
    z[(zz - 1.50 - 0.10 * y) > 0.0] = Z["cabeza"]
    return z


def relajar(etq, vec, lar, veces=12):
    """Acorta las fronteras entre etiquetas: una cara pasa a la etiqueta vecina con la que comparte más borde."""
    for _ in range(veces):
        cambios = 0
        for f in np.nonzero((etq[vec] != etq[:, None]).any(1))[0]:
            sumas = {}
            for j in range(3):
                e = int(etq[vec[f, j]])
                sumas[e] = sumas.get(e, 0.0) + lar[f, j]
            mejor = max(sumas, key=sumas.get)
            if mejor != etq[f] and sumas[mejor] > sumas.get(int(etq[f]), 0.0) + 1e-9:
                etq[f] = mejor; cambios += 1
        if not cambios:
            break
    return etq


def zonas_caras(m):
    """Zona de cada cara (la más repetida entre sus vértices), con las fronteras relajadas."""
    zv = zonas_vertices(m.co, m.ed)
    a, b, c = zv[m.tri[:, 0]], zv[m.tri[:, 1]], zv[m.tri[:, 2]]
    zc = np.where(b == c, b, a)
    return zv, relajar(zc, m.vecinas(), m.largos())


def lejos_de(sitio, co, zv, s, suf):
    """Cuánto queda cada vértice fuera de un sitio de DOBLA, en el lado `s`: 0 = dentro de lleno, 1 = fuera."""
    _nombre, _lj, centro, eje, medio, radio, pleno, fin, zonas, _anillos = sitio
    r = co - lado(centro, s)
    if eje is None:
        d = np.linalg.norm(r, axis=1)
    else:
        # distancia al cilindro macizo: lo que sobra a lo largo del eje y lo que sobra hacia fuera
        e = lado(eje, s)
        a = r @ e
        fuera = np.linalg.norm(r - a[:, None] * e, axis=1)
        d = np.hypot(np.maximum(np.abs(a) - medio, 0.0), np.maximum(fuera - radio, 0.0))
    t = suav((d - pleno) / (fin - pleno))
    if zonas is not None:
        t[~np.isin(zv, [Z[n] if n in Z else Z[n + suf] for n in zonas])] = 1.0
    return t


def anillos_de_doblar(co, zv):
    """Eje del hueso y peso en cada vértice, alrededor de las articulaciones que piden anillos (rodilla, codo, cadera)."""
    eje = np.zeros((len(co), 3))
    peso = np.zeros(len(co))
    for sitio in DOBLA:
        if not sitio[9] or sitio[3] is None:
            continue
        for s, suf in ((-1.0, "_d"), (1.0, "_i")):
            w = sitio[9] * (1.0 - lejos_de(sitio, co, zv, s, suf))
            mas = w > peso
            eje[mas] = lado(sitio[3], s)
            peso[mas] = w[mas]
    return eje, peso


def largo_objetivo(co, zv):
    """Longitud de arista deseada en cada vértice (m): la de su zona, más fina donde dobla y donde se mira."""
    L = np.array([LARGO_BASE[n] for n in ZONAS])[zv]
    cab = zv == Z["cabeza"]
    # la cara (delante y por debajo del nacimiento del pelo) más fina que el pelo y la nuca
    cara = suav((0.03 - co[:, 1]) / 0.08) * suav((1.705 - co[:, 2]) / 0.03)
    L[cab] *= (1.30 - 0.50 * cara[cab])
    for J, lj, radio in (((0.0, -0.105, 1.60), 0.008, 0.045), ((0.078, 0.012, 1.60), 0.009, 0.045), ((-0.078, 0.012, 1.60), 0.009, 0.045)):
        t = suav((np.linalg.norm(co - np.array(J), axis=1) - radio * 0.55) / (radio * 0.45))     # nariz y orejas
        L[cab] = np.minimum(L, lj + (L - lj) * t)[cab]
    for sitio in DOBLA:
        nombre, lj = sitio[0], sitio[1]
        for s, suf in ((-1.0, "_d"), (1.0, "_i")):
            f = lj * (0.92 if (s < 0 and nombre in ("hombro", "sisa", "codo", "muneca")) else 1.0)   # la derecha llama a la puerta
            L = np.minimum(L, f + (L - f) * lejos_de(sitio, co, zv, s, suf))
    for J, lj, radio in ((CUELLO, 0.017, 0.10), (ENTREPIERNA, 0.013, 0.07), ((0.0, 0.0, 0.80), 0.026, 0.12)):
        t = suav((np.linalg.norm(co - np.array(J), axis=1) - radio * 0.55) / (radio * 0.45))
        L = np.minimum(L, lj + (L - lj) * t)
    # cuello y solapas de la chaqueta: silueta
    sol = (co[:, 2] > 1.22) & (co[:, 2] < 1.50) & (co[:, 1] < 0.0) & (np.abs(co[:, 0]) < 0.17) & (zv == Z["tronco"])
    L[sol] = np.minimum(L[sol], 0.024)
    # los dos bordes de la chaqueta abierta (con sus botones) y el borde de abajo: son silueta de cerca
    borde = (co[:, 2] > 0.84) & (co[:, 2] <= 1.22) & (co[:, 1] < -0.08) & (np.abs(co[:, 0]) > 0.03) & (np.abs(co[:, 0]) < 0.13) & (zv == Z["tronco"])
    L[borde] = np.minimum(L[borde], 0.030)
    bajo = (co[:, 2] > 0.82) & (co[:, 2] < 0.89) & (zv == Z["tronco"])
    L[bajo] = np.minimum(L[bajo], 0.034)
    return L


def suavizar_campo(v, ed, veces=8):
    n = len(v)
    a, b = ed[:, 0], ed[:, 1]
    cuenta = np.bincount(a, minlength=n) + np.bincount(b, minlength=n)
    for _ in range(veces):
        s = np.bincount(a, weights=v[b], minlength=n) + np.bincount(b, weights=v[a], minlength=n)
        v = 0.5 * v + 0.5 * s / np.maximum(cuenta, 1)
    return v


# ============================================================================================ reducción
def reducir_uniforme(me_base, tris, nombre):
    """Copia de `me_base` reducida a `tris` triángulos con el modificador Decimate (colapso), sin pesos."""
    me = me_base.copy()
    ob = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(ob)
    mod = ob.modifiers.new("Reducir", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = min(1.0, tris / float(len(me.polygons)))
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.scene.objects:
        o.select_set(o is ob)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    me = ob.data
    bpy.data.objects.remove(ob, do_unlink=True)
    me.name = nombre
    return me


def genero(bm):
    return (2 - (len(bm.verts) - len(bm.edges) + len(bm.faces))) // 2


def ciclos_de_tres(bm):
    """Ciclos de tres aristas que no son una cara, del más corto al más largo."""
    res, vistos = [], set()
    vec = {v: set(e.other_vert(v) for e in v.link_edges) for v in bm.verts}
    for e in bm.edges:
        a, b = e.verts
        for c in vec[a] & vec[b]:
            clave = frozenset((a.index, b.index, c.index))
            if clave in vistos:
                continue
            vistos.add(clave)
            if any(c in f.verts for f in e.link_faces):
                continue
            res.append(((a.co - b.co).length + (b.co - c.co).length + (c.co - a.co).length, (a, b, c)))
    res.sort(key=lambda t: t[0])
    return res


def no_separa(bm, ciclo):
    """True si al cortar por el ciclo la malla sigue de una pieza (el ciclo rodea un asa)."""
    ar = [bm.edges.get((ciclo[i], ciclo[(i + 1) % 3])) for i in range(3)]
    if any(e is None or len(e.link_faces) != 2 for e in ar):
        return False
    prohibidas = set(ar)
    f_izq, f_der = ar[0].link_faces
    visto = {f_izq}
    cola = deque([f_izq])
    while cola:
        f = cola.popleft()
        for ed in f.edges:
            if ed in prohibidas:
                continue
            for g in ed.link_faces:
                if g not in visto:
                    if g is f_der:
                        return True
                    visto.add(g); cola.append(g)
    return False


class Colapso:
    """Reducción por colapso de aristas con cuádricas de error (Garland y Heckbert), con cupos por zona.

    El error de cada vértice es la suma, sobre los triángulos de la etapa B que ha ido absorbiendo, de
    área x (distancia al plano del triángulo)², más un término que lo sujeta a su sitio (PESO_REG x área x
    distancia², para que en lo plano los triángulos salgan regulares). Todo ello dividido por L⁴, con L la longitud
    de arista deseada allí: es medir el error en unidades de L, así que donde L es pequeña (cara, manos,
    articulaciones) el mismo error geométrico cuesta más y la malla queda más fina.
    """
    I10 = [0, 0, 0, 0, 1, 1, 1, 2, 2, 3]
    J10 = [0, 1, 2, 3, 1, 2, 3, 2, 3, 3]

    def __init__(self, co, tri, zc, largo, anillos=None):
        self.co, self.tri, self.zc, self.largo = co.copy(), tri.copy(), zc.copy(), largo.copy()
        self.Q = self.cuadricas(self.co, self.tri, self.largo, anillos)
        self.asas = 0
        self.sitios_asas = []

    def cuadricas(self, co, tri, largo, anillos=None):
        """Cuádrica de error de cada vértice (10 coeficientes), a partir de los triángulos que tiene ahora alrededor.

        `anillos` = (eje, peso) por vértice: alrededor de las articulaciones se añade peso x área x (desplazamiento
        a lo largo del hueso)², un plano perpendicular al hueso que pasa por el vértice. Colapsar una arista que va
        a lo largo del miembro sale así más caro que una que lo rodea, y quedan más vueltas de aristas.
        """
        n = len(co)
        p = co[tri]
        nrm = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
        dob = np.linalg.norm(nrm, axis=1)
        area3 = dob / 6.0                                   # un tercio del área para cada vértice
        nu = nrm / np.maximum(dob, 1e-30)[:, None]
        plano = np.concatenate([nu, -(nu * p[:, 0]).sum(1)[:, None]], axis=1)
        K = area3[:, None] * plano[:, self.I10] * plano[:, self.J10]
        Q = np.zeros((n, 10))
        av = np.zeros(n)
        for k in range(3):
            np.add.at(Q, tri[:, k], K)
            np.add.at(av, tri[:, k], area3)
        # Pliegues (dos caras que se doblan una sobre otra más de 120°: el canto de una solapa o del faldón, el
        # fondo de la axila o de la entrepierna): los planos de las dos caras no impiden que el canto se retire
        # hacia dentro. Se añade un plano que pasa por la arista y es perpendicular al canto.
        ar, inv = np.unique(np.sort(np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]), axis=1), axis=0, return_inverse=True)
        caras = np.argsort(inv.ravel(), kind="stable").reshape(-1, 2) % len(tri)
        n1, n2 = nu[caras[:, 0]], nu[caras[:, 1]]
        doblez = np.clip((-0.5 - (n1 * n2).sum(1)) / 0.4, 0.0, 1.0)
        pl = np.nonzero(doblez > 0.0)[0]
        if len(pl):
            a_, b_ = ar[pl, 0], ar[pl, 1]
            r = np.cross(co[b_] - co[a_], n1[pl] - n2[pl])
            r /= np.maximum(np.linalg.norm(r, axis=1), 1e-30)[:, None]
            plano_r = np.concatenate([r, -(r * co[a_]).sum(1)[:, None]], axis=1)
            Kr = (PESO_PLIEGUE * doblez[pl] * (area3[caras[pl, 0]] + area3[caras[pl, 1]]))[:, None] * plano_r[:, self.I10] * plano_r[:, self.J10]
            np.add.at(Q, a_, Kr); np.add.at(Q, b_, Kr)
        w = PESO_REG * av
        Q[:, 0] += w; Q[:, 4] += w; Q[:, 7] += w
        Q[:, 3] -= w * co[:, 0]; Q[:, 6] -= w * co[:, 1]; Q[:, 8] -= w * co[:, 2]
        Q[:, 9] += w * (co * co).sum(1)
        if anillos is not None:
            eje, peso = anillos
            plano_e = np.concatenate([eje, -(eje * co).sum(1)[:, None]], axis=1)
            Q += (peso * av)[:, None] * plano_e[:, self.I10] * plano_e[:, self.J10]
        return Q / (largo ** 4)[:, None]

    def alisar_pelo(self, veces=8):
        """Aplana las escamas del pelo: los mechones del original son láminas finas y, reducidos, quedan como esquirlas.

        Solo en el pelo (la cabeza menos la cara y las orejas): los vértices de las aristas donde la superficie se
        dobla sobre sí misma más de 107° se llevan hacia la media de sus vecinos, hasta que no quedan dobleces o
        `veces` pasadas. Después se rehacen las cuádricas del pelo con la forma nueva, para que la reducción que
        sigue no intente volver a la de antes. El relieve de los mechones lo pone luego el mapa de normales.
        Devuelve (vértices movidos, desplazamiento máximo en m).
        """
        me_tmp = malla_de(self.co, self.tri, "tmp_pelo", validar=False)
        m = Malla(me_tmp)
        bpy.data.meshes.remove(me_tmp)
        m.vecinas()
        zv = zonas_vertices(m.co, m.ed)
        x, y, z = m.co[:, 0].copy(), m.co[:, 1].copy(), m.co[:, 2].copy()
        oreja = (np.abs(x) > 0.064) & (z < 1.665) & (y < 0.055)
        pelo = (zv == Z["cabeza"]) & ~oreja & ((z > 1.69) | (y > 0.02) | ((np.abs(x) > 0.05) & (z > 1.64)))
        a, b = m.ed[:, 0], m.ed[:, 1]
        cuenta = np.maximum(np.bincount(a, minlength=m.nv) + np.bincount(b, minlength=m.nv), 1)
        co0 = m.co.copy()
        for _ in range(veces):
            nrm = m.normales()
            doblada = (nrm[m.ed_caras[:, 0]] * nrm[m.ed_caras[:, 1]]).sum(1) < -0.3
            mover = np.zeros(m.nv, dtype=bool)
            mover[m.ed[doblada].ravel()] = True
            mover &= pelo
            if not mover.any():
                break
            media = np.stack([np.bincount(a, weights=m.co[b, k], minlength=m.nv) + np.bincount(b, weights=m.co[a, k], minlength=m.nv) for k in range(3)], axis=1) / cuenta[:, None]
            m.co[mover] = 0.5 * m.co[mover] + 0.5 * media[mover]
        d = np.linalg.norm(m.co - co0, axis=1)
        self.co = m.co
        self.Q[pelo] = self.cuadricas(self.co, self.tri, self.largo)[pelo]
        return int((d > 1e-7).sum()), float(d.max())

    def reducir(self, objetivo, cupo):
        """Colapsa aristas, de la más barata a la más cara, hasta `objetivo` triángulos; ninguna zona baja de su cupo."""
        P, F, Q = self.co.tolist(), self.tri.tolist(), self.Q.tolist()
        zc, largo = self.zc.tolist(), self.largo.tolist()
        n, m = len(P), len(F)
        cuenta = np.bincount(self.zc, minlength=len(ZONAS)).tolist()
        vf = [set() for _ in range(n)]
        for f, (a, b, c) in enumerate(F):
            vf[a].add(f); vf[b].add(f); vf[c].add(f)
        viva_v, viva_c, sello = [True] * n, [True] * m, [0] * n
        monton = []

        def coste(a, b):
            qa, qb = Q[a], Q[b]
            a00 = qa[0] + qb[0]; a01 = qa[1] + qb[1]; a02 = qa[2] + qb[2]; b0 = qa[3] + qb[3]
            a11 = qa[4] + qb[4]; a12 = qa[5] + qb[5]; b1 = qa[6] + qb[6]
            a22 = qa[7] + qb[7]; b2 = qa[8] + qb[8]; c0 = qa[9] + qb[9]
            pa, pb = P[a], P[b]
            dx, dy, dz = pb[0] - pa[0], pb[1] - pa[1], pb[2] - pa[2]
            l2 = dx * dx + dy * dy + dz * dz
            m00 = a11 * a22 - a12 * a12; m01 = a01 * a22 - a12 * a02; m02 = a01 * a12 - a11 * a02
            det = a00 * m00 - a01 * m01 + a02 * m02
            tr = a00 + a11 + a22
            x = None
            if det > 1e-10 * tr * tr * tr:
                # mínimo de la cuádrica: A p = -b (regla de Cramer)
                inv = -1.0 / det
                x = (b0 * m00 - a01 * (b1 * a22 - a12 * b2) + a02 * (b1 * a12 - a11 * b2)) * inv
                y = (a00 * (b1 * a22 - a12 * b2) - b0 * m01 + a02 * (a01 * b2 - b1 * a02)) * inv
                z = (a00 * (a11 * b2 - b1 * a12) - a01 * (a01 * b2 - b1 * a02) + b0 * m02) * inv
                ex, ey, ez = x - 0.5 * (pa[0] + pb[0]), y - 0.5 * (pa[1] + pb[1]), z - 0.5 * (pa[2] + pb[2])
                if ex * ex + ey * ey + ez * ez > l2:
                    x = None                               # se ha ido lejos de la arista: no vale
            if x is None:
                # mínimo a lo largo de la arista
                gx = a00 * pa[0] + a01 * pa[1] + a02 * pa[2] + b0
                gy = a01 * pa[0] + a11 * pa[1] + a12 * pa[2] + b1
                gz = a02 * pa[0] + a12 * pa[1] + a22 * pa[2] + b2
                den = dx * (a00 * dx + a01 * dy + a02 * dz) + dy * (a01 * dx + a11 * dy + a12 * dz) + dz * (a02 * dx + a12 * dy + a22 * dz)
                t = 0.5 if den <= 1e-300 else min(1.0, max(0.0, -(gx * dx + gy * dy + gz * dz) / den))
                x, y, z = pa[0] + t * dx, pa[1] + t * dy, pa[2] + t * dz
            err = (x * (a00 * x + 2.0 * (a01 * y + a02 * z + b0)) + y * (a11 * y + 2.0 * (a12 * z + b1)) + z * (a22 * z + 2.0 * b2) + c0)
            return (err if err > 0.0 else 0.0), x, y, z

        aristas = np.unique(np.sort(np.concatenate([self.tri[:, [0, 1]], self.tri[:, [1, 2]], self.tri[:, [2, 0]]]), axis=1), axis=0).tolist()
        for a, b in aristas:
            c, x, y, z = coste(a, b)
            monton.append((c, a, b, 0, 0, x, y, z))
        heapq.heapify(monton)
        total = m
        sqrt = math.sqrt
        while total > objetivo and monton:
            c, a, b, sa, sb, x, y, z = heapq.heappop(monton)
            if sello[a] != sa or sello[b] != sb or not viva_v[a] or not viva_v[b]:
                continue
            fa, fb = vf[a], vf[b]
            comunes = fa & fb
            if len(comunes) != 2:
                continue
            # cupos
            f1, f2 = comunes
            z1, z2 = zc[f1], zc[f2]
            if z1 == z2:
                if cuenta[z1] - 2 < cupo[z1]:
                    continue
            elif cuenta[z1] - 1 < cupo[z1] or cuenta[z2] - 1 < cupo[z2]:
                continue
            # condición del enlace: los únicos vecinos comunes de a y b son los dos vértices opuestos (si no, se pellizca)
            na = set(); nb = set()
            for f in fa:
                na.update(F[f])
            for f in fb:
                nb.update(F[f])
            if len(na & nb) != 4:
                continue
            # que ninguna cara se dé la vuelta ni se quede en aguja. Si uno de los dos vértices solo tiene tres caras
            # (la punta de un pico o el fondo de un hoyo diminuto) no se mira: quitarlo deja el triángulo de su base.
            vale = True
            for f in (() if (len(fa) == 3 or len(fb) == 3) else (fa | fb)):
                if f == f1 or f == f2:
                    continue
                v0, v1, v2 = F[f]
                p0, p1, p2 = P[v0], P[v1], P[v2]
                ux, uy, uz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
                wx, wy, wz = p2[0] - p0[0], p2[1] - p0[1], p2[2] - p0[2]
                vx, vy, vz = p2[0] - p1[0], p2[1] - p1[1], p2[2] - p1[2]
                nx, ny, nz = uy * wz - uz * wy, uz * wx - ux * wz, ux * wy - uy * wx
                n1 = nx * nx + ny * ny + nz * nz
                antes = sqrt(n1) / (ux * ux + uy * uy + uz * uz + wx * wx + wy * wy + wz * wz + vx * vx + vy * vy + vz * vz + 1e-300)
                if v0 == a or v0 == b:
                    p0 = (x, y, z)
                elif v1 == a or v1 == b:
                    p1 = (x, y, z)
                else:
                    p2 = (x, y, z)
                ux, uy, uz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
                wx, wy, wz = p2[0] - p0[0], p2[1] - p0[1], p2[2] - p0[2]
                vx, vy, vz = p2[0] - p1[0], p2[1] - p1[1], p2[2] - p1[2]
                mx, my, mz = uy * wz - uz * wy, uz * wx - ux * wz, ux * wy - uy * wx
                n2 = mx * mx + my * my + mz * mz
                if nx * mx + ny * my + nz * mz <= 0.1 * sqrt(n1 * n2):
                    vale = False; break
                # calidad = 3,4641 x |n| / suma de lados al cuadrado (1 = equilátero); por debajo de 0,15 es una aguja
                ahora = sqrt(n2) / (ux * ux + uy * uy + uz * uz + wx * wx + wy * wy + wz * wz + vx * vx + vy * vy + vz * vz + 1e-300)
                if ahora < 0.0433 and ahora < antes:
                    vale = False; break
            if not vale:
                continue
            # colapso: b se funde en a
            for f in (f1, f2):
                viva_c[f] = False
                cuenta[zc[f]] -= 1
                for v in F[f]:
                    vf[v].discard(f)
            for f in fb:
                Ff = F[f]
                Ff[Ff.index(b)] = a
                fa.add(f)
            vf[b] = set()
            viva_v[b] = False
            P[a] = [x, y, z]
            qa, qb = Q[a], Q[b]
            Q[a] = [qa[i] + qb[i] for i in range(10)]
            if largo[b] < largo[a]:
                largo[a] = largo[b]
            sello[a] += 1
            total -= 2
            vecinos = set()
            for f in fa:
                vecinos.update(F[f])
            vecinos.discard(a)
            sa = sello[a]
            for v in vecinos:
                c, x, y, z = coste(a, v)
                heapq.heappush(monton, (c, a, v, sa, sello[v], x, y, z))
        # compactar
        vv = np.array(viva_v); cc = np.array(viva_c)
        nuevo = np.cumsum(vv) - 1
        self.co = np.array(P)[vv]
        self.Q = np.array(Q)[vv]
        self.largo = np.array(largo)[vv]
        self.tri = nuevo[np.array(F, dtype=np.int64)[cc]].astype(np.int32)
        self.zc = np.array(zc, dtype=np.int32)[cc]
        return total

    def quitar_asas(self):
        """Corta cada asa por un ciclo de tres aristas y tapa los dos lados con un triángulo. Devuelve (cortadas, género)."""
        me = malla_de(self.co, self.tri, "tmp_asas")
        bm = bmesh.new(); bm.from_mesh(me)
        n0, m0 = len(bm.verts), len(bm.faces)
        cortadas, tapas, copias = 0, set(), []
        for _ in range(40):
            if genero(bm) == 0:
                break
            bm.verts.index_update()
            usados, hechos = set(), 0
            for _per, c in ciclos_de_tres(bm):
                if any(v in usados for v in c) or not no_separa(bm, c):
                    continue
                ar = [bm.edges.get((c[i], c[(i + 1) % 3])) for i in range(3)]
                self.sitios_asas.append([round(v, 3) for v in (c[0].co + c[1].co + c[2].co) / 3.0])
                bmesh.ops.split_edges(bm, edges=ar)
                pend = set(e for e in bm.edges if e.is_boundary)
                seis = []
                while pend:                                   # dos lazos de tres aristas: una tapa cada uno
                    e = pend.pop()
                    lazo = [e.verts[0], e.verts[1]]
                    while True:
                        sig = [x for x in lazo[-1].link_edges if x in pend]
                        if not sig:
                            break
                        pend.discard(sig[0])
                        o = sig[0].other_vert(lazo[-1])
                        if o is lazo[0]:
                            break
                        lazo.append(o)
                    bm.faces.new(lazo)
                    tapas.update(lazo)
                    seis.extend(lazo)
                for v in seis:                                # los vértices nuevos heredan la cuádrica del que duplican
                    if v not in c:
                        copias.append((v, min(c, key=lambda o: (o.co - v.co).length_squared)))
                for v in c:
                    usados.add(v)
                    usados.update(e.other_vert(v) for e in v.link_edges)
                hechos += 1
            cortadas += hechos
            if not hechos:
                break
        # Cada tapa queda en el fondo de un hoyo: se sube hacia el borde (media de sus vecinos) para que la reducción
        # siguiente se lo lleve sin dejar picos ni membranas pegadas una a otra.
        for _ in range(8):
            nuevas = {v: sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) for v in tapas if v.is_valid}
            for v, p in nuevas.items():
                v.co = v.co.lerp(p, 0.6)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        g = genero(bm)
        if cortadas:
            bm.verts.index_update()
            Q = np.concatenate([self.Q, np.zeros((len(bm.verts) - n0, 10))])
            largo = np.concatenate([self.largo, np.zeros(len(bm.verts) - n0)])
            for v, o in copias:
                Q[v.index] = Q[o.index]
                largo[v.index] = largo[o.index]
            self.largo = largo
            bm.to_mesh(me)
            m = Malla(me)
            zona_v = np.zeros(m.nv, dtype=np.int32)
            zona_v[m.tri[:m0].ravel()] = np.repeat(self.zc, 3)
            self.zc = np.concatenate([self.zc, zona_v[m.tri[m0:, 0]]])
            self.co, self.tri, self.Q = m.co, m.tri, Q
            self.asas += cortadas
        bm.free()
        bpy.data.meshes.remove(me)
        return cortadas, g


# ============================================================================================ limpieza
def cruces(m):
    """Pares de triángulos que se cortan (la superficie se atraviesa a sí misma), compartan o no un vértice."""
    # Con el mismo árbol a los dos lados, Blender descarta los pares que comparten arista y da por cruzados los que
    # comparten un vértice solo si se cortan a lo largo de un segmento (más largo que la raíz del umbral: 0,03 mm).
    arbol = BVHTree.FromPolygons(m.co.tolist(), m.tri.tolist(), epsilon=1e-9)
    return [(a, b) for a, b in arbol.overlap(arbol) if a < b]


def caras_por_dentro(m):
    """Caras mal puestas: las que tienen su lado de fuera dentro del sólido y las que enseñan el revés.

    Dos pruebas con rayos (la de cruces no ve los abanicos de triángulos plegados sobre sí mismos ni las láminas
    dobladas en plano, porque comparten vértices):
      por dentro   desde un punto pegado a la cara, por su lado de fuera, tres rayos hacia fuera: si lo primero que
                   tocan es el revés de otra cara, ese punto estaba dentro
      del revés    desde lejos, por el lado de dentro de la cara, tres rayos hacia ella: si llegan a la cara sin
                   tropezar antes con nada, su revés se ve desde fuera (en el juego sería un agujero)
    """
    arbol = BVHTree.FromPolygons(m.co.tolist(), m.tri.tolist(), epsilon=0.0)
    nrm, cen = m.normales(), m.co[m.tri].mean(1)
    malas = np.zeros(m.nf, dtype=bool)
    desvios = (Vector((0.0, 0.0, 0.0)), Vector((0.31, 0.17, 0.23)), Vector((-0.27, 0.33, -0.19)))
    for f in range(m.nf):
        n = Vector(nrm[f])
        c = Vector(cen[f])
        origen = c + n * 3e-4
        votos = 0
        for dv in desvios:
            d = (n + dv).normalized()
            _loc, nh, idx, _dist = arbol.ray_cast(origen, d)
            if idx is not None and nh.dot(d) > 0.0:
                votos += 1
        if votos >= 2:
            malas[f] = True
            continue
        for dv in desvios:
            d = (n + dv * 0.5).normalized()
            _loc, _nh, idx, _dist = arbol.ray_cast(c - d * 3.0, d)
            if idx == f:
                malas[f] = True
                break
    return malas


def deshacer_nudos(me, pasadas=20):
    """Quita los nudos: triángulos que se cruzan con otros o que han quedado por dentro del sólido.

    Salen donde dos paredes casi pegadas (un mechón de pelo y el hueco de debajo, el surco entre dos dedos) se
    atraviesan al reducir. Cada triángulo anudado se quita colapsando su arista más corta (dos vértices unidos por
    una arista, nunca dos superficies distintas) si la malla sigue siendo variedad; se repite hasta que no quedan.
    Devuelve (cruces antes, después, caras por dentro antes, después, aristas colapsadas).
    """
    colapsadas = 0
    inicial = None
    for pasada in range(pasadas + 1):
        m = Malla(me)
        quedan, dentro = cruces(m), caras_por_dentro(m)
        if inicial is None:
            inicial = (len(quedan), int(dentro.sum()))
        malas = set(np.nonzero(dentro)[0].tolist()) | set(f for par in quedan for f in par)
        if os.environ.get("FRED_DEPURA"):
            aviso("DEPURA nudos, pasada %d: %d cruces, %d caras por dentro" % (pasada, len(quedan), int(dentro.sum())))
        if not malas or pasada == pasadas:
            break
        bm = bmesh.new(); bm.from_mesh(me)
        bm.faces.ensure_lookup_table(); bm.verts.index_update()
        usados, hechos = set(), 0
        for f in [bm.faces[i] for i in sorted(malas)]:
            if not f.is_valid or any(v.index in usados for v in f.verts):
                continue
            for e in sorted(f.edges, key=lambda x: x.calc_length()):
                v1, v2 = e.verts
                if len(e.link_faces) != 2:
                    continue
                n1 = set(x.other_vert(v1) for x in v1.link_edges); n2 = set(x.other_vert(v2) for x in v2.link_edges)
                opuestos = set(v for g in e.link_faces for v in g.verts if v is not v1 and v is not v2)
                if (n1 & n2) != opuestos or len(opuestos) != 2 or any(len(v.link_edges) <= 3 for v in opuestos):
                    continue
                usados.update(v.index for v in (n1 | n2))
                usados.update((v1.index, v2.index))
                bmesh.ops.collapse(bm, edges=[e], uvs=False)
                hechos += 1
                break
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
        me.update()
        colapsadas += hechos
        if not hechos:
            break
    return inicial[0], len(quedan), inicial[1], int(dentro.sum()), colapsadas


def _aspecto(f):
    l = sorted(e.calc_length() for e in f.edges)
    return l[2] * l[2] / max(2.0 * f.calc_area(), 1e-18) * 0.8660254


def quitar_agujas(me, aspecto_max=6.0, corta_max=0.04):
    """Quita los triángulos largos y finos que queden: colapsa su arista corta (aguja) o gira la larga (aplastado).

    Solo se funden dos vértices unidos por una arista (nunca superficies cercanas pero distintas), y solo si la
    malla sigue siendo variedad y ninguna cara de alrededor se da la vuelta. Devuelve (colapsadas, giradas).
    """
    bm = bmesh.new(); bm.from_mesh(me)
    colapsadas = giradas = 0

    def colapsable(e):
        v1, v2 = e.verts
        if len(e.link_faces) != 2:
            return False
        n1 = set(x.other_vert(v1) for x in v1.link_edges); n2 = set(x.other_vert(v2) for x in v2.link_edges)
        opuestos = set(v for f in e.link_faces for v in f.verts if v is not v1 and v is not v2)
        if (n1 & n2) != opuestos or len(opuestos) != 2 or any(len(v.link_edges) <= 3 for v in opuestos):
            return False
        # en un pliegue (el fondo de la axila, el canto del faldón) no: colapsar ahí cierra el hueco o se come el canto
        for v in (v1, v2):
            for x in v.link_edges:
                if len(x.link_faces) == 2 and x.link_faces[0].normal.dot(x.link_faces[1].normal) < -0.3:
                    return False
        # cuanto más larga la arista, menos se deja cambiar la forma: las cortas pueden aplanar un escalón de
        # milímetros; las largas solo se colapsan dentro de un paño plano
        largo = e.calc_length()
        minimo = 0.3 if largo < 0.005 else (0.8 if largo < 0.012 else 0.95)
        p = (v1.co + v2.co) * 0.5
        for v in (v1, v2):
            for f in v.link_faces:
                if f in e.link_faces:
                    continue
                q = [p if w is v else w.co for w in f.verts]
                nn = (q[1] - q[0]).cross(q[2] - q[0])
                if nn.length < 1e-12 or nn.normalized().dot(f.normal) < minimo:
                    return False
        return True

    def girar(f1, e):
        if len(e.link_faces) != 2:
            return False
        f2 = e.link_faces[0] if e.link_faces[1] is f1 else e.link_faces[1]
        a, b = e.verts
        c = next(v for v in f1.verts if v is not a and v is not b)
        d = next(v for v in f2.verts if v is not a and v is not b)
        # Vale entre caras casi coplanarias (20°) o si el triángulo malo está aplastado del todo (su tercer vértice
        # cae a menos de 1,5 mm de la arista larga): entonces girar la arista no cambia la superficie.
        altura = 2.0 * f1.calc_area() / max(e.calc_length(), 1e-12)
        if altura < 0.0015:
            n = f2.normal.copy()
        elif f1.normal.dot(f2.normal) > 0.94:
            n = (f1.normal + f2.normal).normalized()
        else:
            return False
        if bm.edges.get((c, d)) is not None:
            return False
        # el cuadrilátero a-c-b-d tiene que ser convexo: c y d a lados distintos de a-b, y a y b a lados distintos de c-d
        if (b.co - a.co).cross(c.co - a.co).dot(n) * (b.co - a.co).cross(d.co - a.co).dot(n) > 0:
            return False
        if (d.co - c.co).cross(a.co - c.co).dot(n) * (d.co - c.co).cross(b.co - c.co).dot(n) >= 0:
            return False

        def asp(p, q, r):
            l = sorted(((p - q).length, (q - r).length, (r - p).length))
            return l[2] * l[2] / max((q - p).cross(r - p).length, 1e-18) * 0.8660254
        antes = max(_aspecto(f1), _aspecto(f2))
        despues = max(asp(a.co, c.co, d.co), asp(b.co, c.co, d.co))
        if despues > 0.6 * antes:
            return False
        return bmesh.utils.edge_rotate(e, True) is not None

    for _ in range(8):
        cambios = 0
        malas = sorted((f for f in bm.faces if _aspecto(f) > aspecto_max), key=_aspecto, reverse=True)
        for f in malas:
            if not f.is_valid:
                continue
            ar = sorted(f.edges, key=lambda e: e.calc_length())
            if ar[0].calc_length() < 0.4 * ar[2].calc_length() and ar[0].calc_length() < corta_max and colapsable(ar[0]):
                bmesh.ops.collapse(bm, edges=[ar[0]], uvs=False)
                colapsadas += 1; cambios += 1
            elif girar(f, ar[2]):
                giradas += 1; cambios += 1
            bm.normal_update()
        if not cambios:
            break
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    me.update()
    return colapsadas, giradas


def orientar(me):
    """Todas las caras con la misma orientación y la normal hacia fuera (volumen con signo positivo)."""
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bm.calc_volume(signed=True) < 0.0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    me.update()


def recuento(me):
    """Limpieza de la superficie: bordes, variedad, piezas, caras nulas o repetidas, orientación."""
    bm = bmesh.new(); bm.from_mesh(me)
    r = {
        "triangulos": len(bm.faces), "vertices": len(bm.verts), "aristas": len(bm.edges),
        "caras_no_triangulo": sum(1 for f in bm.faces if len(f.verts) != 3),
        "aristas_de_borde": sum(1 for e in bm.edges if e.is_boundary),
        "aristas_no_variedad": sum(1 for e in bm.edges if not e.is_manifold and not e.is_boundary),
        "vertices_no_variedad": sum(1 for v in bm.verts if not v.is_manifold),
        "caras_de_area_nula": sum(1 for f in bm.faces if f.calc_area() < 1e-9),
        "caras_duplicadas": len(bm.faces) - len(set(frozenset(v.index for v in f.verts) for f in bm.faces)),
        "genero": genero(bm),
    }
    visto, piezas = set(), 0
    for v in bm.verts:
        if v in visto:
            continue
        piezas += 1
        pila = [v]; visto.add(v)
        while pila:
            w = pila.pop()
            for e in w.link_edges:
                o = e.other_vert(w)
                if o not in visto:
                    visto.add(o); pila.append(o)
    r["piezas_sueltas"] = piezas
    r["volumen_m3"] = round(bm.calc_volume(signed=True), 5)       # positivo: normales hacia fuera
    # orientación coherente: las dos caras de cada arista la recorren en sentidos opuestos
    r["aristas_con_orientacion_incoherente"] = sum(1 for e in bm.edges if len(e.link_loops) == 2 and e.link_loops[0].vert is e.link_loops[1].vert)
    r["normales_hacia_fuera"] = r["volumen_m3"] > 0 and r["aristas_con_orientacion_incoherente"] == 0
    bm.free()
    return r


def calidad(m):
    """Razón de aspecto de cada triángulo: lado mayor / altura, normalizada (1 = equilátero)."""
    area, lmax = m.areas(), m.largos().max(1)
    return lmax * lmax / np.maximum(2.0 * area, 1e-18) * (math.sqrt(3.0) / 2.0)


def cortes(co, tri, z):
    """Corte horizontal a la altura z: lista de trozos (xmin, xmax, ymin, ymax), de izquierda a derecha en x."""
    zc = co[tri][:, :, 2]
    t = tri[(zc.min(1) < z) & (zc.max(1) >= z)]
    padre = {int(i): int(i) for i in np.unique(t)}

    def raiz(a):
        while padre[a] != a:
            padre[a] = padre[padre[a]]; a = padre[a]
        return a
    for a, b, c in t.tolist():
        ra, rb, rc = raiz(a), raiz(b), raiz(c)
        padre[rb] = ra; padre[rc] = ra
    grupos = {}
    for a, b, c in t.tolist():
        r = raiz(a)
        for u, v in ((a, b), (b, c), (c, a)):
            zu, zv = co[u, 2], co[v, 2]
            if (zu < z) != (zv < z):
                grupos.setdefault(r, []).append(co[u] + (z - zu) / (zv - zu) * (co[v] - co[u]))
    res = []
    for g in grupos.values():
        p = np.array(g)
        res.append((float(p[:, 0].min()), float(p[:, 0].max()), float(p[:, 1].min()), float(p[:, 1].max())))
    res.sort()
    return res


def grandes(co, tri, z):
    """Trozos del corte que son un miembro o el tronco: más de 4 cm en x y en y, y no metidos dentro de otro."""
    gr = [c for c in cortes(co, tri, z) if c[1] - c[0] > 0.04 and c[3] - c[2] > 0.04]
    return [c for c in gr if not any(o is not c and o[0] <= c[0] and o[1] >= c[1] and o[2] <= c[2] and o[3] >= c[3] for o in gr)]


def apices(co, tri):
    """Altura (m) a la que se cierra cada hueco: la más alta a la que el corte aún da los trozos separados (bisección)."""
    def abierto(z, lado_x):
        gr = grandes(co, tri, z)
        if lado_x > 0:                                # axila: hay un trozo (el brazo) entero a ese lado
            return any(c[0] > 0.1 for c in gr)
        if lado_x < 0:
            return any(c[1] < -0.1 for c in gr)
        return len([c for c in gr if abs(c[0] + c[1]) < 0.6]) >= 2      # entrepierna: dos piernas (sin contar las manos)

    res = {}
    for nombre, z0, z1, lado_x in (("axila_derecha", 1.08, 1.24, -1.0), ("axila_izquierda", 1.08, 1.24, 1.0), ("entrepierna", 0.66, 0.84, 0.0)):
        if not abierto(z0, lado_x):
            res[nombre] = None
            continue
        for _ in range(12):
            zm = 0.5 * (z0 + z1)
            if abierto(zm, lado_x):
                z0 = zm
            else:
                z1 = zm
        res[nombre] = round(z0, 4)
    return res


# ============================================================================================ 1. el original
aviso("abriendo %s" % REF)
bpy.ops.wm.open_mainfile(filepath=REF)
alto = bpy.data.objects["Fred_original"]
sc = bpy.context.scene
if any(abs(v) > 1e-6 for v in (*alto.location, *alto.rotation_euler)) or any(abs(v - 1.0) > 1e-6 for v in alto.scale):
    raise SystemExit("[aligerar] Fred_original no tiene las transformaciones en identidad: no sigo.")
INFORME["original"] = {"triangulos": len(alto.data.polygons), "vertices": len(alto.data.vertices),
                       "genero": (2 - (len(alto.data.vertices) - len(alto.data.edges) + len(alto.data.polygons))) // 2}
aviso("original: %d triangulos, genero %d" % (INFORME["original"]["triangulos"], INFORME["original"]["genero"]))

ruta_cache = os.path.join(os.path.abspath(CACHE), "etapaA.blend") if CACHE else ""
if ruta_cache and os.path.exists(ruta_cache):
    with bpy.data.libraries.load(ruta_cache) as (_src, dst):
        dst.meshes = ["Fred_etapaA"]
    me_a = dst.meshes[0]
    aviso("etapa A (de la cache): %d triangulos" % len(me_a.polygons))
else:
    me_0 = alto.data.copy()
    while me_0.uv_layers:                       # el atlas del original no sobrevive a la reducción
        me_0.uv_layers.remove(me_0.uv_layers[0])
    for nombre in ("custom_normal", "sharp_edge", "sharp_face"):
        if nombre in me_0.attributes:
            me_0.attributes.remove(me_0.attributes[nombre])
    me_0.materials.clear()
    me_a = reducir_uniforme(me_0, TRIS_A, "Fred_etapaA")
    bpy.data.meshes.remove(me_0)
    if ruta_cache:
        os.makedirs(os.path.dirname(ruta_cache), exist_ok=True)
        bpy.data.libraries.write(ruta_cache, {me_a}, fake_user=True)
    aviso("etapa A: %d triangulos" % len(me_a.polygons))
m_a = Malla(me_a)

# ============================================================================================ 2 y 3. reducción y asas
me_b = reducir_uniforme(me_a, TRIS_B, "Fred_etapaB")
m_b = Malla(me_b)
zv_b, zc_b = zonas_caras(m_b)
largo_b = suavizar_campo(largo_objetivo(m_b.co, zv_b), m_b.ed)
aviso("etapa B: %d triangulos; por zonas: %s" % (m_b.nf, " ".join("%s %d" % (n, int((zc_b == Z[n]).sum())) for n in ZONAS)))
col = Colapso(m_b.co, m_b.tri, zc_b, largo_b, anillos_de_doblar(m_b.co, zv_b))
bpy.data.meshes.remove(me_b)
for nivel in (4.0, 2.0, 1.4, 1.0):
    objetivo = int(TRIS * nivel)
    cupo = [int(REPARTO[n] * objetivo * 0.985) for n in ZONAS]
    queda = col.reducir(objetivo, cupo)
    asas, gen = col.quitar_asas()
    aviso("nivel x%.1f: %d triangulos, %d asas cortadas, genero %d" % (nivel, len(col.tri), asas, gen))
    if nivel == 2.0 and not os.environ.get("FRED_SIN_ALISAR"):
        movidos_pelo, max_pelo = col.alisar_pelo()
        INFORME["pelo_alisado"] = {"vertices_movidos": movidos_pelo, "desplazamiento_maximo_mm": round(max_pelo * 1000, 1),
                                   "nota": "escamas de los mechones aplanadas a mitad de la reduccion (con el doble de triangulos que al final)"}
        aviso("pelo: %d vertices de escamas alisados (hasta %.1f mm)" % (movidos_pelo, max_pelo * 1000))
    if nivel == 1.0 and asas:
        col.reducir(objetivo, cupo)                # las tapas añaden dos triángulos por asa: se vuelve al presupuesto
        asas, gen = col.quitar_asas()
        aviso("repaso: %d triangulos, %d asas cortadas, genero %d" % (len(col.tri), asas, gen))
if len(col.tri) > 9000:
    raise SystemExit("[aligerar] han salido %d triangulos: mas de 9.000. Pide menos." % len(col.tri))

me = malla_de(col.co, col.tri, "Fred")
baja = bpy.data.objects.new("Fred", me)
sc.collection.objects.link(baja)
INFORME["asas_cortadas"] = col.asas
INFORME["triangulos_por_zona_segun_cupo"] = {n: int((col.zc == Z[n]).sum()) for n in ZONAS}
aviso("malla ligera: %d triangulos, %d vertices, %d asas cortadas en total" % (len(me.polygons), len(me.vertices), col.asas))
aviso("reparto (cupos): %s" % json.dumps(INFORME["triangulos_por_zona_segun_cupo"]))
if os.environ.get("FRED_DEPURA"):
    aviso("DEPURA apices etapa A %s" % apices(m_a.co, m_a.tri))
    aviso("DEPURA apices etapa B %s" % apices(m_b.co, m_b.tri))
    aviso("DEPURA apices tras la reduccion %s" % apices(col.co, col.tri))

# ============================================================================================ 4. limpieza
colapsadas, giradas = quitar_agujas(me)
aviso("triangulos largos y finos: %d aristas cortas colapsadas, %d aristas giradas; quedan %d triangulos" % (colapsadas, giradas, len(me.polygons)))
if os.environ.get("FRED_DEPURA"):
    _m = Malla(me)
    aviso("DEPURA apices tras quitar agujas %s" % apices(_m.co, _m.tri))
orientar(me)
ini, fin, dentro_ini, dentro_fin, col_nudos = deshacer_nudos(me)
orientar(me)
aviso("nudos: cruces de la superficie consigo misma %d -> %d; caras por dentro %d -> %d (%d aristas colapsadas); quedan %d triangulos" % (ini, fin, dentro_ini, dentro_fin, col_nudos, len(me.polygons)))
INFORME["limpieza"] = recuento(me)
INFORME["limpieza"]["cruces_consigo_misma"] = fin
INFORME["limpieza"]["caras_por_dentro"] = dentro_fin
INFORME["limpieza"]["aristas_colapsadas_para_deshacer_nudos"] = col_nudos
aviso("limpieza: %s" % json.dumps(INFORME["limpieza"]))
m = Malla(me)
zv, zc = zonas_caras(m)
asp = calidad(m)
INFORME["triangulos_por_zona"] = {n: int((zc == Z[n]).sum()) for n in ZONAS}
INFORME["calidad_triangulos"] = {"aspecto_mediana": round(float(np.median(asp)), 2), "aspecto_p95": round(float(np.percentile(asp, 95)), 2),
                                 "aspecto_p99": round(float(np.percentile(asp, 99)), 2), "aspecto_max": round(float(asp.max()), 1),
                                 "con_aspecto_mayor_de_10": int((asp > 10).sum()), "area_minima_mm2": round(float(m.areas().min() * 1e6), 3)}
aviso("reparto (por planos, en la malla final): %s" % json.dumps(INFORME["triangulos_por_zona"]))
aviso("calidad: %s" % json.dumps(INFORME["calidad_triangulos"]))
for _f in np.argsort(-asp)[:12]:
    aviso("   aguja: aspecto %.1f, lados %s mm, en (%.3f, %.3f, %.3f)" % (asp[_f], np.round(np.sort(m.largos()[_f]) * 1000, 1).tolist(), *m.co[m.tri[_f]].mean(0)))


def aristas_por_sitio(m):
    """Longitud media de arista (mm) alrededor de cada articulación y en lo liso de cada zona: el reparto, en cifras."""
    lar = np.linalg.norm(m.co[m.ed[:, 0]] - m.co[m.ed[:, 1]], axis=1)
    cen = 0.5 * (m.co[m.ed[:, 0]] + m.co[m.ed[:, 1]])
    res = {}
    radios = {"hombro": 0.10, "codo": 0.09, "muneca": 0.07, "cadera": 0.15, "rodilla": 0.12, "tobillo": 0.09}
    sitios = [(n + suf, lado(ART[n], s), radios[n]) for n in radios for s, suf in ((-1.0, "_d"), (1.0, "_i"))]
    sitios += [("cuello", np.array(CUELLO), 0.08), ("entrepierna", np.array(ENTREPIERNA), 0.07), ("cara", np.array((0.0, -0.09, 1.61)), 0.07),
               ("espalda", np.array((0.0, 0.17, 1.20)), 0.12), ("muslo_d", np.array((-0.12, 0.0, 0.68)), 0.09), ("espinilla_d", np.array((-0.15, 0.03, 0.30)), 0.09),
               ("antebrazo_d", np.array((-0.36, 0.03, 1.00)), 0.06), ("brazo_d_alto", np.array((-0.26, 0.04, 1.27)), 0.06), ("faldon", np.array((0.0, -0.15, 0.95)), 0.12)]
    for nombre, J, radio in sitios:
        cerca = np.linalg.norm(cen - J, axis=1) < radio
        res[nombre] = round(float(lar[cerca].mean()) * 1000, 1) if cerca.any() else None
    return res


INFORME["arista_media_mm"] = aristas_por_sitio(m)
aviso("arista media (mm): %s" % json.dumps(INFORME["arista_media_mm"]))


def reparto_medido(m, zc):
    """El reparto, medido sobre la superficie: densidad alrededor de cada articulación y en lo liso de su miembro.

    tramos    10 cm de brazo o de pierna a lo largo del hueso (5 a cada lado del plano que pasa por la articulación
              o por la mitad del hueso): triángulos por dm², arista media, vértices por vuelta (aristas que corta
              el plano, entre dos) y anillos (vértices del tramo / vértices por vuelta). La rodilla y el codo,
              además, por delante y por detrás.
    parches   lo que queda a menos de 7 cm de un punto de la superficie (ingle, costado de la cadera, glúteo,
              hombro, axila, espalda...), que no son tubos sueltos. El punto se busca con un rayo.
    resumen   cada articulación dividida por lo liso de su miembro, y las comprobaciones.
    (Las medidas por esferas centradas en el hueso, «arista_media_mm», engañan en los miembros gruesos: la esfera
    se queda dentro de la pernera y solo cuenta las aristas de delante.)
    """
    cen = m.co[m.tri].mean(1)
    area = m.areas()
    m.vecinas()
    ar, ar_caras = m.ed, m.ed_caras
    ar_l = np.linalg.norm(m.co[ar[:, 0]] - m.co[ar[:, 1]], axis=1)
    ar_m = 0.5 * (m.co[ar[:, 0]] + m.co[ar[:, 1]])
    arbol = BVHTree.FromPolygons(m.co.tolist(), m.tri.tolist())

    def tramo(caras, c, eje, medio=0.05, donde=None):
        c = np.asarray(c, dtype=np.float64); eje = _unitario(eje)
        t = (m.co - c) @ eje
        dentro = caras & (np.abs((cen - c) @ eje) <= medio) & (np.linalg.norm(cen - c, axis=1) < 0.25)
        if donde is not None:
            dentro &= donde
            a = float(area[dentro].sum()) * 100.0
            return {"triangulos": int(dentro.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(float(dentro.sum()) / a, 1) if a else None}
        vs = np.unique(m.tri[dentro]); vs = vs[np.abs(t[vs]) <= medio]
        suyas = (caras[ar_caras[:, 0]] | caras[ar_caras[:, 1]]) & (np.linalg.norm(ar_m - c, axis=1) < 0.25)
        vuelta = float((suyas & ((t[ar[:, 0]] < 0.0) != (t[ar[:, 1]] < 0.0))).sum()) / 2.0
        en = suyas & (np.abs((ar_m - c) @ eje) <= medio)
        a = float(area[dentro].sum()) * 100.0
        return {"triangulos": int(dentro.sum()), "area_dm2": round(a, 2), "tri_por_dm2": round(float(dentro.sum()) / a, 1) if a else None,
                "arista_media_mm": round(float(ar_l[en].mean()) * 1000, 1) if en.any() else None, "vertices_por_vuelta": vuelta,
                "anillos_en_10_cm": round(len(vs) / vuelta * (0.05 / medio), 1) if vuelta else None}

    def parche(origen, direccion, r=0.07):
        loc = arbol.ray_cast(Vector(origen), Vector(direccion))[0]
        if loc is None:
            return None
        c = np.array(loc)
        dentro = np.linalg.norm(cen - c, axis=1) < r
        en = np.linalg.norm(ar_m - c, axis=1) < r
        a = float(area[dentro].sum()) * 100.0
        return {"centro": [round(float(v), 3) for v in c], "triangulos": int(dentro.sum()), "area_dm2": round(a, 2),
                "tri_por_dm2": round(float(dentro.sum()) / a, 1) if a else None, "arista_media_mm": round(float(ar_l[en].mean()) * 1000, 1) if en.any() else None}

    res = {"tramos": {}, "parches": {}}
    for s, suf in ((-1.0, "_d"), (1.0, "_i")):
        H, C, W = lado(ART["hombro"], s), lado(ART["codo"], s), lado((0.402, 0.008, 0.889), s)
        K, R, T = lado(ART["cadera"], s), lado(ART["rodilla"], s), lado(TOBILLO_EJE, s)
        brazo = np.isin(zc, (Z["brazo" + suf], Z["mano" + suf]))
        pierna = np.isin(zc, (Z["pierna" + suf], Z["pie" + suf]))
        e_codo, e_rod = _bisectriz(H, C, W), _bisectriz(K, R, T)
        tr = res["tramos"]
        tr["codo" + suf] = tramo(brazo, C, e_codo)
        tr["codo_pliegue" + suf] = tramo(brazo, C, e_codo, donde=cen[:, 1] < C[1] - 0.03)
        tr["codo_punta" + suf] = tramo(brazo, C, e_codo, donde=cen[:, 1] > C[1] + 0.03)
        tr["antebrazo" + suf] = tramo(brazo, 0.5 * (C + W), W - C)
        tr["muneca" + suf] = tramo(brazo, W, W - C)
        tr["muslo" + suf] = tramo(pierna, K + 0.62 * (R - K), R - K)
        tr["rodilla" + suf] = tramo(pierna, R, e_rod)
        tr["rodilla_delante" + suf] = tramo(pierna, R, e_rod, donde=cen[:, 1] < R[1] - 0.04)
        tr["rodilla_detras" + suf] = tramo(pierna, R, e_rod, donde=cen[:, 1] > R[1] + 0.04)
        tr["espinilla" + suf] = tramo(pierna, 0.5 * (R + T), T - R)
        tr["tobillo" + suf] = tramo(pierna, T + np.array((0.0, 0.0, 0.03)), T - R)
        pa = res["parches"]
        for nombre, o, d in (("ingle", (0.10, -0.5, 0.84), (0, 1, 0)), ("faldon_sobre_cadera", (0.12, -0.5, 0.93), (0, 1, 0)),
                             ("costado_cadera", (0.26, 0.02, 0.90), (-1, 0, 0)), ("costado_muslo_alto", (0.27, 0.02, 0.80), (-1, 0, 0)),
                             ("gluteo", (0.10, 0.5, 0.84), (0, -1, 0)), ("pliegue_gluteo", (0.10, 0.5, 0.78), (0, -1, 0)),
                             ("muslo_delante", (0.115, -0.5, 0.65), (0, 1, 0)), ("muslo_detras", (0.115, 0.5, 0.65), (0, -1, 0)),
                             ("hombro_arriba", (0.19, 0.02, 1.8), (0, 0, -1)), ("hombro_delante", (0.19, -0.5, 1.36), (0, 1, 0)),
                             ("hombro_detras", (0.19, 0.5, 1.36), (0, -1, 0)), ("hombro_fuera", (0.6, 0.02, 1.34), (-1, 0, 0)),
                             ("axila_delante", (0.205, -0.5, 1.20), (0, 1, 0)), ("axila_detras", (0.205, 0.5, 1.20), (0, -1, 0)),
                             ("pecho", (0.11, -0.5, 1.25), (0, 1, 0))):
            pa[nombre + suf] = parche(lado(o, s), lado(d, s))
    res["parches"]["espalda"] = parche((0.0, 0.5, 1.20), (0, -1, 0))
    res["parches"]["espalda_baja"] = parche((0.0, 0.5, 1.02), (0, -1, 0))

    def dens(grupo, nombre):
        return (res[grupo].get(nombre) or {}).get("tri_por_dm2") or 0.0

    resumen = {}
    for suf in ("_d", "_i"):
        liso_pierna = 0.5 * (dens("tramos", "muslo" + suf) + dens("tramos", "espinilla" + suf))
        liso_muslo = 0.5 * (dens("parches", "muslo_delante" + suf) + dens("parches", "muslo_detras" + suf))
        cadera = {n: dens("parches", n + suf) for n in ("ingle", "costado_cadera", "costado_muslo_alto", "gluteo", "pliegue_gluteo")}
        hombro = {n: dens("parches", n + suf) for n in ("hombro_arriba", "hombro_delante", "hombro_detras", "hombro_fuera", "axila_delante", "axila_detras")}
        resumen["rodilla" + suf] = {"tri_por_dm2": dens("tramos", "rodilla" + suf), "liso_de_la_pierna": round(liso_pierna, 1),
                                    "veces_lo_liso": round(dens("tramos", "rodilla" + suf) / max(liso_pierna, 1e-9), 2),
                                    "detras_sobre_delante": round(dens("tramos", "rodilla_detras" + suf) / max(dens("tramos", "rodilla_delante" + suf), 1e-9), 2),
                                    "anillos_en_10_cm": res["tramos"]["rodilla" + suf]["anillos_en_10_cm"]}
        resumen["codo" + suf] = {"tri_por_dm2": dens("tramos", "codo" + suf), "antebrazo": dens("tramos", "antebrazo" + suf),
                                 "veces_lo_liso": round(dens("tramos", "codo" + suf) / max(dens("tramos", "antebrazo" + suf), 1e-9), 2),
                                 "punta_sobre_pliegue": round(dens("tramos", "codo_punta" + suf) / max(dens("tramos", "codo_pliegue" + suf), 1e-9), 2),
                                 "anillos_en_10_cm": res["tramos"]["codo" + suf]["anillos_en_10_cm"]}
        resumen["cadera" + suf] = {"minimo_tri_por_dm2": min(cadera.values()), "donde_el_minimo": min(cadera, key=cadera.get), "liso_del_muslo": round(liso_muslo, 1),
                                   "veces_lo_liso": round(min(cadera.values()) / max(liso_muslo, 1e-9), 2)}
        resumen["hombro" + suf] = {"minimo_tri_por_dm2": min(hombro.values()), "donde_el_minimo": min(hombro, key=hombro.get), "espalda": dens("parches", "espalda"),
                                   "veces_lo_liso": round(min(hombro.values()) / max(dens("parches", "espalda"), 1e-9), 2)}
    res["resumen"] = resumen
    res["bien"] = bool(all(resumen["rodilla" + s]["veces_lo_liso"] >= 1.8 and resumen["rodilla" + s]["anillos_en_10_cm"] >= 4.0
                           and resumen["rodilla" + s]["detras_sobre_delante"] >= 0.7
                           and resumen["codo" + s]["veces_lo_liso"] >= 1.6 and resumen["codo" + s]["anillos_en_10_cm"] >= 4.0
                           and resumen["cadera" + s]["veces_lo_liso"] >= 1.5 and resumen["hombro" + s]["veces_lo_liso"] >= 2.0 for s in ("_d", "_i")))
    res["criterio"] = ("rodilla: al menos 1,8 veces la densidad de lo liso de la pierna (media de muslo y espinilla), 4 anillos en 10 cm y la corva no "
                       "menos de 0,7 veces la parte de delante; codo: 1,6 veces el antebrazo y 4 anillos; cadera: ingle, costado, gluteo y pliegue "
                       "del gluteo, todos al menos 1,5 veces lo liso del muslo; hombro: arriba, delante, detras, fuera y los dos lados de la axila, "
                       "todos al menos el doble que la espalda")
    return res


INFORME["reparto_medido"] = reparto_medido(m, zc)
for _n, _v in INFORME["reparto_medido"]["tramos"].items():
    aviso("   tramo  %-20s %s" % (_n, json.dumps(_v)))
for _n, _v in INFORME["reparto_medido"]["parches"].items():
    aviso("   parche %-24s %s" % (_n, json.dumps(_v)))
for _n, _v in INFORME["reparto_medido"]["resumen"].items():
    aviso("   reparto %-10s %s" % (_n, json.dumps(_v)))
aviso("reparto medido: %s" % ("las articulaciones, mas densas que lo liso" if INFORME["reparto_medido"]["bien"] else "ALGUNA ARTICULACION SE QUEDA CORTA"))


def medir_desviacion(m, zv, zc):
    """Distancia entre la malla ligera y el original, en los dos sentidos (mm).

    ligera -> original: vértices, centros y tres puntos al azar por cara, contra la superficie del original entero
    y contra la de la etapa A (250.000 triángulos, lo mismo que Fred_media).
    original -> ligera: uno de cada dos vértices de la etapa A contra la malla ligera; es la que delata lo que se
    haya perdido (un dedo fundido, una solapa aplastada).
    """
    rng = np.random.default_rng(7)
    r1 = np.sqrt(rng.random((m.nf, 3, 1))); r2 = rng.random((m.nf, 3, 1))
    p = m.co[m.tri]
    al_azar = (1 - r1) * p[:, None, 0] + r1 * (1 - r2) * p[:, None, 1] + r1 * r2 * p[:, None, 2]
    pts = np.concatenate([m.co, p.mean(1), al_azar.reshape(-1, 3)])
    zp = np.concatenate([zv, zc, np.repeat(zc, 3)])
    d = np.empty(len(pts))
    for i, q in enumerate(pts):
        ok, loc, _n, _i = alto.closest_point_on_mesh(Vector(q))
        d[i] = (loc - Vector(q)).length if ok else np.nan
    arbol_a = BVHTree.FromPolygons(m_a.co.tolist(), m_a.tri.tolist())
    da = np.array([arbol_a.find_nearest(q.tolist())[3] for q in pts])
    arbol = BVHTree.FromPolygons(m.co.tolist(), m.tri.tolist())
    pa = m_a.co[::2]
    za = zonas_vertices(m_a.co, m_a.ed)[::2]
    d2 = np.array([arbol.find_nearest(q.tolist())[3] for q in pa])
    res = {"ligera_a_original": {"media": round(float(np.nanmean(d)) * 1000, 3), "p99": round(float(np.nanpercentile(d, 99)) * 1000, 2),
                                 "maxima": round(float(np.nanmax(d)) * 1000, 2), "puntos": int(len(d))},
           "ligera_a_etapa_A": {"media": round(float(da.mean()) * 1000, 3), "p99": round(float(np.percentile(da, 99)) * 1000, 2),
                                "maxima": round(float(da.max()) * 1000, 2), "puntos": int(len(da))},
           "original_a_ligera": {"media": round(float(d2.mean()) * 1000, 3), "p99": round(float(np.percentile(d2, 99)) * 1000, 2),
                                 "maxima": round(float(d2.max()) * 1000, 2), "puntos": int(len(d2))},
           "por_zona": {}}
    for n in ZONAS:
        s1, s2 = zp == Z[n], za == Z[n]
        res["por_zona"][n] = {"ligera_a_original_media": round(float(np.nanmean(d[s1])) * 1000, 3), "ligera_a_original_maxima": round(float(np.nanmax(d[s1])) * 1000, 2),
                              "original_a_ligera_media": round(float(d2[s2].mean()) * 1000, 3), "original_a_ligera_maxima": round(float(d2[s2].max()) * 1000, 2)}
    sin_manos = ~np.isin(zp, (Z["mano_d"], Z["mano_i"]))
    res["ligera_a_original"]["maxima_sin_manos"] = round(float(np.nanmax(d[sin_manos])) * 1000, 2)
    res["ligera_a_original"]["donde_la_maxima"] = [round(float(v), 3) for v in pts[int(np.nanargmax(d))]]
    res["original_a_ligera"]["donde_la_maxima"] = [round(float(v), 3) for v in pa[int(np.argmax(d2))]]
    return res


INFORME["desviacion_mm"] = medir_desviacion(m, zv, zc)
_d = INFORME["desviacion_mm"]
aviso("desviacion (mm): ligera->original media %.2f, p99 %.2f, max %.2f (sin manos %.2f) en %s; ligera->etapa A media %.2f, max %.2f; original->ligera media %.2f, p99 %.2f, max %.2f en %s" % (
    _d["ligera_a_original"]["media"], _d["ligera_a_original"]["p99"], _d["ligera_a_original"]["maxima"], _d["ligera_a_original"]["maxima_sin_manos"],
    _d["ligera_a_original"]["donde_la_maxima"], _d["ligera_a_etapa_A"]["media"], _d["ligera_a_etapa_A"]["maxima"],
    _d["original_a_ligera"]["media"], _d["original_a_ligera"]["p99"], _d["original_a_ligera"]["maxima"], _d["original_a_ligera"]["donde_la_maxima"]))
for n in ZONAS:
    aviso("   %-9s %s" % (n, json.dumps(_d["por_zona"][n])))


def medir_huecos(m):
    """Huecos que tienen que seguir abiertos, medidos con cortes horizontales y con rayos, en la etapa A y en la ligera.

    A cada altura se cortan las dos mallas y se miran los trozos grandes (más de 3 cm de ancho): tienen que ser los
    mismos (brazo, tronco, brazo; pierna, pierna...) y dejar entre ellos un hueco parecido. Después se lanza un rayo
    de delante atrás por el centro de cada hueco de la etapa A: no debe tocar la malla ligera.
    """
    arbol = BVHTree.FromPolygons(m.co.tolist(), m.tri.tolist())
    grupos = (("axila_y_costado", [1.12, 1.11, 1.10, 1.08, 1.06, 1.02, 0.98, 0.94, 0.90]),
              ("mano_y_muslo", [0.86, 0.84, 0.82, 0.80, 0.78, 0.76]),
              ("entre_las_piernas", [0.73, 0.72, 0.70, 0.66, 0.60, 0.50, 0.40, 0.30, 0.20, 0.12]))
    res = {}
    todo_bien = True

    for nombre, alturas in grupos:
        filas = []
        for z in alturas:
            fila = {"z": z}
            trozos = {}
            for etq, (co, tri) in (("original", (m_a.co, m_a.tri)), ("ligera", (m.co, m.tri))):
                gr = grandes(co, tri, z)
                trozos[etq] = gr
                fila["trozos_" + etq] = len(gr)
                fila["huecos_mm_" + etq] = [round((gr[i + 1][0] - gr[i][1]) * 1000, 1) for i in range(len(gr) - 1)]
            tapados = 0
            gr = trozos["original"]
            for i in range(len(gr) - 1):
                if gr[i + 1][0] - gr[i][1] < 0.002:
                    continue
                x = 0.5 * (gr[i][1] + gr[i + 1][0])
                if arbol.ray_cast(Vector((x, -1.0, z)), Vector((0.0, 1.0, 0.0)))[0] is not None:
                    tapados += 1
            fila["rayos_tapados"] = tapados
            fila["bien"] = fila["trozos_original"] == fila["trozos_ligera"] and tapados == 0
            todo_bien &= fila["bien"]
            filas.append(fila)
        res[nombre] = filas

    res["apices_m"] = {}
    ap_a, ap_b = apices(m_a.co, m_a.tri), apices(m.co, m.tri)
    for nombre in ap_a:
        res["apices_m"][nombre] = {"original": ap_a[nombre], "ligera": ap_b[nombre]}
        if ap_a[nombre] is None or ap_b[nombre] is None or abs(ap_a[nombre] - ap_b[nombre]) > 0.03:
            todo_bien = False
    res["apices_nota"] = ("altura a la que se cierra cada hueco. En la malla ligera la axila y la entrepierna se cierran uno o dos "
                          "centimetros mas abajo: es el tramo en que el hueco del original mide menos de medio centimetro de ancho")
    res["todos_abiertos"] = bool(todo_bien)
    return res


INFORME["huecos"] = medir_huecos(m)
for nombre in ("axila_y_costado", "mano_y_muslo", "entre_las_piernas"):
    for fila in INFORME["huecos"][nombre]:
        aviso("   hueco %-18s z=%.2f  original %d trozos %s | ligera %d trozos %s | rayos tapados %d %s" % (
            nombre, fila["z"], fila["trozos_original"], fila["huecos_mm_original"], fila["trozos_ligera"], fila["huecos_mm_ligera"],
            fila["rayos_tapados"], "" if fila["bien"] else "  <-- OJO"))
aviso("   altura a la que se cierran: %s" % json.dumps(INFORME["huecos"]["apices_m"]))
aviso("huecos: %s" % ("todos abiertos" if INFORME["huecos"]["todos_abiertos"] else "ALGUNO CERRADO O DISTINTO"))

if HASTA == "malla":
    colores = [(0.9, 0.75, 0.6), (0.9, 0.3, 0.3), (0.9, 0.5, 0.3), (0.3, 0.5, 0.9), (0.3, 0.7, 0.9), (0.6, 0.6, 0.6), (0.4, 0.8, 0.4), (0.6, 0.8, 0.3), (0.8, 0.8, 0.3), (0.8, 0.6, 0.2)]
    at = me.color_attributes.new("zona", "FLOAT_COLOR", "FACE")
    vals = np.ones((m.nf, 4), dtype=np.float32)
    vals[:, :3] = np.array(colores, dtype=np.float32)[zc]
    vals[asp > 10, :3] = (1.0, 0.0, 1.0)
    at.data.foreach_set("color", vals.ravel())
    mat = bpy.data.materials.new("alambre"); mat.use_nodes = True
    nt = mat.node_tree; nt.nodes.clear()
    sal = nt.nodes.new("ShaderNodeOutputMaterial"); bsdf = nt.nodes.new("ShaderNodeBsdfDiffuse")
    atn = nt.nodes.new("ShaderNodeAttribute"); atn.attribute_name = "zona"
    wf = nt.nodes.new("ShaderNodeWireframe"); wf.use_pixel_size = False; wf.inputs[0].default_value = 0.0012
    mix = nt.nodes.new("ShaderNodeMixRGB"); mix.inputs[2].default_value = (0.02, 0.02, 0.02, 1)
    nt.links.new(wf.outputs[0], mix.inputs[0]); nt.links.new(atn.outputs["Color"], mix.inputs[1])
    nt.links.new(mix.outputs[0], bsdf.inputs[0]); nt.links.new(bsdf.outputs[0], sal.inputs[0])
    me.materials.append(mat)
    bpy.data.objects.remove(alto, do_unlink=True)
    for im in list(bpy.data.images):
        bpy.data.images.remove(im)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "_ensayo_malla.blend"))
    aviso("guardado _ensayo_malla.blend")
    raise SystemExit(0)


# ============================================================================================ 5. sombreado y UV
def sombrear(me, m):
    """Sombreado suave con aristas vivas donde el ángulo entre caras pasa de ANGULO_VIVO; sin normales personalizadas."""
    nrm = m.normales()
    m.vecinas()
    viva = (nrm[m.ed_caras[:, 0]] * nrm[m.ed_caras[:, 1]]).sum(1) < math.cos(ANGULO_VIVO)
    for nombre in ("custom_normal", "sharp_edge", "sharp_face"):
        if nombre in me.attributes:
            me.attributes.remove(me.attributes[nombre])
    at = me.attributes.new("sharp_edge", "BOOLEAN", "EDGE")
    at.data.foreach_set("value", viva)
    me.polygons.foreach_set("use_smooth", np.ones(m.nf, dtype=bool))
    me.update()
    return int(viva.sum())


def componentes(n, pares):
    """Componentes conexas de `n` nodos unidos por `pares`: a cada nodo, el menor índice de su componente."""
    comp = np.arange(n)
    if len(pares) == 0:
        return comp
    a, b = pares[:, 0], pares[:, 1]
    while True:
        mn = np.minimum(comp[a], comp[b])
        nuevo = comp.copy()
        np.minimum.at(nuevo, a, mn); np.minimum.at(nuevo, b, mn)
        nuevo = nuevo[nuevo]
        if np.array_equal(nuevo, comp):
            return comp
        comp = nuevo


# Etiquetas añadidas a las diez zonas: palma y pulgar de cada mano, suela de cada bota y la parte de atrás de la cabeza.
PALMA = {"_d": 10, "_i": 11}
SUELA = {"_d": 12, "_i": 13}
PULGAR = {"_d": 14, "_i": 15}
NUCA = 16
NOMBRE_ETQ = ZONAS + ["palma_d", "palma_i", "suela_d", "suela_i", "pulgar_d", "pulgar_i", "nuca"]
# Densidad de textura de cada isla respecto al cuerpo (en longitud: 2 = el doble de píxeles por centímetro).
DENSIDAD = {"cabeza": 2.6, "nuca": 2.6, "mano_d": 1.8, "mano_i": 1.8, "palma_d": 1.8, "palma_i": 1.8, "pulgar_d": 1.8, "pulgar_i": 1.8}


class Despiece:
    """Reparto de las caras en islas de UV: etiquetas, costuras y comprobación de que cada isla se puede aplanar."""

    def __init__(self, m, zc):
        self.m = m
        m.vecinas()
        self.ec = m.ed_caras
        self.lar = np.linalg.norm(m.co[m.ed[:, 0]] - m.co[m.ed[:, 1]], axis=1)
        self.cen = 0.5 * (m.co[m.ed[:, 0]] + m.co[m.ed[:, 1]])
        self.nrm = m.normales()
        n = self.nrm[self.ec[:, 0]] + self.nrm[self.ec[:, 1]]
        self.n_ar = n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        self.etq = zc.copy()
        self.costura = np.zeros(m.ne, dtype=bool)
        self.ady = [[] for _ in range(m.nv)]
        for e, (a, b) in enumerate(m.ed.tolist()):
            self.ady[a].append((b, e)); self.ady[b].append((a, e))
        self.cortes = []

    # ---- etiquetas
    def limpiar(self):
        """Cada etiqueta, de una sola pieza: los trozos sueltos pasan a la etiqueta vecina con la que comparten más borde."""
        m, ec, etq = self.m, self.ec, self.etq
        area = m.areas()
        for _ in range(30):
            comp = componentes(m.nf, ec[etq[ec[:, 0]] == etq[ec[:, 1]]])
            ids, inv = np.unique(comp, return_inverse=True)
            area_c = np.bincount(inv, weights=area)
            etq_c = etq[ids]
            mayor = {}
            for i in range(len(ids)):
                if area_c[i] > mayor.get(int(etq_c[i]), (0.0, -1))[0]:
                    mayor[int(etq_c[i])] = (area_c[i], i)
            sueltos = [i for i in range(len(ids)) if mayor[int(etq_c[i])][1] != i]
            if not sueltos:
                break
            c0, c1 = inv[ec[:, 0]], inv[ec[:, 1]]
            for i in sueltos:
                sel = (c0 != c1) & ((c0 == i) | (c1 == i))
                otras = np.where(c0[sel] == i, etq[ec[sel, 1]], etq[ec[sel, 0]])
                etq[inv == i] = int(np.argmax(np.bincount(otras, weights=self.lar[sel])))
        relajar(etq, m.vecinas(), m.largos())

    def partir(self):
        """Parte las zonas que no se dejan aplanar de una pieza.

        mano    pulgar aparte (lo que queda suelto al cortar la mano por debajo de donde nace), y el resto en dorso
                y palma, por la normal respecto al plano de la mano
        bota    caña y suela
        cabeza  delante (cara, orejas y flequillo) y detrás, por un plano que baja por detrás de las orejas
        """
        m, etq = self.m, self.etq
        area = m.areas()
        zmax = m.co[m.tri][:, :, 2].max(1)
        cen = m.co[m.tri].mean(1)
        for suf, s in (("_d", -1.0), ("_i", 1.0)):
            mano = etq == Z["mano" + suf]
            # pulgar: se sube la altura de corte hasta que deja de haber dos trozos (los dedos y el pulgar)
            pulgar = None
            for z in np.arange(0.80, 0.875, 0.005):
                bajo = mano & (zmax < z)
                comp = componentes(m.nf, self.ec[bajo[self.ec[:, 0]] & bajo[self.ec[:, 1]]])
                ids = [c for c in np.unique(comp[bajo]) if area[bajo & (comp == c)].sum() > 4e-4]
                if len(ids) < 2:
                    break
                # el pulgar es el trozo más pegado al cuerpo
                pulgar = bajo & (comp == min(ids, key=lambda c: abs(cen[bajo & (comp == c), 0].mean())))
            if pulgar is not None:
                etq[pulgar] = PULGAR[suf]
            caras = np.nonzero(etq == Z["mano" + suf])[0]
            pts = m.co[np.unique(m.tri[caras])]
            _val, vec = np.linalg.eigh(np.cov((pts - pts.mean(0)).T))
            n_p = vec[:, 0]                              # la dirección en la que la mano es más delgada
            if n_p[0] * s < 0:
                n_p = -n_p                               # hacia fuera del cuerpo: el dorso
            etq[caras[(self.nrm[caras] @ n_p) < 0.0]] = PALMA[suf]
            caras = np.nonzero(etq == Z["pie" + suf])[0]
            etq[caras[(self.nrm[caras][:, 2] < -0.5) & (cen[caras, 2] < 0.045)]] = SUELA[suf]
        cab = etq == Z["cabeza"]
        etq[cab & (cen[:, 1] > 0.045 - 0.25 * (cen[:, 2] - 1.60))] = NUCA
        self.limpiar()
        self.limpiar()

    def costuras_de_etiquetas(self):
        self.costura |= self.etq[self.ec[:, 0]] != self.etq[self.ec[:, 1]]

    def frontera(self, a, otras):
        """Vértices de las aristas que separan la etiqueta `a` de alguna de `otras`."""
        e0, e1 = self.etq[self.ec[:, 0]], self.etq[self.ec[:, 1]]
        sel = ((e0 == a) & np.isin(e1, otras)) | ((e1 == a) & np.isin(e0, otras))
        return set(np.unique(self.m.ed[sel]).tolist())

    # ---- cortes
    def camino(self, ok, coste, origen, destino, con_vertices=False):
        """Camino más barato, por aristas permitidas, de algún vértice de `origen` a alguno de `destino`.

        No pasa por vértices que ya estén en una costura (cortaría un trozo de la isla): solo sale de uno y llega a otro.
        """
        en_costura = np.zeros(self.m.nv, dtype=bool)
        en_costura[self.m.ed[self.costura].ravel()] = True
        dist = {v: 0.0 for v in origen}
        previo = {}
        monton = [(0.0, v) for v in origen]
        heapq.heapify(monton)
        while monton:
            d, v = heapq.heappop(monton)
            if d > dist.get(v, 1e30):
                continue
            if v in destino and d > 0.0:
                ar, vs = [], [v]
                while v in previo:
                    v, e = previo[v]
                    ar.append(e); vs.append(v)
                return (ar, vs) if con_vertices else ar
            if en_costura[v] and d > 0.0:
                continue
            for w, e in self.ady[v]:
                if not ok[e]:
                    continue
                nd = d + coste[e]
                if nd < dist.get(w, 1e30):
                    dist[w] = nd; previo[w] = (v, e)
                    heapq.heappush(monton, (nd, w))
        return None

    def cortar(self, nombre, etiqueta, origen, destino, coste):
        ok = (self.etq[self.ec[:, 0]] == etiqueta) & (self.etq[self.ec[:, 1]] == etiqueta) & ~self.costura
        ar = self.camino(ok, coste, set(origen), set(destino))
        if ar is None:
            aviso("   OJO: no encuentro por donde cortar «%s»" % nombre)
            return False
        self.costura[ar] = True
        self.cortes.append({"corte": nombre, "aristas": len(ar), "largo_cm": round(float(self.lar[ar].sum()) * 100, 1)})
        return True

    def hacia(self, h, k=3.0):
        """Coste de cortar por cada arista: su longitud, más cara cuanto menos mire su normal hacia `h` (lo escondido)."""
        return self.lar * (1.0 + k * (1.0 - self.n_ar @ np.array(h)))

    # ---- islas
    def islas(self):
        comp = componentes(self.m.nf, self.ec[~self.costura])
        _ids, inv = np.unique(comp, return_inverse=True)
        return inv

    def topologia(self, isla):
        """De cada isla, cortada por sus costuras: característica de Euler (1 = disco) y sus lazos de borde.

        Devuelve (chi, lazos): chi[i], y lazos[i] = lista de conjuntos de vértices, uno por lazo de borde.
        """
        m, ec = self.m, self.ec
        nf = m.nf
        # esquinas (cara, k); se unen las de dos caras vecinas por una arista sin costura, en cada uno de sus dos vértices
        libres = np.nonzero(~self.costura)[0]
        f, g = ec[libres, 0], ec[libres, 1]
        pares = []
        for k in range(2):
            v = m.ed[libres, k]
            cf = 3 * f + np.argmax(m.tri[f] == v[:, None], axis=1)
            cg = 3 * g + np.argmax(m.tri[g] == v[:, None], axis=1)
            pares.append(np.stack([cf, cg], axis=1))
        esquina = componentes(nf * 3, np.concatenate(pares)).reshape(nf, 3)    # vértice de UV de cada esquina
        n_islas = int(isla.max()) + 1
        chi, lazos = [], []
        lados_costura = self.costura[m.tri_ed]                                   # (nf, 3)
        for i in range(n_islas):
            caras = np.nonzero(isla == i)[0]
            v_uv = np.unique(esquina[caras])
            n_cos = int(lados_costura[caras].sum())
            aristas = n_cos + (3 * len(caras) - n_cos) // 2
            chi.append(len(v_uv) - aristas + len(caras))
            # lazos: componentes del grafo de lados de costura entre vértices de UV
            ff, kk = np.nonzero(lados_costura[caras])
            a = esquina[caras[ff], kk]; b = esquina[caras[ff], (kk + 1) % 3]
            ids, inv = np.unique(np.concatenate([a, b]), return_inverse=True)
            comp = componentes(len(ids), np.stack([inv[:len(a)], inv[len(a):]], axis=1))
            va = m.tri[caras[ff], kk]; vb = m.tri[caras[ff], (kk + 1) % 3]
            grupos = {}
            for c, x, y in zip(comp[inv[:len(a)]].tolist(), va.tolist(), vb.tolist()):
                grupos.setdefault(c, set()).update((x, y))
            lazos.append(list(grupos.values()))
        return chi, lazos

    def reparar(self):
        """Une con un corte los lazos de borde de las islas que no sean un disco (anillos, pantalones...)."""
        for _ in range(40):
            isla = self.islas()
            chi, lazos = self.topologia(isla)
            malas = [i for i in range(len(chi)) if chi[i] != 1 and len(lazos[i]) > 1]
            if not malas:
                return isla, chi
            for i in malas:
                caras = isla == i
                ok = caras[self.ec[:, 0]] & caras[self.ec[:, 1]] & ~self.costura
                lz = sorted(lazos[i], key=len)
                destino = set().union(*lz[1:]) - lz[0]
                ar = self.camino(ok, self.lar, lz[0], destino)
                if ar is None:
                    aviso("   OJO: la isla %d no es un disco y no encuentro corte" % i)
                    return isla, chi
                self.costura[ar] = True
                self.cortes.append({"corte": "reparacion de la isla %d" % i, "aristas": len(ar), "largo_cm": round(float(self.lar[ar].sum()) * 100, 1)})
        return self.islas(), self.topologia(self.islas())[0]


def rasterizar(uvt, tam):
    """Pinta los triángulos de UV en una rejilla de `tam` px: (cara de cada píxel o -1, veces que se ha pintado)."""
    cara = np.full((tam, tam), -1, dtype=np.int32)
    veces = np.zeros((tam, tam), dtype=np.int16)
    P = uvt * tam
    for f in range(len(P)):
        (x0, y0), (x1, y1), (x2, y2) = P[f].tolist()
        d = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(d) < 1e-12:
            continue
        ix0 = max(int(math.floor(min(x0, x1, x2) - 0.5)), 0); ix1 = min(int(math.ceil(max(x0, x1, x2) - 0.5)), tam - 1)
        iy0 = max(int(math.floor(min(y0, y1, y2) - 0.5)), 0); iy1 = min(int(math.ceil(max(y0, y1, y2) - 0.5)), tam - 1)
        if ix1 < ix0 or iy1 < iy0:
            continue
        X = (np.arange(ix0, ix1 + 1) + 0.5)[None, :]; Y = (np.arange(iy0, iy1 + 1) + 0.5)[:, None]
        a = ((y1 - y2) * (X - x2) + (x2 - x1) * (Y - y2)) / d
        b = ((y2 - y0) * (X - x2) + (x0 - x2) * (Y - y2)) / d
        dentro = (a > 1e-6) & (b > 1e-6) & (a + b < 1.0 - 1e-6)
        cara[iy0:iy1 + 1, ix0:ix1 + 1][dentro] = f
        veces[iy0:iy1 + 1, ix0:ix1 + 1][dentro] += 1
    return cara, veces


def separacion_minima(mapa, radio=20):
    """Píxeles vacíos que hay, como poco, entre dos islas distintas (hasta `radio`)."""
    mejor = float(radio + 1)
    h, w = mapa.shape
    for dy in range(0, radio + 1):
        for dx in range(-radio, radio + 1):
            d = math.hypot(dx, dy)
            if (dy == 0 and dx <= 0) or d >= mejor:
                continue
            a = mapa[dy:, max(dx, 0): w + min(dx, 0)]
            b = mapa[:h - dy, max(-dx, 0): w + min(-dx, 0)]
            if ((a >= 0) & (b >= 0) & (a != b)).any():
                mejor = d
    return mejor - 1.0


def guardar_png(px, ruta, espacio="sRGB"):
    """Guarda una matriz (alto, ancho, 3 o 4) de 0 a 1 como PNG de 8 bits. La fila 0 es la de abajo."""
    h, w = px.shape[:2]
    if px.shape[2] == 3:
        px = np.concatenate([px, np.ones((h, w, 1), dtype=px.dtype)], axis=2)
    im = bpy.data.images.new("tmp_png", w, h, alpha=True)
    im.colorspace_settings.name = espacio
    im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw = ruta; im.file_format = "PNG"
    im.save()
    bpy.data.images.remove(im)


def leer_uv(me):
    uv = np.empty(len(me.loops) * 2, dtype=np.float32)
    me.uv_layers["UVMap"].data.foreach_get("uv", uv)
    return uv.reshape(-1, 3, 2).astype(np.float64)


def escribir_uv(me, uvt):
    me.uv_layers["UVMap"].data.foreach_set("uv", uvt.astype(np.float32).ravel())
    me.update()


def en_edicion(ob, accion):
    """Ejecuta `accion` con el objeto en modo edición y todo seleccionado."""
    for o in sc.objects:
        o.select_set(o is ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_mode(type="FACE")
    bpy.ops.mesh.select_all(action="SELECT")
    try:
        bpy.ops.uv.select_all(action="SELECT")
    except RuntimeError:
        pass
    try:
        accion()
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")


aristas_vivas = sombrear(me, m)
INFORME["sombreado"] = {"suave": True, "aristas_vivas": aristas_vivas, "angulo_grados": round(math.degrees(ANGULO_VIVO)), "normales_personalizadas": bool(me.has_custom_normals)}
aviso("sombreado suave con %d aristas vivas (mas de %d grados)" % (aristas_vivas, round(math.degrees(ANGULO_VIVO))))

dp = Despiece(m, zc)
dp.limpiar()
dp.partir()
dp.costuras_de_etiquetas()
co = m.co
E = dp.etq
T, C = Z["tronco"], Z["cabeza"]
for suf, s in (("_d", -1.0), ("_i", 1.0)):
    B, P_, Pi = Z["brazo" + suf], Z["pierna" + suf], Z["pie" + suf]
    manos = [Z["mano" + suf], PALMA[suf], PULGAR[suf]]
    # tronco: por lo alto del hombro (de la sisa al cuello) y por el costado (de la axila al pantalón): delantero y espalda
    dp.cortar("tronco: hombro%s" % suf, T, dp.frontera(T, [B]), dp.frontera(T, [C, NUCA]), dp.lar * (1.0 + 25.0 * np.abs(dp.cen[:, 1] - 0.03)))
    dp.cortar("tronco: costado%s" % suf, T, dp.frontera(T, [B]), dp.frontera(T, [Z["pierna_d"], Z["pierna_i"]]), dp.hacia((s, 0.0, 0.0)) * (1.0 + 10.0 * np.abs(dp.cen[:, 1] - 0.03)))
    # brazo: por la cara de dentro, de la axila a la muñeca
    dp.cortar("brazo%s: cara interior" % suf, B, dp.frontera(B, [T]), dp.frontera(B, manos), dp.hacia((-0.92 * s, 0.0, -0.38)))
    # pierna: por la cara de dentro, de la entrepierna al tobillo
    dp.cortar("pierna%s: cara interior" % suf, P_, dp.frontera(P_, [T, Z["pierna_i" if suf == "_d" else "pierna_d"]]), dp.frontera(P_, [Pi, SUELA[suf]]), dp.hacia((-s, 0.0, 0.0)))
    # bota: por detrás del talón, de la pernera a la suela
    dp.cortar("bota%s: talon" % suf, Pi, dp.frontera(Pi, [P_]), dp.frontera(Pi, [SUELA[suf]]), dp.hacia((0.0, 1.0, 0.0)))
    # pulgar: de donde nace a la punta, por el lado que mira a los otros dedos
    del_pulgar = np.unique(m.tri[E == PULGAR[suf]])
    if len(del_pulgar):
        nace = dp.frontera(PULGAR[suf], [Z["mano" + suf], PALMA[suf], B])
        centro_nace = co[list(nace)].mean(0)
        punta = int(del_pulgar[np.argmax(np.linalg.norm(co[del_pulgar] - centro_nace, axis=1))])
        dp.cortar("pulgar%s: de donde nace a la punta" % suf, PULGAR[suf], nace, [punta], dp.hacia((0.4 * s, 0.9, 0.0)))
isla, chi = dp.reparar()
n_islas = int(isla.max()) + 1
for c in dp.cortes:
    aviso("   corte %-40s %3d aristas, %5.1f cm" % (c["corte"], c["aristas"], c["largo_cm"]))
aviso("islas de UV: %d (caracteristica de Euler de cada una: %s)" % (n_islas, chi))

# ---- desplegar
while me.uv_layers:
    me.uv_layers.remove(me.uv_layers[0])
me.uv_layers.new(name="UVMap")
me.edges.foreach_set("use_seam", dp.costura)
area3 = m.areas()


def area_uv(t):
    return 0.5 * ((t[:, 1, 0] - t[:, 0, 0]) * (t[:, 2, 1] - t[:, 0, 1]) - (t[:, 2, 0] - t[:, 0, 0]) * (t[:, 1, 1] - t[:, 0, 1]))


def deformacion(t, caras):
    """Cuánto se deforma una isla al aplanarla: energía de Dirichlet simétrica media (4 = sin deformar) y peor triángulo."""
    p3 = m.co[m.tri[caras]]
    e1, e2 = p3[:, 1] - p3[:, 0], p3[:, 2] - p3[:, 0]
    x1 = np.linalg.norm(e1, axis=1)
    x2 = (e1 * e2).sum(1) / x1
    y2 = np.linalg.norm(np.cross(e1, e2), axis=1) / x1
    u1, u2 = t[caras, 1] - t[caras, 0], t[caras, 2] - t[caras, 0]
    esc = math.sqrt(area3[caras].sum() / max(abs(area_uv(t[caras]).sum()), 1e-20))
    # J = [u1 u2] · inv([[x1, x2], [0, y2]])
    ja = u1 / x1[:, None]
    jb = (u2 - ja * x2[:, None]) / y2[:, None]
    ja, jb = ja * esc, jb * esc
    suma = (ja * ja).sum(1) + (jb * jb).sum(1)
    det = ja[:, 0] * jb[:, 1] - ja[:, 1] * jb[:, 0]
    sd = suma + suma / np.maximum(det * det, 1e-12)
    w = area3[caras]
    return float((sd * w).sum() / w.sum()), float(np.percentile(sd, 99))


def solapes_de_isla(t, caras):
    """Píxeles pintados más de una vez al rasterizar la isla sola, ajustada a un cuadro de 512 px."""
    q = t[caras]
    lo = q.reshape(-1, 2).min(0)
    q = (q - lo) / max(float((q.reshape(-1, 2) - lo).max()), 1e-12) * 0.998 + 0.001
    return int((rasterizar(q, 512)[1] > 1).sum())


def pares_solapados(t, idx):
    """Pares de caras de una isla que se pisan en UV: [(píxeles, cara, cara)], de más a menos (isla ajustada a 1024 px)."""
    q = t[idx]
    lo = q.reshape(-1, 2).min(0)
    P = ((q - lo) / max(float((q.reshape(-1, 2) - lo).max()), 1e-12) * 0.998 + 0.001) * 1024
    primera = np.full((1024, 1024), -1, dtype=np.int32)
    pares = {}
    for k in range(len(P)):
        (x0, y0), (x1, y1), (x2, y2) = P[k].tolist()
        d = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(d) < 1e-12:
            continue
        ix0 = max(int(math.floor(min(x0, x1, x2) - 0.5)), 0); ix1 = min(int(math.ceil(max(x0, x1, x2) - 0.5)), 1023)
        iy0 = max(int(math.floor(min(y0, y1, y2) - 0.5)), 0); iy1 = min(int(math.ceil(max(y0, y1, y2) - 0.5)), 1023)
        if ix1 < ix0 or iy1 < iy0:
            continue
        X = (np.arange(ix0, ix1 + 1) + 0.5)[None, :]; Y = (np.arange(iy0, iy1 + 1) + 0.5)[:, None]
        a = ((y1 - y2) * (X - x2) + (x2 - x1) * (Y - y2)) / d
        b = ((y2 - y0) * (X - x2) + (x0 - x2) * (Y - y2)) / d
        dentro = (a > 1e-6) & (b > 1e-6) & (a + b < 1.0 - 1e-6)
        sub = primera[iy0:iy1 + 1, ix0:ix1 + 1]
        choca = sub[dentro & (sub >= 0)]
        for g in np.unique(choca).tolist():
            pares[(g, k)] = pares.get((g, k), 0) + int((choca == g).sum())
        sub[dentro & (sub < 0)] = k
    return sorted(((px, int(idx[g]), int(idx[k])) for (g, k), px in pares.items()), reverse=True)


def desplegar(caras, metodo, co_falsa=None):
    """Aplana las caras de la máscara con el método dado (las demás no se tocan) y devuelve las UV de toda la malla.

    Con `co_falsa`, la malla se aplana como si sus vértices estuvieran ahí (una copia alisada: el pelo, con sus
    mechones, no se deja aplanar tal cual).
    """
    if co_falsa is not None:
        me.vertices.foreach_set("co", co_falsa.astype(np.float32).ravel())
    sel_v = np.zeros(m.nv, dtype=bool); sel_v[m.tri[caras].ravel()] = True
    sel_e = np.zeros(m.ne, dtype=bool); sel_e[m.tri_ed[caras].ravel()] = True
    me.polygons.foreach_set("select", caras); me.edges.foreach_set("select", sel_e); me.vertices.foreach_set("select", sel_v)
    me.edges.foreach_set("use_seam", dp.costura)
    me.update()
    for o in sc.objects:
        o.select_set(o is baja)
    bpy.context.view_layer.objects.active = baja
    bpy.ops.object.mode_set(mode="EDIT")
    try:
        bpy.ops.mesh.select_mode(type="FACE")
        mas = {"no_flip": True, "iterations": 500} if metodo == "MINIMUM_STRETCH" else {}
        bpy.ops.uv.unwrap(method=metodo, fill_holes=False, correct_aspect=True, margin=0.001, **mas)
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")
    if co_falsa is not None:
        me.vertices.foreach_set("co", m.co.astype(np.float32).ravel())
        me.update()
    return leer_uv(me)


def alisada(caras, veces=12):
    """Posiciones con el interior de la isla alisado (media de los vecinos, `veces` pasadas); el borde no se mueve."""
    dentro = np.zeros(m.nv, dtype=bool); dentro[m.tri[caras].ravel()] = True
    dentro[m.ed[dp.costura].ravel()] = False
    a, b = m.ed[:, 0], m.ed[:, 1]
    cuenta = np.maximum(np.bincount(a, minlength=m.nv) + np.bincount(b, minlength=m.nv), 1)
    x = m.co.copy()
    for _ in range(veces):
        media = np.stack([np.bincount(a, weights=x[b, k], minlength=m.nv) + np.bincount(b, weights=x[a, k], minlength=m.nv) for k in range(3)], axis=1) / cuenta[:, None]
        x[dentro] = 0.5 * x[dentro] + 0.5 * media[dentro]
    return x


def nota(t, caras):
    """(píxeles solapados o triángulos del revés, deformación media, deformación del peor 1 %) de una isla."""
    media, p99 = deformacion(t, caras)
    return (int((area_uv(t[caras]) <= 0).sum()) + solapes_de_isla(t, caras), media, p99)


METODOS = ["MINIMUM_STRETCH", "ANGLE_BASED", "MINIMUM_STRETCH sobre alisada", "ANGLE_BASED sobre alisada"]
uvt = np.zeros((m.nf, 3, 2))
metodo_cara = np.zeros(m.nf, dtype=np.int32)


def aplanar_isla(caras, nombre_i):
    """Aplana una isla: prueba los métodos que hagan falta, se queda con el mejor y, si se pisa, le da cortes de alivio."""
    idx = np.nonzero(caras)[0]
    ensayos = {"MINIMUM_STRETCH": desplegar(caras, "MINIMUM_STRETCH")[caras]}
    notas = {}
    tmp = np.zeros_like(uvt)

    def puntua(k):
        tmp[caras] = ensayos[k]
        notas[k] = nota(tmp, caras)
    puntua("MINIMUM_STRETCH")
    if notas["MINIMUM_STRETCH"][0] > 0 or notas["MINIMUM_STRETCH"][1] > 8.0:
        # no ha salido bien a la primera: se prueban el otro método y la copia alisada
        falsa = alisada(caras)
        for k, metodo, co_f in ((METODOS[1], "ANGLE_BASED", None), (METODOS[2], "MINIMUM_STRETCH", falsa), (METODOS[3], "ANGLE_BASED", falsa)):
            ensayos[k] = desplegar(caras, metodo, co_f)[caras]
            puntua(k)
    mejor = min(notas, key=lambda k: (notas[k][0] > 0, round(notas[k][1], 1), notas[k][0]))
    aviso("   isla de %s, %d triangulos: %s -> %s" % (nombre_i, len(idx), "; ".join("%s: solapes %d, deformacion %.2f (p99 %.1f)" % (k, v[0], v[1], v[2]) for k, v in notas.items()), mejor))
    uvt[caras] = ensayos[mejor]
    metodo_cara[caras] = METODOS.index(mejor)
    # Si aún se pisa consigo misma (dos yemas juntas): cortes de alivio. Se busca el par de caras que más se pisa, el
    # camino que las une por dentro de la isla, y se corta desde su mitad hasta el borde.
    metodo_base = "ANGLE_BASED" if mejor.startswith("ANGLE") else "MINIMUM_STRETCH"
    co_base = alisada(caras) if "alisada" in mejor else None
    mejor_estado = (notas[mejor][0], dp.costura.copy(), uvt[caras].copy(), len(dp.cortes))
    for intento in range(4):
        pares = pares_solapados(uvt, idx)
        if not pares or mejor_estado[0] == 0:
            break
        ok = caras[dp.ec[:, 0]] & caras[dp.ec[:, 1]] & ~dp.costura
        en_costura = np.zeros(m.nv, dtype=bool); en_costura[m.ed[dp.costura].ravel()] = True
        borde_isla = set(np.unique(m.tri[idx])[en_costura[np.unique(m.tri[idx])]].tolist())
        hecho = False
        for px, f, g in pares:
            comunes = set(m.tri[f].tolist()) & set(m.tri[g].tolist())
            if comunes:
                candidatos = [v for v in comunes if not en_costura[v]]
            else:
                r = dp.camino(ok, dp.lar, set(m.tri[f].tolist()), set(m.tri[g].tolist()), con_vertices=True)
                candidatos = [v for v in r[1] if not en_costura[v]] if r else []
                candidatos = candidatos[len(candidatos) // 2:len(candidatos) // 2 + 1]
            for vm in candidatos:
                ar = dp.camino(ok, dp.lar, {vm}, borde_isla)
                if ar:
                    dp.costura[ar] = True
                    dp.cortes.append({"corte": "alivio en %s" % nombre_i, "aristas": len(ar), "largo_cm": round(float(dp.lar[ar].sum()) * 100, 1)})
                    hecho = True
                    break
            if hecho:
                break
        if not hecho:
            break
        uvt[caras] = desplegar(caras, metodo_base, co_base)[caras]
        ahora = nota(uvt, caras)[0]
        aviso("      corte de alivio %d: solapes %d -> %d" % (intento + 1, mejor_estado[0], ahora))
        if ahora < mejor_estado[0]:
            mejor_estado = (ahora, dp.costura.copy(), uvt[caras].copy(), len(dp.cortes))
    dp.costura[:] = mejor_estado[1]                   # los cortes que no han mejorado nada se deshacen
    uvt[caras] = mejor_estado[2]
    del dp.cortes[mejor_estado[3]:]
    return mejor_estado[0]


def nombre_de(caras):
    return NOMBRE_ETQ[int(np.bincount(E[caras], weights=area3[caras]).argmax())]


# Cada isla se aplana; si después de todo sigue pisándose, se le separa el trozo que pisa (una yema, un mechón) como
# isla aparte y se vuelve a aplanar lo que queda.
cola = [isla == i for i in range(n_islas)]
separados = 0
while cola:
    caras = cola.pop(0)
    nombre_i = nombre_de(caras)
    if aplanar_isla(caras, nombre_i) == 0 or separados >= 12 or int(caras.sum()) < 8:
        continue
    idx = np.nonzero(caras)[0]
    px, f, g = pares_solapados(uvt, idx)[0]
    en_costura = np.zeros(m.nv, dtype=bool); en_costura[m.ed[dp.costura].ravel()] = True
    # De las dos caras que se pisan, se separa la que está más cerca del borde de la isla (la del saliente), con las
    # caras de alrededor (hasta dos pasos) que le quedan más cerca que a la otra: así las dos acaban en islas distintas.
    elegida, otra = sorted((f, g), key=lambda c: -int(en_costura[m.tri[c]].sum()))
    libres = caras[dp.ec[:, 0]] & caras[dp.ec[:, 1]] & ~dp.costura
    vecinas_isla = {}
    for c0, c1 in dp.ec[libres].tolist():
        vecinas_isla.setdefault(c0, []).append(c1); vecinas_isla.setdefault(c1, []).append(c0)

    def pasos(desde):
        d = {desde: 0}
        cola_c = deque([desde])
        while cola_c:
            c = cola_c.popleft()
            for o in vecinas_isla.get(c, ()):
                if o not in d:
                    d[o] = d[c] + 1
                    cola_c.append(o)
        return d
    d_e, d_o = pasos(elegida), pasos(otra)
    trozo = np.zeros(m.nf, dtype=bool)
    trozo[[c for c, d in d_e.items() if d <= 2 and d < d_o.get(c, 10 ** 6)]] = True
    if int(trozo.sum()) >= int(caras.sum()):
        continue
    dp.costura |= (trozo[dp.ec[:, 0]] != trozo[dp.ec[:, 1]]) & caras[dp.ec[:, 0]] & caras[dp.ec[:, 1]]
    separados += 1
    dp.cortes.append({"corte": "trozo de %s separado como isla aparte (%d triangulos)" % (nombre_i, int(trozo.sum())), "aristas": 0, "largo_cm": 0.0})
    aviso("      se separa un trozo de %d triangulos de la isla de %s" % (int(trozo.sum()), nombre_i))
    nueva, _chi = dp.reparar()
    cola = [nueva == k for k in np.unique(nueva[caras])] + cola
isla, chi = dp.reparar()
n_islas = int(isla.max()) + 1
metodo_isla = [METODOS[int(np.bincount(metodo_cara[isla == i]).argmax())] for i in range(n_islas)]
deformacion_isla = [nota(uvt, isla == i) for i in range(n_islas)]
me.edges.foreach_set("use_seam", dp.costura)
aviso("islas tras desplegar: %d; caracteristica de Euler: %s" % (n_islas, chi))

# ---- densidad de textura: cada isla, a escala de su superficie; la cabeza y las manos, más
etq_isla = [int(np.bincount(E[isla == i], weights=area3[isla == i]).argmax()) for i in range(n_islas)]
for i in range(n_islas):
    caras = isla == i
    escala = DENSIDAD.get(NOMBRE_ETQ[etq_isla[i]], 1.0) * math.sqrt(area3[caras].sum() / max(abs(area_uv(uvt[caras]).sum()), 1e-12))
    centro = uvt[caras].reshape(-1, 2).mean(0)
    uvt[caras] = centro + (uvt[caras] - centro) * escala * 0.1
escribir_uv(me, uvt)


def empaquetar(margen_px):
    # el margen del empaquetador es el que deja alrededor de cada isla: entre dos islas queda el doble
    en_edicion(baja, lambda: bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, rotate_method="ANY", scale=True, merge_overlap=False,
                                                    margin_method="FRACTION", margin=0.5 * margen_px / TEX, pin=False, shape_method="CONCAVE"))
    t = leer_uv(me)
    cara_px, _veces = rasterizar(t, TEX)
    mapa = np.where(cara_px >= 0, isla[np.maximum(cara_px, 0)], -1)
    return t, mapa, separacion_minima(mapa)


margen = float(MARGEN_PX)
for _ in range(5):
    uvt, mapa_islas, separacion = empaquetar(margen)
    aviso("empaquetado con margen %.1f px: separacion minima entre islas %.1f px" % (margen, separacion))
    if separacion >= 8.0:
        break
    margen *= 1.25

# ---- comprobaciones de las UV
a_uv = area_uv(uvt)
_cara2, veces2 = rasterizar(uvt, TEX * 2)
ocupados = np.nonzero(mapa_islas >= 0)
al_borde = int(min(ocupados[0].min(), ocupados[1].min(), TEX - 1 - ocupados[0].max(), TEX - 1 - ocupados[1].max()))


def densidad(caras):
    """Píxeles de textura por centímetro de superficie (a 1024 px) en un grupo de caras."""
    return math.sqrt(a_uv[caras].sum() * TEX * TEX / area3[caras].sum()) / 100.0


GRUPOS_UV = {"cabeza": ["cabeza", "nuca"], "mano_d": ["mano_d", "palma_d", "pulgar_d"], "mano_i": ["mano_i", "palma_i", "pulgar_i"],
             "brazo_d": ["brazo_d"], "brazo_i": ["brazo_i"], "tronco": ["tronco"], "pierna_d": ["pierna_d"], "pierna_i": ["pierna_i"],
             "pie_d": ["pie_d", "suela_d"], "pie_i": ["pie_i", "suela_i"]}
dens = {g: round(densidad(np.isin(E, [NOMBRE_ETQ.index(n) for n in nombres])), 2) for g, nombres in GRUPOS_UV.items()}
dens_media = densidad(np.ones(m.nf, dtype=bool))
INFORME["uv"] = {
    "mapa": "UVMap", "islas": n_islas, "islas_que_no_son_un_disco": int(sum(1 for c in chi if c != 1)),
    "islas_detalle": [{"zona": NOMBRE_ETQ[etq_isla[i]], "triangulos": int((isla == i).sum()), "euler": int(chi[i]), "metodo": metodo_isla[i],
                       "solapes_px_a_512": deformacion_isla[i][0], "deformacion_media": round(deformacion_isla[i][1], 2), "deformacion_p99": round(deformacion_isla[i][2], 1)}
                      for i in range(n_islas)],
    "deformacion_nota": "energia de Dirichlet simetrica: 4 = sin deformar",
    "cortes": dp.cortes, "costuras_m": round(float(dp.lar[dp.costura].sum()), 2),
    "solapes_px": int((veces2 > 1).sum()), "solapes_nota": "pixeles pintados mas de una vez al rasterizar las UV a %d px" % (TEX * 2),
    "triangulos_del_reves": int((a_uv <= 0).sum()),
    "fuera_del_cuadro": bool(uvt.min() < 0.0 or uvt.max() > 1.0),
    "separacion_minima_entre_islas_px": round(separacion, 1), "distancia_minima_al_borde_px": al_borde,
    "ocupacion": round(float(a_uv.sum()), 3),
    "densidad_px_por_cm": dens, "densidad_media_px_por_cm": round(dens_media, 2),
    "densidad_cabeza_sobre_media": round(dens["cabeza"] / dens_media, 2),
    "densidad_manos_sobre_media": round(min(dens["mano_d"], dens["mano_i"]) / dens_media, 2),
}
aviso("UV: %s" % json.dumps({k: v for k, v in INFORME["uv"].items() if k not in ("islas_detalle", "cortes", "densidad_px_por_cm")}))
aviso("UV, densidad (px/cm): %s" % json.dumps(dens))

# dibujo del despiece (para mirarlo): cada isla de un color, costuras en oscuro
rng = np.random.default_rng(3)
paleta = 0.35 + 0.6 * rng.random((n_islas, 3))
dibujo = np.full((TEX, TEX, 3), 0.08)
dibujo[mapa_islas >= 0] = paleta[mapa_islas[mapa_islas >= 0]]
cara_px, _v = rasterizar(uvt, TEX)
borde_cara = np.zeros((TEX, TEX), dtype=bool)
borde_cara[:, 1:] |= cara_px[:, 1:] != cara_px[:, :-1]
borde_cara[1:, :] |= cara_px[1:, :] != cara_px[:-1, :]
dibujo[borde_cara & (mapa_islas >= 0)] *= 0.55
os.makedirs(os.path.join(OUT, "vistas"), exist_ok=True)
guardar_png(dibujo, os.path.join(OUT, "vistas", "ligera_uv.png"))

if HASTA == "uv":
    bpy.data.objects.remove(alto, do_unlink=True)
    for im in list(bpy.data.images):
        bpy.data.images.remove(im)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "_ensayo_uv.blend"))
    aviso("guardado _ensayo_uv.blend")
    raise SystemExit(0)


# ============================================================================================ 6. horneado
ALTURA = float(m.co[:, 2].max() - m.co[:, 2].min())
JAULA_MAX = 0.01 * ALTURA          # separación máxima de la jaula: 1 % del tamaño (lo que ya funcionó en tripo_prepare.py)
JAULA_MIN = 0.003                  # y mínima, donde hay sitio
JAULA_HOLGURA = 0.002              # lo que la jaula sobresale del original
RAYO_MAX = 0.025                   # recorrido máximo del rayo desde la jaula (m)


def normales_de_vertice(m):
    """Normal de cada vértice: media de las de sus caras ponderada por área (suave, sin aristas vivas)."""
    p = m.co[m.tri]
    n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
    nv = np.zeros((m.nv, 3))
    for k in range(3):
        np.add.at(nv, m.tri[:, k], n)
    return nv / np.maximum(np.linalg.norm(nv, axis=1), 1e-20)[:, None]


# Puntos de muestra dentro de cada triángulo (coordenadas baricéntricas): centro, medios de arista, cerca de cada
# vértice y cerca de cada arista.
_B = [(1 / 3, 1 / 3, 1 / 3), (0.5, 0.5, 0.0), (0.0, 0.5, 0.5), (0.5, 0.0, 0.5), (0.8, 0.1, 0.1), (0.1, 0.8, 0.1), (0.1, 0.1, 0.8),
      (0.45, 0.45, 0.1), (0.1, 0.45, 0.45), (0.45, 0.1, 0.45), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0)]
BARI = np.array(_B)


def perfil_del_original(q, n):
    """Sube desde un poco por debajo de la malla ligera, por la normal, y mira qué hay del original.

    Devuelve (altura, hueco): la altura a la que queda la superficie del original que le toca a ese punto (negativa
    si queda por debajo de la malla ligera) y el espacio libre que hay por encima hasta la superficie siguiente.
    Una capa fina pegada por encima (un mechón de pelo sobre otro, a menos de 3 mm y de menos de 6 mm de grueso) se
    cuenta como propia: lo que se quiere hornear es lo de más afuera.
    """
    t = -0.004
    altura, techo, hueco = None, 0.0, 1.0
    pendiente = None                                          # entrada en una capa fina, a la espera de ver por dónde sale
    for _ in range(8):
        ok, loc, nh, _i = alto.ray_cast(q + n * t, n, distance=0.05 - t)
        if not ok:
            break
        t_toque = (loc - q).dot(n)
        if nh.dot(n) > 0.0:                                   # sale del original
            if pendiente is not None and t_toque - pendiente > 0.006:
                hueco = pendiente - techo                     # no era una capa fina: es la superficie de al lado
                break
            pendiente = None
            altura = t_toque
            techo = max(altura, 0.0)
        else:                                                 # entra en el original
            if altura is None and t_toque < 0.0:
                pass                                          # aún por debajo de la malla ligera: es la propia
            elif t_toque - techo < 0.003:
                pendiente = t_toque
            else:
                hueco = t_toque - techo
                break
        t = t_toque + 1e-5
    return (altura if altura is not None else 0.0), hueco


def jaula_a_medida(m, nv):
    """Cuánto se separa la jaula de la malla ligera en cada vértice (m).

    El rayo de cada píxel sale de la jaula hacia la malla ligera y se queda con lo primero que toca del original.
    Para que toque lo que debe, la jaula tiene que quedar por fuera del original (si no, el rayo nace dentro y no
    encuentra nada, o da con el revés de la superficie) pero sin llegar a la superficie de al lado (entre dos dedos,
    en la axila, bajo el faldón): si la pasa, lo primero que toca es la vecina. En cada vértice:
      altura   lo que sobresale el original de la malla ligera a su alrededor (el máximo de las muestras)
      hueco    el espacio libre que queda por encima del original hasta la superficie de enfrente (el mínimo)
      jaula    altura + holgura, entre JAULA_MIN y JAULA_MAX, sin pasar de altura + 45 % del hueco
    """
    altura = np.full(m.nv, -1.0)
    hueco = np.full(m.nv, 1.0)
    p = m.co[m.tri]
    q_todos = np.einsum("kb,fbc->fkc", BARI, p)                      # (nf, K, 3)
    n_todos = np.einsum("kb,fbc->fkc", BARI, nv[m.tri])
    n_todos /= np.maximum(np.linalg.norm(n_todos, axis=2), 1e-20)[:, :, None]
    for f in range(m.nf):
        h_cara, g_cara = -1.0, 1.0
        for k in range(len(BARI)):
            h, g = perfil_del_original(Vector(q_todos[f, k]), Vector(n_todos[f, k]))
            h_cara = max(h_cara, h)
            g_cara = min(g_cara, g)
        for v in m.tri[f]:
            altura[v] = max(altura[v], h_cara)
            hueco[v] = min(hueco[v], g_cara)
    altura = np.maximum(altura, 0.0)
    e = np.clip(altura + JAULA_HOLGURA, JAULA_MIN, JAULA_MAX)
    e = np.minimum(e, altura + 0.45 * np.maximum(hueco, 0.0))
    return np.maximum(e, 2e-4), altura, hueco


def ensayar_rayos(m, nv, e, por_cara=6):
    """Lanza los rayos como lo hará el horneado (de la jaula hacia la malla ligera) y cuenta los que fallan.

    sin_dato        el rayo no toca el original dentro de RAYO_MAX
    otra_superficie toca el original por el revés, o más de 8 mm por debajo de la malla ligera
    """
    rng = np.random.default_rng(11)
    r1 = np.sqrt(rng.random((m.nf, por_cara))); r2 = rng.random((m.nf, por_cara))
    b = np.stack([1 - r1, r1 * (1 - r2), r1 * r2], axis=2)             # (nf, k, 3)
    p = m.co[m.tri]
    q = np.einsum("fkb,fbc->fkc", b, p)
    c = np.einsum("fkb,fbc->fkc", b, p + (e[:, None] * nv)[m.tri])
    sin_dato = np.zeros((m.nf, por_cara), dtype=bool)
    otra = np.zeros((m.nf, por_cara), dtype=bool)
    for f in range(m.nf):
        for k in range(por_cara):
            o, d = Vector(c[f, k]), Vector(q[f, k] - c[f, k])
            largo = d.length
            if largo < 1e-9:
                continue
            d /= largo
            ok, loc, nh, _i = alto.ray_cast(o, d, distance=RAYO_MAX)
            if not ok:
                sin_dato[f, k] = True
                continue
            if nh.dot(d) > 0.0 or (loc - Vector(q[f, k])).dot(d) > 0.008:
                otra[f, k] = True
    return sin_dato, otra


nv_baja = normales_de_vertice(m)
sep_jaula, altura_orig, hueco_orig = jaula_a_medida(m, nv_baja)
sin_dato, otra_sup = ensayar_rayos(m, nv_baja, sep_jaula)
INFORME["horneado"] = {
    "motor": "Cycles, CPU, 1 muestra, selected to active, con jaula a medida (un objeto con la misma malla y cada vértice separado lo suyo)",
    "jaula_mm": {"minima": round(float(sep_jaula.min()) * 1000, 2), "media": round(float(sep_jaula.mean()) * 1000, 2), "maxima": round(float(sep_jaula.max()) * 1000, 2),
                 "vertices_recortados_por_superficie_cercana": int((sep_jaula < np.clip(altura_orig + JAULA_HOLGURA, JAULA_MIN, JAULA_MAX) - 1e-6).sum())},
    "rayo_maximo_mm": RAYO_MAX * 1000, "sangrado_px": SANGRADO_PX,
    "ensayo_de_rayos": {"rayos": int(sin_dato.size), "sin_dato": int(sin_dato.sum()), "otra_superficie": int(otra_sup.sum()),
                        "por_zona": {n: {"rayos": int(sin_dato[zc == Z[n]].size), "sin_dato": int(sin_dato[zc == Z[n]].sum()), "otra_superficie": int(otra_sup[zc == Z[n]].sum())} for n in ZONAS}},
}
aviso("jaula: %s" % json.dumps(INFORME["horneado"]["jaula_mm"]))
aviso("ensayo de rayos: %d rayos, %d sin dato, %d en otra superficie; por zona %s" % (sin_dato.size, int(sin_dato.sum()), int(otra_sup.sum()),
      " ".join("%s %d/%d" % (n, v["sin_dato"], v["otra_superficie"]) for n, v in INFORME["horneado"]["ensayo_de_rayos"]["por_zona"].items())))

# ---- objetos para hornear
me_jaula = me.copy()
me_jaula.name = "tmp_jaula"
me_jaula.vertices.foreach_set("co", (m.co + sep_jaula[:, None] * nv_baja).astype(np.float32).ravel())
jaula = bpy.data.objects.new("tmp_jaula", me_jaula)
sc.collection.objects.link(jaula)
jaula.hide_render = True

mat = bpy.data.materials.new("Fred")
mat.use_nodes = True
nt = mat.node_tree
for nodo in list(nt.nodes):
    nt.nodes.remove(nodo)
n_sal = nt.nodes.new("ShaderNodeOutputMaterial"); n_sal.location = (400, 0)
n_bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); n_bsdf.location = (100, 0)
n_color = nt.nodes.new("ShaderNodeTexImage"); n_color.location = (-500, 150); n_color.label = "Color"
n_relieve = nt.nodes.new("ShaderNodeTexImage"); n_relieve.location = (-500, -200); n_relieve.label = "Relieve"
n_mapa = nt.nodes.new("ShaderNodeNormalMap"); n_mapa.location = (-180, -200)
n_mapa.space = "TANGENT"; n_mapa.uv_map = "UVMap"
nt.links.new(n_bsdf.outputs["BSDF"], n_sal.inputs["Surface"])
n_bsdf.inputs["Roughness"].default_value = 0.85
n_bsdf.inputs["Metallic"].default_value = 0.0
me.materials.clear()
me.materials.append(mat)


def hornear(tipo, espacio, nodo):
    """Hornea `tipo` (EMIT o NORMAL) del original sobre la malla ligera y devuelve los píxeles (alto, ancho, 4), sin sangrado."""
    im = bpy.data.images.new("tmp_horneado_" + tipo, TEX, TEX, alpha=True, float_buffer=False)
    im.colorspace_settings.name = espacio
    nodo.image = im
    for nd in nt.nodes:
        nd.select = False
    nodo.select = True
    nt.nodes.active = nodo
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 1
    b = sc.render.bake
    b.use_selected_to_active = True
    b.use_cage = True
    b.cage_object = jaula
    b.cage_extrusion = 0.0
    b.max_ray_distance = RAYO_MAX
    b.margin = 0
    b.use_clear = True
    b.target = "IMAGE_TEXTURES"
    b.normal_space = "TANGENT"
    b.normal_r, b.normal_g, b.normal_b = "POS_X", "POS_Y", "POS_Z"
    for o in sc.objects:
        o.select_set(o is alto or o is baja)
    bpy.context.view_layer.objects.active = baja
    bpy.ops.object.bake(type=tipo)
    px = np.empty(TEX * TEX * 4, dtype=np.float32)
    im.pixels.foreach_get(px)
    nodo.image = None
    bpy.data.images.remove(im)
    return px.reshape(TEX, TEX, 4)


def sangrar(px, valido, pasos):
    """Extiende los píxeles válidos a los vecinos vacíos, `pasos` veces (cada vez, la media de los vecinos válidos)."""
    px = px.copy(); valido = valido.copy()
    for _ in range(pasos):
        suma = np.zeros_like(px); cuenta = np.zeros(valido.shape, dtype=np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            v = np.zeros_like(valido); c = np.zeros_like(px)
            ys = slice(max(dy, 0), TEX + min(dy, 0)); yo = slice(max(-dy, 0), TEX + min(-dy, 0))
            xs = slice(max(dx, 0), TEX + min(dx, 0)); xo = slice(max(-dx, 0), TEX + min(-dx, 0))
            v[ys, xs] = valido[yo, xo]; c[ys, xs] = px[yo, xo]
            peso = 1.0 if dx == 0 or dy == 0 else 0.7
            suma += c * (v * peso)[:, :, None]; cuenta += v * peso
        nuevos = ~valido & (cuenta > 0)
        px[nuevos] = suma[nuevos] / cuenta[nuevos][:, None]
        valido |= nuevos
    return px, valido


# Color: como emisión. La textura de color del original se lleva a un nodo Emission (así no entra la luz ni el metal).
mat_alto = alto.data.materials[0]
nt_a = mat_alto.node_tree
bsdf_a = next(nd for nd in nt_a.nodes if nd.type == "BSDF_PRINCIPLED")
sal_a = next(nd for nd in nt_a.nodes if nd.type == "OUTPUT_MATERIAL" and nd.is_active_output)
if not bsdf_a.inputs["Base Color"].is_linked or not bsdf_a.inputs["Normal"].is_linked:
    raise SystemExit("[aligerar] el material del original no tiene textura de color o mapa de normales conectados: no sigo.")
toma_color = bsdf_a.inputs["Base Color"].links[0].from_socket
emision = nt_a.nodes.new("ShaderNodeEmission")
emision.inputs["Strength"].default_value = 1.0
nt_a.links.new(toma_color, emision.inputs["Color"])
nt_a.links.new(emision.outputs["Emission"], sal_a.inputs["Surface"])
alto.hide_render = False
aviso("horneando el color (EMIT)...")
px_color = hornear("EMIT", "sRGB", n_color)
nt_a.links.new(bsdf_a.outputs["BSDF"], sal_a.inputs["Surface"])
nt_a.nodes.remove(emision)
aviso("horneando el relieve (NORMAL, espacio tangente)...")
px_normal = hornear("NORMAL", "Non-Color", n_relieve)

# ---- píxeles sin dato, sangrado y guardado
dentro_uv = mapa_islas >= 0                                  # píxeles cuyo centro cae dentro de algún triángulo de UV
# Blender deja el fondo en negro opaco y los rayos fallidos con alfa 0 (en el relieve los rellena de «plano»). Vale
# lo que tiene alfa y algún color; el relieve vale donde vale el color (son los mismos rayos), salvo donde la normal
# sale tumbada del todo o al revés (el rayo ha dado en el canto o en el revés de algo): eso se rellena con lo de al lado.
valido_c = (px_color[:, :, 3] > 0.5) & (px_color[:, :, :3].max(2) > 0.002)
tumbada = valido_c & (px_normal[:, :, 2] < 0.62)             # azul < 0,62: normal a más de 76° de la de la malla ligera
valido_n = valido_c & ~tumbada
sin_c, sin_n = dentro_uv & ~valido_c, dentro_uv & ~valido_n
if os.environ.get("FRED_DEPURA"):
    aviso("DEPURA horneado: alfa del color, valores %s; validos %d; alfa del relieve, valores %s; validos %d; fuera de las UV con alfa %d" % (
        np.unique(np.round(px_color[:, :, 3], 2))[:6], int(valido_c.sum()), np.unique(np.round(px_normal[:, :, 3], 2))[:6], int(valido_n.sum()), int((valido_c & ~dentro_uv).sum())))
    aviso("DEPURA horneado: color fuera de las UV, maximo %.3f; relieve fuera de las UV, valores %s" % (float(px_color[:, :, :3][~dentro_uv].max()), np.unique(np.round(px_normal[:, :, :3][~dentro_uv], 2), axis=0)[:4].tolist()))
px_color2, lleno_c = sangrar(px_color, valido_c, SANGRADO_PX)
px_normal2, lleno_n = sangrar(px_normal, valido_n, SANGRADO_PX)
# el relieve, renormalizado después de promediar; lo que quede sin dato, plano (0.5, 0.5, 1)
v3 = px_normal2[:, :, :3] * 2.0 - 1.0
largo = np.linalg.norm(v3, axis=2)
v3 = np.where(largo[:, :, None] > 1e-6, v3 / np.maximum(largo, 1e-6)[:, :, None], np.array((0.0, 0.0, 1.0)))
px_normal2[:, :, :3] = np.where(lleno_n[:, :, None], v3 * 0.5 + 0.5, np.array((0.5, 0.5, 1.0)))
px_color2[:, :, :3] = np.where(lleno_c[:, :, None], px_color2[:, :, :3], 0.0)


def guardar_textura(px, nombre, espacio):
    """Guarda (alto, ancho, 3) como PNG de 8 bits sin canal alfa y devuelve su ruta."""
    ruta = os.path.join(OUT, nombre + ".png")
    im = bpy.data.images.new("tmp_" + nombre, TEX, TEX, alpha=False, float_buffer=False)
    im.colorspace_settings.name = espacio
    rgba = np.ones((TEX, TEX, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(px[:, :, :3], 0.0, 1.0)
    im.pixels.foreach_set(rgba.ravel())
    im.filepath_raw = ruta
    im.file_format = "PNG"
    im.save()
    bpy.data.images.remove(im)
    return ruta


ruta_color = guardar_textura(px_color2, "Fred_Color", "sRGB")
ruta_normal = guardar_textura(px_normal2, "Fred_Normal", "Non-Color")
nz = px_normal2[:, :, 2][dentro_uv]
INFORME["horneado"].update({
    "pixeles_dentro_de_las_uv": int(dentro_uv.sum()),
    "color_pixeles_sin_dato": int(sin_c.sum()), "relieve_pixeles_sin_dato": int(sin_n.sum()),
    "relieve_pixeles_con_la_normal_tumbada_o_al_reves": int((tumbada & dentro_uv).sum()),
    "pixeles_horneados_por_blender": int(valido_c.sum()),
    "color_pixeles_sin_dato_tras_el_sangrado": int((dentro_uv & ~lleno_c).sum()),
    "relieve_pixeles_sin_dato_tras_el_sangrado": int((dentro_uv & ~lleno_n).sum()),
    "color_pixeles_negros_dentro_de_las_uv": int((px_color2[:, :, :3].max(2)[dentro_uv] < 0.02).sum()),
    "relieve_azul_medio": round(float(nz.mean()), 3), "relieve_azul_minimo": round(float(nz.min()), 3),
    "relieve_nota": "azul = componente Z de la normal en espacio tangente (1 = plano). Los pixeles con la normal tumbada (azul < 0,62: "
                    "el rayo dio en un canto o en el reves de algo) y los que se quedaron sin dato se han rellenado con lo de al lado",
})
aviso("horneado: %s" % json.dumps({k: v for k, v in INFORME["horneado"].items() if k.startswith(("color_", "relieve_", "pixeles_")) and k != "relieve_nota"}))

# ============================================================================================ 7. material, archivo, informe y vistas
im_color = bpy.data.images.load(ruta_color)
im_color.name = "Fred_Color"; im_color.colorspace_settings.name = "sRGB"
im_normal = bpy.data.images.load(ruta_normal)
im_normal.name = "Fred_Normal"; im_normal.colorspace_settings.name = "Non-Color"
n_color.image = im_color
n_relieve.image = im_normal
nt.links.new(n_color.outputs["Color"], n_bsdf.inputs["Base Color"])
nt.links.new(n_relieve.outputs["Color"], n_mapa.inputs["Color"])
nt.links.new(n_mapa.outputs["Normal"], n_bsdf.inputs["Normal"])
for nombre_at in ("zona",):
    if nombre_at in me.color_attributes:
        me.color_attributes.remove(me.color_attributes[nombre_at])
baja.location = (0.0, 0.0, 0.0); baja.rotation_euler = (0.0, 0.0, 0.0); baja.scale = (1.0, 1.0, 1.0)

# El archivo final se monta en limpio: la malla (con su material y sus dos imágenes) se guarda aparte, se vacía
# Blender y se vuelve a cargar sola. Así no arrastra nada de Fred_ref.blend (ni el original, ni luces, ni cámaras).
ruta_blend = os.path.join(OUT, "Fred_Malla.blend")
ruta_tmp = os.path.join(OUT, "_tmp_fred.blend")
bpy.data.libraries.write(ruta_tmp, {baja})
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(ruta_tmp) as (_src, dst):
    dst.objects = ["Fred"]
baja = dst.objects[0]
bpy.context.scene.collection.objects.link(baja)
me = baja.data
for mundo in list(bpy.data.worlds):
    bpy.data.worlds.remove(mundo)
bpy.ops.wm.save_as_mainfile(filepath=ruta_blend)
for im in bpy.data.images:
    if im.name in ("Fred_Color", "Fred_Normal"):
        im.filepath = "//" + im.name + ".png"                # ruta relativa al .blend, sin empaquetar
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=ruta_blend)
os.remove(ruta_tmp)
if os.path.exists(ruta_blend + "1"):
    os.remove(ruta_blend + "1")

mat = me.materials[0]
INFORME["archivo"] = {
    "blend": ruta_blend,
    "objetos": [o.name for o in bpy.data.objects], "mallas": [x.name for x in bpy.data.meshes], "materiales": [x.name for x in bpy.data.materials],
    "imagenes": {im.name: {"ruta": im.filepath, "empaquetada": im.packed_file is not None, "tamano": list(im.size), "espacio_de_color": im.colorspace_settings.name}
                 for im in bpy.data.images},
    "luces": len(bpy.data.lights), "camaras": len(bpy.data.cameras),
    "mapas_uv": [u.name for u in me.uv_layers], "normales_personalizadas": bool(me.has_custom_normals),
    "posicion": [round(v, 6) for v in baja.location], "giro": [round(v, 6) for v in baja.rotation_euler], "escala": [round(v, 6) for v in baja.scale],
    "caja_m": {"min": [round(float(v), 4) for v in m.co.min(0)], "max": [round(float(v), 4) for v in m.co.max(0)]},
    "material": {"nombre": mat.name, "rugosidad": 0.85, "metal": 0.0, "opaco": True, "nodos": sorted(nd.type for nd in mat.node_tree.nodes)},
}
L = INFORME["limpieza"]
resumen = {
    "triangulos": L["triangulos"], "vertices": L["vertices"], "aristas_de_borde": L["aristas_de_borde"], "aristas_no_variedad": L["aristas_no_variedad"],
    "piezas_sueltas": L["piezas_sueltas"], "islas_uv": INFORME["uv"]["islas"], "solapes_uv": INFORME["uv"]["solapes_px"],
    "desviacion_media_mm": INFORME["desviacion_mm"]["ligera_a_original"]["media"], "desviacion_maxima_mm": INFORME["desviacion_mm"]["ligera_a_original"]["maxima"],
    "desviacion_nota": "distancia de la malla ligera (vertices, centros y tres puntos por cara) a la superficie del original entero; "
                       "en «desviacion_mm» esta tambien contra la etapa A (250.000 triangulos, lo mismo que Fred_media) y en sentido contrario",
    "triangulos_por_zona": INFORME["triangulos_por_zona"],
}
resumen["comprobaciones"] = {
    "presupuesto_entre_8000_y_9000": 8000 <= L["triangulos"] <= 9000,
    "todo_triangulos": L["caras_no_triangulo"] == 0,
    "cerrada_y_variedad": L["aristas_de_borde"] == 0 and L["aristas_no_variedad"] == 0 and L["vertices_no_variedad"] == 0,
    "una_sola_pieza": L["piezas_sueltas"] == 1,
    "sin_caras_nulas_ni_duplicadas": L["caras_de_area_nula"] == 0 and L["caras_duplicadas"] == 0,
    "normales_hacia_fuera": L["normales_hacia_fuera"],
    "sin_cruces_ni_caras_del_reves": L["cruces_consigo_misma"] == 0 and L["caras_por_dentro"] == 0,
    "huecos_abiertos": INFORME["huecos"]["todos_abiertos"],
    "uv_sin_solapes": INFORME["uv"]["solapes_px"] == 0 and INFORME["uv"]["triangulos_del_reves"] == 0,
    "uv_margen_de_8_px": INFORME["uv"]["separacion_minima_entre_islas_px"] >= 8.0,
    "uv_cabeza_al_doble_de_la_media": INFORME["uv"]["densidad_cabeza_sobre_media"] >= 2.0,
    "horneado_sin_pixeles_vacios": INFORME["horneado"]["color_pixeles_sin_dato_tras_el_sangrado"] == 0 and INFORME["horneado"]["relieve_pixeles_sin_dato_tras_el_sangrado"] == 0,
    "desviacion_media_menor_de_2_mm": INFORME["desviacion_mm"]["ligera_a_original"]["media"] < 2.0,
    "desviacion_maxima_menor_de_15_mm": INFORME["desviacion_mm"]["ligera_a_original"]["maxima"] < 15.0,
}
resumen.update(INFORME)
resumen["segundos"] = round(time.time() - T0)
with open(os.path.join(OUT, "informe.json"), "w", encoding="utf-8") as fh:
    json.dump(resumen, fh, ensure_ascii=False, indent=1)
aviso("guardados Fred_Malla.blend, Fred_Color.png, Fred_Normal.png e informe.json en %s" % OUT)

# Vistas de comprobación con la herramienta común (si está a mano).
aqui = os.path.dirname(os.path.abspath(__file__))
candidatas = [os.environ.get("FRED_VISTAS", ""), os.path.join(aqui, "vistas.py"), os.path.join(aqui, "..", "fred_util", "vistas.py"),
              os.path.join(os.path.dirname(REF), "..", "fred_util", "vistas.py")]
vistas_py = next((os.path.abspath(c) for c in candidatas if c and os.path.exists(c)), None)
if vistas_py:
    orden = [bpy.app.binary_path, "-b", "--factory-startup", "--disable-autoexec", ruta_blend, "-P", vistas_py, "--",
             os.path.join(OUT, "vistas"), "ligera", "--motor", "cycles", "--retro"]
    r = subprocess.run(orden, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace")
    aviso("vistas: %s" % ("hechas en " + os.path.join(OUT, "vistas") if r.returncode == 0 and "[vistas]" in r.stdout else "HAN FALLADO\n" + r.stdout[-1500:]))
else:
    aviso("no encuentro vistas.py (se puede indicar con FRED_VISTAS): no hago las vistas")
aviso("terminado: %d triangulos, %d vertices, %d islas de UV" % (L["triangulos"], L["vertices"], INFORME["uv"]["islas"]))
