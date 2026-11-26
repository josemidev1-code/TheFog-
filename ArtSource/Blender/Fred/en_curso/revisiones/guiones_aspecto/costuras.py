"""¿Se verán las costuras UV? Compara, en cada arista de costura, lo que dan las dos islas en el mismo punto 3D.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P costuras.py -- <Fred_Color.png> <Fred_Normal.png>

En tres puntos de cada arista de costura (1/4, 1/2 y 3/4), y a cada lado (medio texel hacia dentro de su cara):
  - color: se lee la textura de color con filtro bilineal a cada lado y se resta;
  - relieve: se lee el mapa de normales a cada lado, se pasa a espacio de mundo con la base tangente de ESE lado
    (tangentes MikkTSpace de Blender, las mismas con las que se pinta) y se mide el ángulo entre las dos normales.
Si el horneado es coherente, las dos islas dan casi lo mismo y la costura no se ve. Como control se hace la misma
cuenta en aristas interiores (que no son costura), donde la diferencia solo puede venir del medio texel de separación.
No guarda nada.
"""
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]


def p(*a):
    print("[costuras]", *a, flush=True)


def carga(ruta):
    im = bpy.data.images.load(ruta)
    w, h = im.size
    px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px)
    return px.reshape(h, w, 4)[..., :3].astype(np.float64)


col, nor = carga(argv[0]), carga(argv[1])
H, W = col.shape[:2]


def lee(tex, uv):
    """Lectura bilineal en (u, v); el centro del texel (i, j) está en ((i + 0.5) / W, (j + 0.5) / H)."""
    x = uv[0] * W - 0.5; y = uv[1] * H - 0.5
    x0 = int(np.floor(x)); y0 = int(np.floor(y)); fx = x - x0; fy = y - y0
    x0 = min(max(x0, 0), W - 2); y0 = min(max(y0, 0), H - 2)
    return (tex[y0, x0] * (1 - fx) * (1 - fy) + tex[y0, x0 + 1] * fx * (1 - fy) + tex[y0 + 1, x0] * (1 - fx) * fy + tex[y0 + 1, x0 + 1] * fx * fy)


ob = bpy.data.objects["Fred"]
me = ob.data
me.calc_tangents(uvmap="UVMap")
nl = len(me.loops)
tan = np.empty(nl * 3, dtype=np.float32); me.loops.foreach_get("tangent", tan); tan = tan.reshape(nl, 3).astype(np.float64)
sig = np.empty(nl, dtype=np.float32); me.loops.foreach_get("bitangent_sign", sig)
nrm = np.empty(nl * 3, dtype=np.float32); me.corner_normals.foreach_get("vector", nrm); nrm = nrm.reshape(nl, 3).astype(np.float64)
uv = np.empty(nl * 2, dtype=np.float32); me.uv_layers["UVMap"].data.foreach_get("uv", uv); uv = uv.reshape(nl, 2).astype(np.float64)
lv = np.empty(nl, dtype=np.int32); me.loops.foreach_get("vertex_index", lv)
co = np.empty(len(me.vertices) * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3).astype(np.float64)
viva = np.empty(len(me.edges), dtype=bool); me.edges.foreach_get("use_edge_sharp", viva)
le = np.empty(nl, dtype=np.int32); me.loops.foreach_get("edge_index", le)

# Por arista: las dos caras con sus bucles (del vértice a, del vértice b y del tercero)
por_arista = {}
for f in me.polygons:
    ls = list(f.loop_indices)
    for k in range(3):
        l1, l2, l3 = ls[k], ls[(k + 1) % 3], ls[(k + 2) % 3]
        a, b = lv[l1], lv[l2]
        clave = (min(a, b), max(a, b))
        if a > b:
            l1, l2 = l2, l1
        por_arista.setdefault(clave, []).append((l1, l2, l3, le[ls[k]]))


def mundo(l1, l2, l3, t):
    """Color y normal en el mundo que da esta cara en el punto t de la arista, medio texel hacia dentro."""
    u = uv[l1] * (1 - t) + uv[l2] * t
    dentro = uv[l3] - u
    largo = np.linalg.norm(dentro * np.array([W, H]))
    u = u + dentro / max(largo, 1e-9) * 0.5          # medio texel hacia el tercer vértice
    T = tan[l1] * (1 - t) + tan[l2] * t; N = nrm[l1] * (1 - t) + nrm[l2] * t
    N /= np.linalg.norm(N); T = T - N * T.dot(N); T /= max(np.linalg.norm(T), 1e-9)
    B = np.cross(N, T) * (sig[l1] if t < 0.5 else sig[l2])
    n = lee(nor, u) * 2 - 1
    w = T * n[0] + B * n[1] + N * n[2]
    return lee(col, u) * 255.0, w / max(np.linalg.norm(w), 1e-9), N


