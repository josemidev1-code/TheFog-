"""Examen de las dos texturas horneadas de Fred (color y relieve) frente al despiece UV de la malla.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P texturas.py -- <Fred_Color.png> <Fred_Normal.png> <carpeta_salida>

Rasteriza los triángulos en el espacio UV a la resolución de la textura (máscara de «píxeles con malla debajo» e
identificador de isla) y con eso mide:
  - ocupación del cuadro UV; solapes (píxeles cubiertos por triángulos de dos islas distintas, o dos veces por la misma);
  - separación mínima entre islas, en píxeles;
  - color: píxeles negros o de color plano dentro de las islas; anchura real del sangrado alrededor;
  - relieve: longitud del vector, azul mínimo (z), píxeles con z < 0.5 (relieve a más de 60 grados), ruido de alta frecuencia;
    fondo fuera de las islas; anchura del sangrado;
  - densidad de texel (píxeles por centímetro) por zona del cuerpo y estiramiento de cada triángulo.
Deja imágenes de apoyo en la carpeta de salida. No guarda el .blend.
"""
import os
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
RUTA_COLOR, RUTA_NORMAL, OUT = argv[0], argv[1], argv[2]   # rutas absolutas (Blender no resuelve las relativas desde la carpeta de trabajo)
os.makedirs(OUT, exist_ok=True)


def p(*a):
    print("[tex]", *a, flush=True)


def carga(ruta):
    im = bpy.data.images.load(ruta)
    w, h = im.size
    px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px)
    return px.reshape(h, w, 4)   # fila 0 = abajo (v = 0), valores tal cual en el archivo (0..1)


def guarda(arr, nombre):
    """arr: (h, w, 3|4) en 0..1 con la fila 0 abajo."""
    h, w = arr.shape[:2]
    if arr.shape[2] == 3:
        arr = np.concatenate([arr, np.ones((h, w, 1), dtype=np.float32)], axis=2)
    im = bpy.data.images.new("tmp", w, h, alpha=True)
    im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(arr.astype(np.float32).ravel())
    sc = bpy.context.scene
    sc.view_settings.view_transform = "Raw"
    im.filepath_raw = os.path.join(OUT, nombre); im.file_format = "PNG"; im.save()
    bpy.data.images.remove(im)


ob = bpy.data.objects["Fred"]
me = ob.data
nv, nf = len(me.vertices), len(me.polygons)
co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3).astype(np.float64)
tri = np.empty(nf * 3, dtype=np.int32); me.polygons.foreach_get("vertices", tri); tri = tri.reshape(nf, 3)
uv = np.empty(nf * 3 * 2, dtype=np.float32); me.uv_layers["UVMap"].data.foreach_get("uv", uv); uv = uv.reshape(nf, 3, 2).astype(np.float64)
p("uv min", uv.reshape(-1, 2).min(axis=0).round(4).tolist(), "max", uv.reshape(-1, 2).max(axis=0).round(4).tolist())

# ---- islas UV: caras unidas por aristas cuyos dos extremos coinciden en UV
clave = {}
padre = np.arange(nf)


def raiz(i):
    while padre[i] != i:
        padre[i] = padre[padre[i]]; i = padre[i]
    return i


for f in range(nf):
    for k in range(3):
        a, b = tri[f, k], tri[f, (k + 1) % 3]
        ua, ub = tuple(np.round(uv[f, k], 6)), tuple(np.round(uv[f, (k + 1) % 3], 6))
        c = (min(a, b), max(a, b), min(ua, ub), max(ua, ub))
        if c in clave:
            ra, rb = raiz(f), raiz(clave[c])
            if ra != rb:
                padre[ra] = rb
        else:
            clave[c] = f
raices = np.array([raiz(f) for f in range(nf)])
ids = {r: i for i, r in enumerate(np.unique(raices))}
isla = np.array([ids[r] for r in raices])
nislas = len(ids)
p("islas uv", nislas, "caras por isla", np.bincount(isla).tolist())

col = carga(RUTA_COLOR); nor = carga(RUTA_NORMAL)
H, W = col.shape[:2]
p("tamano color", col.shape, "normal", nor.shape)

