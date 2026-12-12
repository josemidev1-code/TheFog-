"""Cierra en puño la mano derecha de Fred: añade a la malla la forma «Puno» (27/11/2026).

  blender -b --factory-startup --disable-autoexec <Fred.blend> -P tools/fred_puno.py -- <salida.blend> [--ver]

El esqueleto de Fred no tiene huesos de dedos y su mano viene abierta, con los cuatro dedos pegados en un bloque. Para
que llame a la puerta con los nudillos, y no con la mano abierta, la malla lleva una forma («shape key») que dobla ese
bloque por dos sitios: por los nudillos (donde nacen los dedos) y por la mitad de los dedos. El pulgar se cierra sobre
ellos (desde el 9/12/2026; antes no se tocaba y quedaba tieso al lado del puño).
El juego la aplica mientras Fred llama (FredLlegada: forma «Puno» de 0 a 100) y tools/fred_animaciones.py la tiene en
cuenta para saber con qué punto de la mano toca la hoja.

Va después de tools/fred_montar.py (que rehace Fred.blend sin formas) y antes de tools/fred_animaciones.py.
Con --ver deja la forma puesta a 1 en el archivo de salida, para fotografiarla con tools/fred_foto.py; sin --ver, a 0.

Todo se mide en el marco de la propia mano: «largo» va de la muñeca a las puntas, «ancho» de canto a canto y «palma»
hacia donde se cierran los dedos. Así vale aunque cambie la malla o la postura de reposo.
"""
import math
import sys

import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SALIDA = args[0] if args and not args[0].startswith("--") else None
VER = "--ver" in args
NOMBRE = "Puno"

NUDILLOS = 0.52      # dónde nacen los dedos, en parte del largo de la mano (0 = muñeca, 1 = puntas)
FALANGE = 0.76       # dónde se doblan por la mitad
GIRO_NUDILLOS = 72.0   # grados que se cierran por los nudillos (la mano ya viene algo cerrada)
GIRO_FALANGE = 88.0    # y por la mitad de los dedos
MARGEN = 0.008       # metros de transición a cada lado de cada pliegue, para que el nudillo salga redondo
# El pulgar (9/12/2026): antes no se tocaba y quedaba tieso al lado del puño. Ahora se cierra sobre los dedos: se dobla
# hacia la palma y se arrima al índice, girando desde donde se separa de la mano.
PULGAR_A_PALMA = -18.0  # grados que gira en el plano largo-palma (negativo: la punta va hacia los dedos doblados, que quedan entre el dorso y él)
PULGAR_A_DEDOS = 16.0   # grados que se arrima a los dedos, en el plano de la mano
PULGAR_RAMPA = 0.022    # metros a lo largo del pulgar en los que entra el giro (para que la base no haga un pico)

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
malla = next(o for o in bpy.data.objects if o.type == "MESH" and not o.name.startswith("vista_"))


