"""Revisión de la malla de juego de Fred: ¿están los miembros separados o fundidos?

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_cortes.py -- <Fred_media.blend> <salida.json>

Solo lee. Para «Fred» (ligera) y «Fred_media» (el original a 250.000 triángulos), con dos métodos independientes:
  1. Cortes horizontales: contornos cerrados que salen a cada altura (centro, tamaño) y hueco mínimo entre ellos.
  2. Conectividad: se quitan todas las caras que asoman por encima de una altura y se cuentan los trozos que quedan.
     La altura más baja a la que el brazo sigue unido al tronco es la axila; a la que las piernas siguen unidas, la
     entrepierna. Un puente de geometría (mano pegada al muslo, manga pegada al costado) saldría aquí aunque cayese
     entre dos cortes.
  3. Dedos: lo mismo a lo largo del eje de cada mano (componente principal de sus vértices): cuántos trozos sueltos
     hay desde las puntas hacia la muñeca.
"""
import json
import sys

import bpy
import numpy as np
from mathutils.kdtree import KDTree

argv = sys.argv[sys.argv.index("--") + 1:]
MEDIA, SALIDA = argv[0], argv[1]
R = {}


def di(clave, valor):
    R[clave] = valor
    print("[rev] %s = %s" % (clave, valor), flush=True)