# ---- rasterizado de los triángulos en UV (centro de píxel)
cuenta = np.zeros((H, W), dtype=np.int32)       # cuántos triángulos cubren el centro del píxel
quien = -np.ones((H, W), dtype=np.int32)        # isla
tri_px = -np.ones((H, W), dtype=np.int32)       # triángulo
doble_isla = np.zeros((H, W), dtype=bool)
for f in range(nf):
    P = uv[f] * np.array([W, H])
    x0, x1 = int(np.floor(P[:, 0].min())), int(np.ceil(P[:, 0].max()))
    y0, y1 = int(np.floor(P[:, 1].min())), int(np.ceil(P[:, 1].max()))
    x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W - 1), min(y1, H - 1)
    if x1 < x0 or y1 < y0:
        continue
    xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    a, b, c = P
    den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
    if abs(den) < 1e-12:
        continue
    l0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
    l1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
    l2 = 1 - l0 - l1
    m = (l0 >= -1e-9) & (l1 >= -1e-9) & (l2 >= -1e-9)
    estricto = (l0 > 1e-4) & (l1 > 1e-4) & (l2 > 1e-4)
    sub_q = quien[y0:y1 + 1, x0:x1 + 1]
    sub_c = cuenta[y0:y1 + 1, x0:x1 + 1]
    doble_isla[y0:y1 + 1, x0:x1 + 1] |= m & (sub_q >= 0) & (sub_q != isla[f])
    sub_c[estricto] += 1
    sub_q[m] = isla[f]
    tri_px[y0:y1 + 1, x0:x1 + 1][m] = f
dentro = quien >= 0
p("ocupacion del cuadro UV: %.1f%% (%d px con malla)" % (100 * dentro.mean(), dentro.sum()))
p("px cubiertos por dos islas distintas:", int(doble_isla.sum()), "| px cubiertos estrictamente por 2+ triangulos:", int((cuenta > 1).sum()))

# ---- distancia entre islas y a los bordes: dilatación por pasos (distancia de tablero, 8 vecinos)
def dilata(m):
    r = m.copy()
    r[1:, :] |= m[:-1, :]; r[:-1, :] |= m[1:, :]; r[:, 1:] |= m[:, :-1]; r[:, :-1] |= m[:, 1:]
    r[1:, 1:] |= m[:-1, :-1]; r[:-1, :-1] |= m[1:, 1:]; r[1:, :-1] |= m[:-1, 1:]; r[:-1, 1:] |= m[1:, :-1]
    return r


# distancia (tablero) de cada píxel a la isla más cercana, y cuál es, hasta 40 px
dist = np.full((H, W), 999, dtype=np.int32); dist[dentro] = 0
cerca = quien.copy()
frente = dentro.copy()
for paso in range(1, 41):
    nuevo = dilata(frente) & ~frente
    if not nuevo.any():
        break
    # la isla del vecino ya alcanzado
    cand = -np.ones((H, W), dtype=np.int32)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            if dx == 0 and dy == 0:
                continue
            desp = np.roll(np.roll(cerca, dy, axis=0), dx, axis=1)
            okd = np.roll(np.roll(frente, dy, axis=0), dx, axis=1)
            cand = np.where((cand < 0) & okd, desp, cand)
    cerca[nuevo] = cand[nuevo]; dist[nuevo] = paso; frente |= nuevo
# separación mínima entre islas: píxel fuera cuya vecindad toca dos islas -> d1 + d2
sep_min = 999; par = None
for dy, dx in ((0, 1), (1, 0), (1, 1), (1, -1)):
    a_c, b_c = cerca, np.roll(np.roll(cerca, -dy, axis=0), -dx, axis=1)
    a_d, b_d = dist, np.roll(np.roll(dist, -dy, axis=0), -dx, axis=1)
    m = (a_c >= 0) & (b_c >= 0) & (a_c != b_c)
    if m.any():
        s = (a_d + b_d + 1)[m]
        k = s.argmin()
        if s[k] < sep_min:
            sep_min = int(s[k]); yy, xx = np.where(m); par = (int(a_c[m][k]), int(b_c[m][k]), int(xx[k]), int(H - 1 - yy[k]))
p("separacion minima entre islas (px, tablero):", sep_min, "entre islas y en (x, y de imagen)", par)
# por pares
pares = {}
for dy, dx in ((0, 1), (1, 0), (1, 1), (1, -1)):
    a_c, b_c = cerca, np.roll(np.roll(cerca, -dy, axis=0), -dx, axis=1)
    a_d, b_d = dist, np.roll(np.roll(dist, -dy, axis=0), -dx, axis=1)
    m = (a_c >= 0) & (b_c >= 0) & (a_c != b_c)
    for i, j, s in zip(a_c[m], b_c[m], (a_d + b_d + 1)[m]):
        k = (min(i, j), max(i, j))
        if s < pares.get(k, 999):
            pares[k] = int(s)
p("separaciones por pares menores de 16 px:", sorted([(k, v) for k, v in pares.items() if v < 16], key=lambda t: t[1]))
borde = min(np.where(dentro.any(axis=1))[0].min(), H - 1 - np.where(dentro.any(axis=1))[0].max(),
            np.where(dentro.any(axis=0))[0].min(), W - 1 - np.where(dentro.any(axis=0))[0].max())