res = {"costura": [], "interior": []}
donde = []
for (a, b), caras in por_arista.items():
    if len(caras) != 2:
        continue
    (a1, a2, a3, e), (b1, b2, b3, _) = caras
    es_costura = np.abs(uv[a1] - uv[b1]).max() > 1e-5 or np.abs(uv[a2] - uv[b2]).max() > 1e-5
    for t in (0.25, 0.5, 0.75):
        ca, na, Na = mundo(a1, a2, a3, t); cb, nb, Nb = mundo(b1, b2, b3, t)
        ang = float(np.degrees(np.arccos(np.clip(na.dot(nb), -1, 1))))
        angN = float(np.degrees(np.arccos(np.clip(Na.dot(Nb), -1, 1))))
        dc = float(np.abs(ca - cb).max())
        res["costura" if es_costura else "interior"].append((ang, dc, angN, bool(viva[e])))
        if es_costura:
            donde.append((ang, dc, co[a] * (1 - t) + co[b] * t, bool(viva[e])))
for nombre, r in res.items():
    r = np.array(r, dtype=np.float64)
    p("%s: %d aristas, %d muestras (aristas vivas: %.0f%%)" % (nombre, len(r) // 3, len(r), 100 * r[:, 3].mean()))
    p("   relieve, angulo entre los dos lados: media %.1f  mediana %.1f  p90 %.1f  p95 %.1f  p99 %.1f  max %.1f | >15: %.1f%%  >30: %.1f%%  >60: %.1f%%" % (
        r[:, 0].mean(), np.median(r[:, 0]), np.percentile(r[:, 0], 90), np.percentile(r[:, 0], 95), np.percentile(r[:, 0], 99), r[:, 0].max(),
        100 * (r[:, 0] > 15).mean(), 100 * (r[:, 0] > 30).mean(), 100 * (r[:, 0] > 60).mean()))
    p("   color, diferencia entre los dos lados (0-255, canal peor): media %.1f  mediana %.1f  p90 %.1f  p95 %.1f  p99 %.1f  max %.0f | >20: %.1f%%  >40: %.1f%%" % (
        r[:, 1].mean(), np.median(r[:, 1]), np.percentile(r[:, 1], 90), np.percentile(r[:, 1], 95), np.percentile(r[:, 1], 99), r[:, 1].max(),
        100 * (r[:, 1] > 20).mean(), 100 * (r[:, 1] > 40).mean()))
    for vivas in (False, True):
        m = r[:, 3] == (1.0 if vivas else 0.0)
        if m.any():
            p("   %s: %d muestras | relieve mediana %.1f p95 %.1f >30: %.1f%% | color mediana %.1f p95 %.1f" % (
                "aristas vivas" if vivas else "aristas suaves", int(m.sum()), np.median(r[m, 0]), np.percentile(r[m, 0], 95), 100 * (r[m, 0] > 30).mean(),
                np.median(r[m, 1]), np.percentile(r[m, 1], 95)))


def zona(c):
    x, y, z = c
    if z > 1.50:
        return "cabeza"
    if abs(x) > 0.33 and z < 0.89:
        return "mano"
    if z < 0.14:
        return "pie"
    if z < 0.80:
        return "pierna"
    if abs(x) > 0.22 and z < 1.38:
        return "brazo"
    return "tronco"


zs = {}
for ang, dc, c, v in donde:
    zs.setdefault(zona(c), []).append((ang, dc))
for z, r in zs.items():
    r = np.array(r)
    p("   costuras en %-7s %4d muestras | relieve mediana %.1f p95 %.1f >30: %.1f%% | color mediana %.1f p95 %.1f >40: %.1f%%" % (
        z, len(r), np.median(r[:, 0]), np.percentile(r[:, 0], 95), 100 * (r[:, 0] > 30).mean(), np.median(r[:, 1]), np.percentile(r[:, 1], 95), 100 * (r[:, 1] > 40).mean()))
donde.sort(key=lambda t: -t[0])
p("peores costuras por relieve (angulo, dif. de color, punto, arista viva):")
for ang, dc, c, v in donde[:15]:
    p("   %.0f grados  color %.0f  en %s  %s" % (ang, dc, np.round(c, 3).tolist(), "viva" if v else "suave"))
donde.sort(key=lambda t: -t[1])
p("peores costuras por color:")
for ang, dc, c, v in donde[:15]:
    p("   color %.0f  %.0f grados  en %s  %s" % (dc, ang, np.round(c, 3).tolist(), "viva" if v else "suave"))