def leer(ob):
    me = ob.data
    me.calc_loop_triangles()
    n = len(me.vertices)
    co = np.empty(n * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(n, 3).astype(np.float64)
    mw = np.array(ob.matrix_world); co = co @ mw[:3, :3].T + mw[:3, 3]
    nt = len(me.loop_triangles)
    tri = np.empty(nt * 3, dtype=np.int32); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(nt, 3)
    return co, tri


def trozos(nv, tri, caras_ok):
    """Etiqueta de trozo de cada vértice (−1 si no lo usa ninguna cara válida). Unión-búsqueda."""
    padre = np.arange(nv)

    def raiz(i):
        while padre[i] != i:
            padre[i] = padre[padre[i]]
            i = padre[i]
        return i

    usado = np.zeros(nv, dtype=bool)
    for a, b, c in tri[caras_ok]:
        usado[a] = usado[b] = usado[c] = True
        ra, rb, rc = raiz(a), raiz(b), raiz(c)
        if ra != rb:
            padre[ra] = rb
        rb = raiz(b)
        if rc != rb:
            padre[rc] = rb
    etq = np.full(nv, -1, dtype=np.int64)
    for i in np.where(usado)[0]:
        etq[i] = raiz(i)
    return etq


def cerca(co, p):
    return int(np.argmin(np.linalg.norm(co - np.array(p), axis=1)))


def corte(co, tri, h, eje=2):
    """Contornos del corte por el plano coordenada[eje] = h. Devuelve lista de (puntos Nx3) por contorno."""
    z = co[:, eje] - h
    s = z[tri] > 0
    cruza = (s.any(1)) & (~s.all(1))
    nodos = {}; pts = []; pares = []
    for a, b, c in tri[cruza]:
        seg = []
        for i, j in ((a, b), (b, c), (c, a)):
            if (z[i] > 0) != (z[j] > 0):
                k = (i, j) if i < j else (j, i)
                if k not in nodos:
                    t = z[i] / (z[i] - z[j])
                    nodos[k] = len(pts); pts.append(co[i] + t * (co[j] - co[i]))
                seg.append(nodos[k])
        if len(seg) == 2:
            pares.append(seg)
    if not pts:
        return []
    pts = np.array(pts); n = len(pts)
    padre = list(range(n))

    def raiz(i):
        while padre[i] != i:
            padre[i] = padre[padre[i]]
            i = padre[i]
        return i

    for a, b in pares:
        ra, rb = raiz(a), raiz(b)
        if ra != rb:
            padre[ra] = rb
    grupos = {}
    for a, b in pares:
        grupos.setdefault(raiz(a), []).append((a, b))
    res = []
    for g in grupos.values():
        # muestreo denso de cada segmento para medir huecos entre contornos
        m = []
        per = 0.0
        for a, b in g:
            d = np.linalg.norm(pts[b] - pts[a]); per += d
            k = max(2, int(d / 0.001) + 1)
            for t in np.linspace(0, 1, k):
                m.append(pts[a] + t * (pts[b] - pts[a]))
        res.append((np.array(m), per, len(g)))
    return res


def describe(contornos):
    """Resumen de los contornos de un corte, ordenados por x, con el hueco al contorno vecino."""
    contornos = sorted(contornos, key=lambda c: c[0][:, 0].mean())
    out = []
    for i, (m, per, nseg) in enumerate(contornos):
        d = {"x": round(float(m[:, 0].mean()), 3), "y": round(float(m[:, 1].mean()), 3), "ancho_x_mm": round(float(np.ptp(m[:, 0])) * 1000), "ancho_y_mm": round(float(np.ptp(m[:, 1])) * 1000),
             "perimetro_mm": round(per * 1000), "lados": nseg}
        out.append(d)
    huecos = []
    for i in range(len(contornos) - 1):
        a, b = contornos[i][0], contornos[i + 1][0]
        kd = KDTree(len(b))
        for j, p in enumerate(b):
            kd.insert(p, j)
        kd.balance()
        paso = max(1, len(a) // 4000)
        huecos.append(round(min(kd.find(p)[2] for p in a[::paso]) * 1000, 1))
    return out, huecos


mallas = {}
co, tri = leer(bpy.data.objects["Fred"]); mallas["ligera"] = (co, tri)
with bpy.data.libraries.load(MEDIA, link=False) as (de, a):
    a.objects = [n for n in de.objects if n == "Fred_media"]
mallas["media"] = leer(a.objects[0])

# ---- 1. cortes horizontales
ALTURAS = [1.30, 1.22, 1.20, 1.18, 1.17, 1.16, 1.15, 1.14, 1.13, 1.12, 1.10, 1.05, 1.00, 0.95, 0.89, 0.86, 0.84, 0.82, 0.80, 0.78, 0.77, 0.76, 0.75, 0.74, 0.73, 0.72, 0.70, 0.60, 0.50, 0.30, 0.09]
for h in ALTURAS:
    fila = {}
    for nombre, (co, tri) in mallas.items():
        desc, huecos = describe(corte(co, tri, h))
        fila[nombre] = {"contornos": len(desc), "x_centros": [d["x"] for d in desc], "perimetros_mm": [d["perimetro_mm"] for d in desc], "lados": [d["lados"] for d in desc], "huecos_mm": huecos}
    di("corte_z_%.2f" % h, fila)

# ---- 2. conectividad por debajo de una altura
for nombre, (co, tri) in mallas.items():
    nv = len(co)
    zt = co[:, 2][tri].max(1)
    ref = {"muneca_d": cerca(co, (-0.40, -0.03, 0.89)), "muneca_i": cerca(co, (0.40, -0.03, 0.89)), "tobillo_d": cerca(co, (-0.17, 0.02, 0.12)), "tobillo_i": cerca(co, (0.17, 0.02, 0.12)),
           "barriga": cerca(co, (0.0, -0.15, 0.95))}
    # axilas: de arriba abajo, primera altura a la que el brazo queda separado del tronco
    for lado_ in ("d", "i"):
        apice = None
        for h in np.arange(1.25, 0.95, -0.0025):
            etq = trozos(nv, tri, zt < h)
            if etq[ref["muneca_" + lado_]] != etq[ref["barriga"]]:
                apice = h; break
        di("%s_axila_%s_union_mas_baja_brazo_tronco_z" % (nombre, lado_), None if apice is None else round(float(apice), 4))
    apice = None
    for h in np.arange(0.85, 0.60, -0.0025):
        etq = trozos(nv, tri, zt < h)
        if etq[ref["tobillo_d"]] != etq[ref["tobillo_i"]]:
            apice = h; break
    di("%s_entrepierna_union_mas_baja_entre_piernas_z" % nombre, None if apice is None else round(float(apice), 4))
    # con todo lo que queda por debajo de 1,10 m: ¿cuántos trozos y quién está con quién?
    for h in (1.10, 0.90, 0.72):
        etq = trozos(nv, tri, zt < h)
        ids, cuenta = np.unique(etq[etq >= 0], return_counts=True)
        grandes = [(int(c), tuple(round(float(v), 2) for v in co[etq == i].mean(0))) for i, c in zip(ids, cuenta) if c >= 10]
        di("%s_trozos_por_debajo_de_%.2f(vertices,centro)" % (nombre, h), sorted(grandes, reverse=True))
        di("%s_trozos_menudos_por_debajo_de_%.2f" % (nombre, h), int((cuenta < 10).sum()))
        if h == 1.10:
            # hueco mínimo entre cada brazo (con su mano) y el resto del cuerpo
            cuerpo = np.where(etq == etq[ref["barriga"]])[0]
            kd = KDTree(len(cuerpo))
            for j, i in enumerate(cuerpo):
                kd.insert(co[i], j)
            kd.balance()
            for lado_ in ("d", "i"):
                brazo = np.where(etq == etq[ref["muneca_" + lado_]])[0]
                mejor = (9.0, None)
                for i in brazo:
                    p, j, d = kd.find(co[i])
                    if d < mejor[0]:
                        mejor = (d, co[i])
                di("%s_hueco_minimo_brazo_%s_cuerpo_bajo_1.10(mm,sitio)" % (nombre, lado_), (round(mejor[0] * 1000, 1), tuple(round(float(v), 3) for v in mejor[1])))
                mano = brazo[co[brazo, 2] < 0.90]
                mejor = (9.0, None)
                for i in mano:
                    p, j, d = kd.find(co[i])
                    if d < mejor[0]:
                        mejor = (d, co[i])
                di("%s_hueco_minimo_mano_%s_cuerpo(mm,sitio)" % (nombre, lado_), (round(mejor[0] * 1000, 1), tuple(round(float(v), 3) for v in mejor[1])))

# ---- 3. dedos
for lado_, s in (("d", -1.0), ("i", 1.0)):
    for nombre, (co, tri) in mallas.items():
        nv = len(co)
        sel = (co[:, 0] * s > 0.30) & (co[:, 2] < 0.87)
        P = co[sel]
        c = P.mean(0)
        u, sv, vt = np.linalg.svd(P - c, full_matrices=False)
        eje = vt[0]
        if eje[2] > 0:
            eje = -eje          # hacia las puntas (abajo)
        t = (co - c) @ eje
        tmax = float(t[sel].max())
        tt = t[tri].min(1)
        en_mano = sel[tri].all(1)
        perfil = []
        maximo = 0
        for d in np.arange(0.005, 0.125, 0.005):
            etq = trozos(nv, tri, en_mano & (tt > tmax - d))
            ids, cuenta = np.unique(etq[etq >= 0], return_counts=True)
            n = int((cuenta >= 3).sum())
            perfil.append((round(float(d) * 1000), n))
            maximo = max(maximo, n)
        di("%s_mano_%s_eje" % (nombre, lado_), tuple(round(float(v), 3) for v in eje))
        di("%s_mano_%s_largo_mm" % (nombre, lado_), round(float(np.ptp(t[sel])) * 1000))
        di("%s_mano_%s_vertices" % (nombre, lado_), int(sel.sum()))
        di("%s_mano_%s_triangulos" % (nombre, lado_), int(en_mano.sum()))
        di("%s_mano_%s_trozos_desde_las_puntas(mm,trozos)" % (nombre, lado_), perfil)
        di("%s_mano_%s_dedos_distinguibles" % (nombre, lado_), maximo)
        # cortes perpendiculares al eje de la mano
        co2 = np.column_stack([co[:, 0], co[:, 1], t])
        cortes_mano = []
        for d in (0.015, 0.025, 0.035, 0.045, 0.055, 0.065, 0.075):
            cs = corte(co2, tri[en_mano | (sel[tri].any(1))], tmax - d)
            cortes_mano.append((round(d * 1000), len(cs), sorted(round(per * 1000) for m, per, k in cs), sorted(k for m, per, k in cs)))
        di("%s_mano_%s_cortes(mm_desde_la_punta,contornos,perimetros_mm,lados)" % (nombre, lado_), cortes_mano)

with open(SALIDA, "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False, default=str)
print("[rev] hecho", flush=True)
