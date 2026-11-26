"""Comprueba el horneado en TODA la superficie, también donde las vistas no llegan (axilas, cara interior de brazos
y piernas, entrepierna, entre los dedos): compara, punto a punto en 3D, lo que pinta la malla ligera con lo que
tiene el original justo al lado.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P color3d.py -- <Fred_media.blend> <Fred_Color.png> <Fred_Normal.png> <salida.npz>

Para 7 puntos de cada triángulo de la ligera:
  - color pintado  = textura de color horneada, leída en sus UV (bilineal);
  - color original = textura de color del original en el punto más cercano de su superficie que mire hacia el mismo
                     lado (entre los que hay a menos de 8 mm; si no hay ninguno, el más cercano sin más), promediada
                     en un entorno de 1,5 mm para igualar la nitidez;
  - normal pintada = mapa de relieve llevado al mundo con la base tangente de Blender; se compara con la normal
                     geométrica del original en ese punto (aproximada: el original lleva además su propio relieve).
Imprime la diferencia por zonas y en los sitios escondidos, y las caras peores. Lo que interesa: trozos donde se ha
pintado OTRA cosa (diferencia grande y compacta), no la pérdida normal de nitidez. No guarda el .blend; deja en
<salida.npz> los valores por cara para poder pintarlos.
"""
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
RUTA_MEDIA, RUTA_COLOR, RUTA_NORMAL, SALIDA = argv[:4]


def p(*a):
    print("[color3d]", *a, flush=True)


# ---- el original (250.000 triángulos) con su textura
with bpy.data.libraries.load(RUTA_MEDIA, link=False) as (origen, destino):
    destino.objects = [n for n in origen.objects if n == "Fred_media"]