p("distancia minima de la malla al borde de la textura (px):", int(borde))

# ---- COLOR
rgb = col[..., :3]
lum = rgb.max(axis=2)
p("color: alfa min %.3f max %.3f" % (col[..., 3].min(), col[..., 3].max()))
p("color dentro de islas: negro puro (max canal == 0): %d px | muy oscuro (< 6/255): %d px | de %d" % (
    int(((lum == 0) & dentro).sum()), int(((lum < 6 / 255) & dentro).sum()), int(dentro.sum())))
# anchura del sangrado: píxeles fuera a distancia d que NO son negros
for d in (1, 2, 4, 8, 12, 16, 17, 20, 24):
    m = dist == d
    if m.any():
        p("  color a %2d px de la isla: %.1f%% con dato (no negro)" % (d, 100 * (lum[m] > 0).mean()))
fuera_lejos = dist > 30
p("color lejos de las islas (>30 px): negro %.1f%%" % (100 * (lum[fuera_lejos] == 0).mean()))
# color plano: bloques de 8x8 dentro de islas con varianza nula
plano = 0; bloques = 0
for y in range(0, H, 8):
    for x in range(0, W, 8):
        if dentro[y:y + 8, x:x + 8].all():
            bloques += 1
            if rgb[y:y + 8, x:x + 8].reshape(-1, 3).std(axis=0).max() < 0.5 / 255:
                plano += 1
p("color: bloques de 8x8 px del todo dentro de islas: %d, de color plano: %d" % (bloques, plano))

# ---- RELIEVE
n = nor[..., :3] * 2 - 1
largo = np.linalg.norm(n, axis=2)
p("relieve: fondo lejos de las islas, valores unicos:", np.unique((nor[..., :3][fuera_lejos] * 255).round().astype(int), axis=0)[:5].tolist())
p("relieve dentro: longitud media %.4f min %.3f max %.3f | px con longitud fuera de 0.95..1.05: %d" % (
    largo[dentro].mean(), largo[dentro].min(), largo[dentro].max(), int((np.abs(largo - 1) > 0.05)[dentro].sum())))
z = n[..., 2]
ang = np.degrees(np.arccos(np.clip(z / np.maximum(largo, 1e-6), -1, 1)))
p("relieve dentro: angulo respecto a la normal de la malla: media %.1f  mediana %.1f  p95 %.1f  p99 %.1f  max %.1f" % (
    ang[dentro].mean(), np.median(ang[dentro]), np.percentile(ang[dentro], 95), np.percentile(ang[dentro], 99), ang[dentro].max()))
p("relieve dentro: px a mas de 45 grados: %d (%.2f%%) | mas de 60: %d (%.2f%%) | z <= 0 (mas de 90): %d" % (
    int((ang > 45)[dentro].sum()), 100 * (ang > 45)[dentro].mean(), int((ang > 60)[dentro].sum()), 100 * (ang > 60)[dentro].mean(), int((z <= 0)[dentro].sum())))
p("relieve dentro: media de x %.4f, de y %.4f (deberian rondar 0)" % (n[..., 0][dentro].mean(), n[..., 1][dentro].mean()))
for d in (1, 2, 4, 8, 12, 16, 17, 20, 24):
    m = dist == d
    if m.any():
        f = (np.abs(nor[..., :3][m] * 255 - np.array([128, 128, 255])).max(axis=1) > 1.5)
        p("  relieve a %2d px de la isla: %.1f%% con dato (distinto del fondo)" % (d, 100 * f.mean()))
# por isla
for i in range(nislas):
    m = quien == i
    p("  isla %2d: %6d px | angulo medio %.1f p95 %.1f | >45: %.2f%% | color medio %s" % (
        i, int(m.sum()), ang[m].mean(), np.percentile(ang[m], 95), 100 * (ang > 45)[m].mean(), (rgb[m].mean(axis=0) * 255).round().astype(int).tolist()))
# ruido de alta frecuencia: diferencia con la media de 3x3
def media3(a):
    s = np.zeros_like(a)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            s += np.roll(np.roll(a, dy, axis=0), dx, axis=1)
    return s / 9.0


interior = dentro & (media3(dentro.astype(np.float32)) > 0.999)
ruido = np.linalg.norm(n - media3(n), axis=2)
p("relieve: ruido (|n - media 3x3|) dentro: media %.4f p95 %.4f p99 %.4f" % (ruido[interior].mean(), np.percentile(ruido[interior], 95), np.percentile(ruido[interior], 99)))

