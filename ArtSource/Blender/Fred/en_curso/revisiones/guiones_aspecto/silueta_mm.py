"""Cuánto se aparta la silueta de la ligera de la de la referencia, en milímetros, por toma.

  python silueta_mm.py <carpeta_tomas> <modo> <luz> <toma:metros_que_caben,...>

Para cada píxel de la silueta de la referencia que la ligera no cubre («falta») se mide la distancia al píxel más
cercano de la silueta de la ligera, y al revés («sobra»). Imprime el máximo y el percentil 99 de cada una, en mm, y
dónde cae el máximo (x, y de la imagen). Distancias euclídeas por transformada de distancia exacta (dos pasadas).
"""
import os
import sys

import numpy as np
from PIL import Image

carpeta, modo, luz = sys.argv[1], sys.argv[2], sys.argv[3]
tomas = [t.split(":") for t in sys.argv[4].split(",")]


def distancia(m):
    """Distancia euclídea de cada píxel al píxel verdadero más cercano de m (Felzenszwalb por filas y columnas)."""
    h, w = m.shape
    INF = 1e12
    f = np.where(m, 0.0, INF)

    def una_d(f):
        n = len(f)
        d = np.zeros(n); v = np.zeros(n, dtype=np.int64); z = np.zeros(n + 1)
        k = 0; v[0] = 0; z[0] = -INF; z[1] = INF
        for q in range(1, n):
            while True:
                s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2 * q - 2 * v[k])
                if s <= z[k]:
                    k -= 1
                else:
                    break
            k += 1; v[k] = q; z[k] = s; z[k + 1] = INF
        k = 0
        for q in range(n):
            while z[k + 1] < q:
                k += 1
            d[q] = (q - v[k]) ** 2 + f[v[k]]
        return d

    for x in range(w):
        f[:, x] = una_d(f[:, x])
    for y in range(h):
        f[y, :] = una_d(f[y, :])
    return np.sqrt(f)


for toma, metros in tomas:
    a = np.asarray(Image.open(os.path.join(carpeta, "med_%s_%s_%s.png" % (modo, luz, toma))).convert("RGBA"))[..., 3] > 127
    b = np.asarray(Image.open(os.path.join(carpeta, "lig_%s_%s_%s.png" % (modo, luz, toma))).convert("RGBA"))[..., 3] > 127
    mm = float(metros) * 1000.0 / a.shape[1]
    da, db = distancia(a), distancia(b)
    falta = db[a & ~b] * mm; sobra = da[~a & b] * mm
    txt = "[silueta] %-16s %.2f mm/px | falta: %5d px" % (toma, mm, len(falta))
    if len(falta):
        ys, xs = np.where(a & ~b); k = falta.argmax()
        txt += " max %.1f mm en (%d,%d) p99 %.1f mm" % (falta.max(), xs[k], ys[k], np.percentile(falta, 99))
    txt += " | sobra: %5d px" % len(sobra)
    if len(sobra):
        ys, xs = np.where(~a & b); k = sobra.argmax()
        txt += " max %.1f mm en (%d,%d) p99 %.1f mm" % (sobra.max(), xs[k], ys[k], np.percentile(sobra, 99))
    print(txt)