alto = destino.objects[0]
me_a = alto.data
nva, nfa = len(me_a.vertices), len(me_a.polygons)
co_a = np.empty(nva * 3, dtype=np.float32); me_a.vertices.foreach_get("co", co_a); co_a = co_a.reshape(nva, 3).astype(np.float64)
tri_a = np.empty(nfa * 3, dtype=np.int32); me_a.polygons.foreach_get("vertices", tri_a); tri_a = tri_a.reshape(nfa, 3)
uv_a = np.empty(nfa * 6, dtype=np.float32); me_a.uv_layers[0].data.foreach_get("uv", uv_a); uv_a = uv_a.reshape(nfa, 3, 2).astype(np.float64)
fn_a = np.cross(co_a[tri_a[:, 1]] - co_a[tri_a[:, 0]], co_a[tri_a[:, 2]] - co_a[tri_a[:, 0]])
fn_a /= np.maximum(np.linalg.norm(fn_a, axis=1, keepdims=True), 1e-18)
mat_a = me_a.materials[0]
bsdf = next(n for n in mat_a.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
im_a = bsdf.inputs["Base Color"].links[0].from_node.image
WA, HA = im_a.size
px = np.empty(WA * HA * 4, dtype=np.float32); im_a.pixels.foreach_get(px)
tex_a = px.reshape(HA, WA, 4)[..., :3]
del px
p("original: %d caras, textura %s %dx%d" % (nfa, im_a.name, WA, HA))
bvh = BVHTree.FromPolygons([tuple(v) for v in co_a], [tuple(int(i) for i in t) for t in tri_a])


def carga(ruta):
    im = bpy.data.images.load(ruta)
    w, h = im.size
    q = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(q)
    return q.reshape(h, w, 4)[..., :3].astype(np.float64)


col, nor = carga(RUTA_COLOR), carga(RUTA_NORMAL)
H, W = col.shape[:2]


def lee(tex, u, v):
    h, w = tex.shape[:2]
    x = u * w - 0.5; y = v * h - 0.5
    x0 = int(np.floor(x)); y0 = int(np.floor(y)); fx = x - x0; fy = y - y0
    x0 = min(max(x0, 0), w - 2); y0 = min(max(y0, 0), h - 2)
    return (tex[y0, x0] * (1 - fx) * (1 - fy) + tex[y0, x0 + 1] * fx * (1 - fy) + tex[y0 + 1, x0] * (1 - fx) * fy + tex[y0 + 1, x0 + 1] * fx * fy)


def color_original(P, n):
    """Color del original junto a P (mirando hacia n) y normal geométrica allí; None si no hay nada a 3 cm."""
    mejor = None
    for loc, nrm_, idx, dist in bvh.find_nearest_range(Vector(P), 0.008):
        if fn_a[idx].dot(n) > 0.2 and (mejor is None or dist < mejor[3]):
            mejor = (loc, nrm_, idx, dist)
    if mejor is None:
        loc, nrm_, idx, dist = bvh.find_nearest(Vector(P), 0.03)
        if loc is None:
            return None
        mejor = (loc, nrm_, idx, dist)
    loc, _, idx, dist = mejor
    a, b, c = co_a[tri_a[idx]]
    v0, v1, v2 = b - a, c - a, np.array(loc) - a
    d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
    den = d00 * d11 - d01 * d01
    if abs(den) < 1e-24:
        w1 = w2 = 1 / 3
    else:
        w1 = (d11 * d20 - d01 * d21) / den; w2 = (d00 * d21 - d01 * d20) / den
    u = uv_a[idx, 0] * (1 - w1 - w2) + uv_a[idx, 1] * w1 + uv_a[idx, 2] * w2
    # media en un entorno de ~1,5 mm: en la textura del original eso son unos pocos texels (se estima con la cara)
    e_uv = np.linalg.norm((uv_a[idx, 1] - uv_a[idx, 0]) * np.array([WA, HA])); e_3d = np.linalg.norm(b - a)
    r = max(1.0, min(12.0, 0.0015 * e_uv / max(e_3d, 1e-9)))          # radio en texels
    acc = np.zeros(3); k = 0
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            acc += lee(tex_a, u[0] + dx * r / WA, u[1] + dy * r / HA); k += 1
    return acc / k * 255.0, fn_a[idx], dist


# ---- la ligera
ob = bpy.data.objects["Fred"]
me = ob.data
me.calc_tangents(uvmap="UVMap")
nl = len(me.loops); nf = len(me.polygons)
tan = np.empty(nl * 3, dtype=np.float32); me.loops.foreach_get("tangent", tan); tan = tan.reshape(nl, 3).astype(np.float64)
sig = np.empty(nl, dtype=np.float32); me.loops.foreach_get("bitangent_sign", sig)
nrm = np.empty(nl * 3, dtype=np.float32); me.corner_normals.foreach_get("vector", nrm); nrm = nrm.reshape(nl, 3).astype(np.float64)
uv = np.empty(nl * 2, dtype=np.float32); me.uv_layers["UVMap"].data.foreach_get("uv", uv); uv = uv.reshape(nl, 2).astype(np.float64)
lv = np.empty(nl, dtype=np.int32); me.loops.foreach_get("vertex_index", lv)
co = np.empty(len(me.vertices) * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3).astype(np.float64)
BARI = [(1 / 3, 1 / 3, 1 / 3), (0.7, 0.15, 0.15), (0.15, 0.7, 0.15), (0.15, 0.15, 0.7), (0.42, 0.42, 0.16), (0.42, 0.16, 0.42), (0.16, 0.42, 0.42)]
dif_cara = np.zeros(nf); dif_max_cara = np.zeros(nf); ang_cara = np.zeros(nf); dist_cara = np.zeros(nf); cen = np.zeros((nf, 3)); nor_cara = np.zeros((nf, 3)); area = np.zeros(nf)
pint = np.zeros((nf, 3)); orig = np.zeros((nf, 3))
sin_ref = 0
for f in range(nf):
    ls = list(me.polygons[f].loop_indices)
    P3 = co[lv[ls]]
    n = np.cross(P3[1] - P3[0], P3[2] - P3[0]); area[f] = np.linalg.norm(n) / 2; n /= max(np.linalg.norm(n), 1e-18)
    cen[f] = P3.mean(axis=0); nor_cara[f] = n
    ds, angs, dd = [], [], []
    for w in BARI:
        P = P3[0] * w[0] + P3[1] * w[1] + P3[2] * w[2]
        u = uv[ls[0]] * w[0] + uv[ls[1]] * w[1] + uv[ls[2]] * w[2]
        r = color_original(P, n)
        if r is None:
            sin_ref += 1
            continue
        c_o, n_o, dist = r
        # color pintado, también promediado en 3x3 texels (1 texel de aquí ya son ~2,5 mm en el cuerpo: se lee tal cual)
        c_p = lee(col, u[0], u[1]) * 255.0
        ds.append(np.abs(c_p - c_o).max()); dd.append(dist)
        pint[f] += c_p / len(BARI); orig[f] += c_o / len(BARI)
        T = tan[ls[0]] * w[0] + tan[ls[1]] * w[1] + tan[ls[2]] * w[2]; N = nrm[ls[0]] * w[0] + nrm[ls[1]] * w[1] + nrm[ls[2]] * w[2]
        N /= np.linalg.norm(N); T = T - N * T.dot(N); T /= max(np.linalg.norm(T), 1e-9)
        B = np.cross(N, T) * sig[ls[0]]
        t = lee(nor, u[0], u[1]) * 2 - 1
        wn = T * t[0] + B * t[1] + N * t[2]; wn /= max(np.linalg.norm(wn), 1e-9)
        angs.append(np.degrees(np.arccos(np.clip(wn.dot(n_o), -1, 1))))
    if ds:
        dif_cara[f] = np.mean(ds); dif_max_cara[f] = np.max(ds); ang_cara[f] = np.mean(angs); dist_cara[f] = np.max(dd)
p("puntos sin original a menos de 3 cm:", sin_ref)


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


zs = np.array([zona(c) for c in cen])
p("TODA la superficie (media por cara, ponderada por area): color %.1f | caras con media > 25: %d (%.2f%% del area) | > 40: %d (%.2f%% del area)" % (
    (dif_cara * area).sum() / area.sum(), (dif_cara > 25).sum(), 100 * area[dif_cara > 25].sum() / area.sum(), (dif_cara > 40).sum(), 100 * area[dif_cara > 40].sum() / area.sum()))
p("   relieve frente a la normal geometrica del original: media %.1f grados | caras > 45: %d (%.2f%% del area) | > 90: %d (%.2f%% del area)" % (
    (ang_cara * area).sum() / area.sum(), (ang_cara > 45).sum(), 100 * area[ang_cara > 45].sum() / area.sum(), (ang_cara > 90).sum(), 100 * area[ang_cara > 90].sum() / area.sum()))
for z in ("cabeza", "mano", "brazo", "tronco", "pierna", "pie"):
    m = zs == z
    p("  %-7s color medio %.1f p95 %.1f | >25: %3d caras (%.2f%% de su area) >40: %3d (%.2f%%) | relieve medio %.1f, >45: %3d caras (%.2f%%), >90: %d" % (
        z, (dif_cara[m] * area[m]).sum() / area[m].sum(), np.percentile(dif_cara[m], 95), (m & (dif_cara > 25)).sum(), 100 * area[m & (dif_cara > 25)].sum() / area[m].sum(),
        (m & (dif_cara > 40)).sum(), 100 * area[m & (dif_cara > 40)].sum() / area[m].sum(), (ang_cara[m] * area[m]).sum() / area[m].sum(),
        (m & (ang_cara > 45)).sum(), 100 * area[m & (ang_cara > 45)].sum() / area[m].sum(), (m & (ang_cara > 90)).sum()))
# sitios escondidos en la pose en A que se verán al mover el esqueleto
x, y, z = cen[:, 0], cen[:, 1], cen[:, 2]
hacia_dentro = nor_cara[:, 0] * np.sign(x) < -0.3            # la cara mira hacia el plano medio del cuerpo
escondidos = {
    "axila_d": (np.linalg.norm(cen - np.array([-0.225, 0.03, 1.145]), axis=1) < 0.09),
    "axila_i": (np.linalg.norm(cen - np.array([0.225, 0.03, 1.145]), axis=1) < 0.09),
    "interior_brazo_d": (zs == "brazo") & (x < 0) & hacia_dentro,
    "interior_brazo_i": (zs == "brazo") & (x > 0) & hacia_dentro,
    "costado_bajo_el_brazo_d": (zs == "tronco") & (x < -0.15) & (z > 0.85) & (z < 1.20) & (nor_cara[:, 0] < -0.3),
    "costado_bajo_el_brazo_i": (zs == "tronco") & (x > 0.15) & (z > 0.85) & (z < 1.20) & (nor_cara[:, 0] > 0.3),
    "entrepierna": (np.abs(x) < 0.07) & (z > 0.66) & (z < 0.84),
    "interior_muslos": (zs == "pierna") & hacia_dentro & (z > 0.45),
    "interior_mano_d": (zs == "mano") & (x < 0) & hacia_dentro,
    "interior_mano_i": (zs == "mano") & (x > 0) & hacia_dentro,
    "suelas": (z < 0.03) & (nor_cara[:, 2] < -0.5),
    "bajo_la_barbilla_y_cuello": (z > 1.44) & (z < 1.56) & (np.abs(x) < 0.09),
}
for nombre, m in escondidos.items():
    if not m.any():
        p("  %-26s sin caras" % nombre); continue
    p("  %-26s %4d caras | color medio %.1f p95 %.1f | >25: %3d (%.1f%% de su area) >40: %3d (%.1f%%) | relieve medio %.1f, >45: %3d (%.1f%%), >90: %d | pintado %s original %s" % (
        nombre, m.sum(), (dif_cara[m] * area[m]).sum() / area[m].sum(), np.percentile(dif_cara[m], 95), (m & (dif_cara > 25)).sum(), 100 * area[m & (dif_cara > 25)].sum() / area[m].sum(),
        (m & (dif_cara > 40)).sum(), 100 * area[m & (dif_cara > 40)].sum() / area[m].sum(), (ang_cara[m] * area[m]).sum() / area[m].sum(),
        (m & (ang_cara > 45)).sum(), 100 * area[m & (ang_cara > 45)].sum() / area[m].sum(), (m & (ang_cara > 90)).sum(),
        (pint[m] * area[m, None]).sum(0).__truediv__(area[m].sum()).round().astype(int).tolist(), (orig[m] * area[m, None]).sum(0).__truediv__(area[m].sum()).round().astype(int).tolist()))
orden = np.argsort(-dif_cara)
p("las 30 caras con peor color (dif. media, centro, area mm2, pintado, original, zona):")
for f in orden[:30]:
    p("   %.0f  %s  %.0f mm2  pintado %s  original %s  %s" % (dif_cara[f], np.round(cen[f], 3).tolist(), area[f] * 1e6, pint[f].round().astype(int).tolist(), orig[f].round().astype(int).tolist(), zs[f]))
orden = np.argsort(-ang_cara)
p("las 20 caras con peor relieve (angulo medio, centro, area mm2, zona):")
for f in orden[:20]:
    p("   %.0f  %s  %.0f mm2  %s" % (ang_cara[f], np.round(cen[f], 3).tolist(), area[f] * 1e6, zs[f]))
np.savez(SALIDA, dif=dif_cara, dif_max=dif_max_cara, ang=ang_cara, cen=cen, area=area, pint=pint, orig=orig)