def suave(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


# ---------------------------------------------------------------- La mano, en su marco
hueso = arm.data.bones["hand.R"]
cab = arm.matrix_world @ hueso.head_local
col = arm.matrix_world @ hueso.tail_local
grupo = {g.index: g.name for g in malla.vertex_groups}
indices = []
for v in malla.data.vertices:
    mejor, peso = None, 0.0
    for g in v.groups:
        if g.weight > peso:
            mejor, peso = grupo.get(g.group), g.weight
    if mejor == "hand.R" and peso >= 0.5:
        indices.append(v.index)
if len(indices) < 40:
    raise SystemExit("[fred] la malla no trae mano derecha con pesos: pasa antes tools/fred_montar.py")

mw = malla.matrix_world
p = np.array([list(mw @ malla.data.vertices[i].co) for i in indices])
eje = np.array(list((col - cab).normalized()))
origen = np.array(list(cab))
x = p - origen
s = x @ eje                                   # a lo largo
r = x - np.outer(s, eje)
c = r.mean(0)
w_, vec = np.linalg.eigh((r - c).T @ (r - c))
palma, ancho = vec[:, 1].copy(), vec[:, 2].copy()
lejos, cerca = s > np.percentile(s, 80), s < np.percentile(s, 45)
if ((r - c)[lejos] @ palma).mean() < ((r - c)[cerca] @ palma).mean():      # las puntas ya se curvan hacia la palma
    palma = -palma
u = (r - c) @ ancho
n = (r - c) @ palma

largo_mano = s.max() - s.min()
s_nud = s.min() + largo_mano * NUDILLOS
s_fal = s.min() + largo_mano * FALANGE

# El bloque de los dedos: lo que pasa de los nudillos. El pulgar queda a un lado y acaba antes que los dedos.
puntas = s > s.min() + largo_mano * 0.82
u_dedos_min, u_dedos_max = u[puntas].min(), u[puntas].max()
holgura = 0.006
en_dedos = suave((u - (u_dedos_min - holgura)) / holgura) * suave(((u_dedos_max + holgura) - u) / holgura)
fuera = (u < u_dedos_min - holgura) | (u > u_dedos_max + holgura)
zona = (s > s_nud - 0.02) & (s < s_nud + 0.03)
lado_pulgar = "abajo" if (fuera & zona & (u < u_dedos_min)).sum() >= (fuera & zona & (u > u_dedos_max)).sum() else "arriba"


def centro_del_pliegue(sp):
    """A media altura del grosor de los dedos en ese punto del largo (algo hacia el dorso, donde está la articulación)."""
    cerca_ = (np.abs(s - sp) < 0.010) & (en_dedos > 0.5)
    if cerca_.sum() < 3:
        return 0.0
    return float(np.percentile(n[cerca_], 35))


def dobla(s_, n_, sp, np_, grados, peso):
    """Gira en el plano largo-palma, alrededor de (sp, np_), lo que queda más allá del pliegue: las puntas van a la palma."""
    a = np.radians(grados) * peso
    ds, dn = s_ - sp, n_ - np_
    return sp + ds * np.cos(a) - dn * np.sin(a), np_ + ds * np.sin(a) + dn * np.cos(a)


n_fal, n_nud = centro_del_pliegue(s_fal), centro_del_pliegue(s_nud)
# Primero la falange (lo de más allá de la mitad del dedo) y después todo el dedo por el nudillo.
peso_fal = suave((s - (s_fal - MARGEN)) / (2.0 * MARGEN)) * en_dedos
s1, n1 = dobla(s, n, s_fal, n_fal, GIRO_FALANGE, peso_fal)
peso_nud = suave((s - (s_nud - MARGEN)) / (2.0 * MARGEN)) * en_dedos
s2, n2 = dobla(s1, n1, s_nud, n_nud, GIRO_NUDILLOS, peso_nud)

# El pulgar: lo que queda fuera del ancho de los dedos por su lado, desde donde se separa de la mano.
signo = -1.0 if lado_pulgar == "abajo" else 1.0                 # hacia dónde cae el pulgar en el ancho
borde = u_dedos_min if signo < 0 else u_dedos_max
fuera_pulgar = (u - borde) * signo                              # metros más allá del canto del índice
es_pulgar = fuera_pulgar > holgura
u2 = u.copy()
movidos_pulgar = 0
if es_pulgar.sum() >= 6 and (PULGAR_A_PALMA or PULGAR_A_DEDOS):
    s_raiz = float(np.percentile(s[es_pulgar], 12))             # donde nace: lo más cerca de la muñeca
    peso_p = suave((fuera_pulgar - holgura * 0.5) / holgura) * suave((s - s_raiz) / PULGAR_RAMPA)
    base = es_pulgar & (np.abs(s - s_raiz) < 0.012)
    n_raiz = float(n[base].mean()) if base.sum() else float(n[es_pulgar].mean())
    u_raiz = float(u[base].mean()) if base.sum() else float(u[es_pulgar].mean())
    # 1) Hacia la palma: gira en el plano largo-palma alrededor de la raíz.
    a = np.radians(PULGAR_A_PALMA) * peso_p
    ds, dn = s2 - s_raiz, n2 - n_raiz
    s3 = s_raiz + ds * np.cos(a) - dn * np.sin(a)
    n3 = n_raiz + ds * np.sin(a) + dn * np.cos(a)
    # 2) Hacia los dedos: gira en el plano largo-ancho alrededor de la raíz (la punta va hacia el índice).
    b_ = np.radians(PULGAR_A_DEDOS) * peso_p * (-signo)
    ds, du = s3 - s_raiz, u - u_raiz
    s4 = s_raiz + ds * np.cos(b_) - du * np.sin(b_)
    u4 = u_raiz + ds * np.sin(b_) + du * np.cos(b_)
    usar = peso_p > 0.0
    s2 = np.where(usar, s4, s2); n2 = np.where(usar, n3, n2); u2 = np.where(usar, u4, u)
    movidos_pulgar = int(usar.sum())

nuevo = origen + np.outer(s2, eje) + c + np.outer(u2, ancho) + np.outer(n2, palma)

# ---------------------------------------------------------------- La forma en la malla
if malla.data.shape_keys is None:
    malla.shape_key_add(name="Basis", from_mix=False)
vieja = malla.data.shape_keys.key_blocks.get(NOMBRE)
if vieja is not None:
    malla.shape_key_remove(vieja)
forma = malla.shape_key_add(name=NOMBRE, from_mix=False)
forma.slider_min, forma.slider_max = 0.0, 1.0
inv = mw.inverted()
movidos, maximo = 0, 0.0
for k, i in enumerate(indices):
    destino = inv @ Vector(nuevo[k])
    d = (destino - malla.data.vertices[i].co).length
    if d > 1e-5:
        forma.data[i].co = destino
        movidos += 1
        maximo = max(maximo, d)
forma.value = 1.0 if VER else 0.0

print("[fred] puño: mano de %d vértices y %.3f m de largo; los dedos nacen a %.3f m de la muñeca y se doblan a %.3f; pulgar %s en el ancho (%d vértices suyos se cierran sobre los dedos); se mueven %d vértices, el que más %.3f m"
      % (len(indices), largo_mano, s_nud - s.min(), s_fal - s.min(), lado_pulgar, movidos_pulgar, movidos, maximo))
if SALIDA:
    bpy.ops.wm.save_as_mainfile(filepath=bpy.path.abspath(SALIDA) if SALIDA.startswith("//") else __import__("os").path.abspath(SALIDA))
    print("[fred] guardado", SALIDA, "(forma «%s» a %.0f)" % (NOMBRE, forma.value))