# mapa de zonas problemáticas del relieve (ángulo > 45 grados, en blanco sobre la silueta de las islas)
vis = np.zeros((H, W, 3), dtype=np.float32)
vis[dentro] = 0.25
vis[(ang > 45) & dentro] = (1, 1, 0)
vis[(ang > 60) & dentro] = (1, 0, 0)
guarda(vis, "relieve_mas_de_45.png")
# islas de colores y distancias
rng = np.random.RandomState(3)
pal = rng.rand(nislas, 3) * 0.7 + 0.3
vis = np.zeros((H, W, 3), dtype=np.float32)
vis[dentro] = pal[quien[dentro]]
vis[(~dentro) & (dist <= 8)] = 0.15
guarda(vis, "islas.png")

# ---- densidad de texel y estiramiento por triángulo
e1 = co[tri[:, 1]] - co[tri[:, 0]]; e2 = co[tri[:, 2]] - co[tri[:, 0]]
area3 = np.linalg.norm(np.cross(e1, e2), axis=1) / 2
u1 = (uv[:, 1] - uv[:, 0]) * W; u2 = (uv[:, 2] - uv[:, 0]) * W
area_uv = np.abs(u1[:, 0] * u2[:, 1] - u1[:, 1] * u2[:, 0]) / 2
dens = np.sqrt(area_uv / np.maximum(area3, 1e-12)) / 100.0     # px por cm
p("caras con area UV nula o casi (< 0.05 px2):", int((area_uv < 0.05).sum()), "| caras volteadas en UV:",
  int(((u1[:, 0] * u2[:, 1] - u1[:, 1] * u2[:, 0]) < 0).sum()), "de", nf)
# estiramiento: valores singulares del jacobiano 3D->UV
x_ = e1 / np.maximum(np.linalg.norm(e1, axis=1, keepdims=True), 1e-12)
nrm = np.cross(e1, e2); nrm /= np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-12)
y_ = np.cross(nrm, x_)
q1 = np.stack([(e1 * x_).sum(1), (e1 * y_).sum(1)], axis=1); q2 = np.stack([(e2 * x_).sum(1), (e2 * y_).sum(1)], axis=1)
est = np.ones(nf)
for f in range(nf):
    Q = np.array([q1[f], q2[f]]).T; U = np.array([u1[f], u2[f]]).T
    if abs(np.linalg.det(Q)) < 1e-14:
        continue
    J = U @ np.linalg.inv(Q)
    s = np.linalg.svd(J, compute_uv=False)
    est[f] = s[0] / max(s[1], 1e-9)
p("estiramiento (cociente de escalas): mediana %.2f p90 %.2f p99 %.2f max %.1f | caras con mas de 2: %d (%.1f%% del area) | mas de 3: %d (%.1f%% del area)" % (
    np.median(est), np.percentile(est, 90), np.percentile(est, 99), est.max(), int((est > 2).sum()), 100 * area3[est > 2].sum() / area3.sum(),
    int((est > 3).sum()), 100 * area3[est > 3].sum() / area3.sum()))
cen = co[tri].mean(axis=1)
peor = np.argsort(-est)[:12]
for f in peor:
    p("   cara %5d estiramiento %.1f centro %s area %.1f mm2 isla %d" % (f, est[f], cen[f].round(3).tolist(), area3[f] * 1e6, isla[f]))


def zona(c):
    x, y, z = c
    if z > 1.50:
        return "cabeza"
    if abs(x) > 0.33 and z < 0.89:
        return "mano_d" if x < 0 else "mano_i"
    if z < 0.09 or (z < 0.14 and y < -0.02):
        return "pie"
    if z < 0.80:
        return "pierna"
    if abs(x) > 0.22 and z < 1.38:
        return "brazo"
    return "tronco"


zs = np.array([zona(c) for c in cen])
tot = np.sqrt(area_uv.sum() / area3.sum()) / 100.0
p("densidad de texel global: %.2f px/cm" % tot)
for zn in ("cabeza", "mano_d", "mano_i", "brazo", "tronco", "pierna", "pie"):
    m = zs == zn
    d = np.sqrt(area_uv[m].sum() / area3[m].sum()) / 100.0
    p("  %-7s %5d caras  densidad %.2f px/cm (x%.2f de la global)  min por cara %.2f  p5 %.2f  p95 %.2f  | %.1f%% del area UV" % (
        zn, int(m.sum()), d, d / tot, dens[m].min(), np.percentile(dens[m], 5), np.percentile(dens[m], 95), 100 * area_uv[m].sum() / (W * H)))
# cara (delante de la cabeza) aparte
m = (zs == "cabeza") & (cen[:, 1] < -0.02) & (cen[:, 2] < 1.70)
p("  cara (frente de la cabeza): densidad %.2f px/cm" % (np.sqrt(area_uv[m].sum() / area3[m].sum()) / 100.0))
np.save(os.path.join(OUT, "tri_px.npy"), tri_px)
