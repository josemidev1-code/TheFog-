"""Monta en una lámina las tomas de tomas.py de la referencia (med_) y de la ligera (lig_) y mide la diferencia.

  python montar.py <carpeta_tomas> <modo> <luz> <toma1,toma2,...> <salida.png> [--sin-dif] [--columnas N]

Por cada toma: referencia | ligera | diferencia x4 (o, en modo «normal», el ángulo entre normales: 0 grados negro,
45 grados o más blanco). Imprime por toma: coincidencia de siluetas (IoU del alfa), píxeles que faltan y sobran,
diferencia media de color en la silueta común y, en modo «normal», ángulo medio, p95 y fracción por encima de 20 y 45 grados.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

carpeta, modo, luz, tomas, salida = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4].split(","), sys.argv[5]
SIN_DIF = "--sin-dif" in sys.argv
COLS = int(sys.argv[sys.argv.index("--columnas") + 1]) if "--columnas" in sys.argv else 1
GRIS = np.array([150, 153, 158], dtype=np.float64)


def carga(pref, toma):
    im = np.asarray(Image.open(os.path.join(carpeta, "%s_%s_%s_%s.png" % (pref, modo, luz, toma))).convert("RGBA")).astype(np.float64)
    return im[..., :3], im[..., 3] / 255.0


def sobre_gris(rgb, a):
    return (rgb * a[..., None] + GRIS * (1 - a[..., None])).astype(np.uint8)


filas = []
for toma in tomas:
    a_rgb, a_a = carga("med", toma)
    b_rgb, b_a = carga("lig", toma)
    sa, sb = a_a > 0.5, b_a > 0.5
    dentro = (a_a > 0.99) & (b_a > 0.99)
    iou = (sa & sb).sum() / max((sa | sb).sum(), 1)
    txt = "[montar] %-7s %-7s %-16s IoU %.4f falta %5d sobra %5d de %6d" % (modo, luz, toma, iou, (sa & ~sb).sum(), (~sa & sb).sum(), sa.sum())
    if modo == "normal":
        na = a_rgb / 255.0 * 2 - 1; nb = b_rgb / 255.0 * 2 - 1
        la = np.linalg.norm(na, axis=2); lb = np.linalg.norm(nb, axis=2)
        ok = dentro & (la > 0.5) & (lb > 0.5)
        cosang = (na * nb).sum(axis=2) / np.maximum(la * lb, 1e-6)
        ang = np.degrees(np.arccos(np.clip(cosang, -1, 1)))
        v = ang[ok]
        txt += " | angulo medio %.1f  mediana %.1f  p95 %.1f  >20: %.1f%%  >45: %.1f%%  >90: %.2f%%" % (
            v.mean(), np.median(v), np.percentile(v, 95), 100 * (v > 20).mean(), 100 * (v > 45).mean(), 100 * (v > 90).mean())
        dif = np.zeros(a_rgb.shape, dtype=np.uint8)
        g = np.clip(ang / 45.0 * 255, 0, 255); g[~ok] = 0
        dif[...] = g[..., None]
    else:
        d = np.abs(a_rgb - b_rgb).mean(axis=2)
        v = d[dentro]
        txt += " | dif.media %.2f p95 %.1f p99 %.1f | medio ref %s lig %s" % (v.mean(), np.percentile(v, 95), np.percentile(v, 99),
                                                                           np.round(a_rgb[dentro].mean(axis=0), 1).tolist(), np.round(b_rgb[dentro].mean(axis=0), 1).tolist())
        dif = np.clip(np.abs(a_rgb - b_rgb) * 4, 0, 255)
        dif[~(sa | sb)] = 0
        dif = dif.astype(np.uint8)
        # silueta: rojo donde falta, verde donde sobra
        dif[sa & ~sb] = (255, 0, 0); dif[~sa & sb] = (0, 255, 0)
    print(txt)
    trozos = [sobre_gris(a_rgb, a_a), sobre_gris(b_rgb, b_a)] + ([] if SIN_DIF else [dif])
    fila = Image.fromarray(np.concatenate(trozos, axis=1))
    ImageDraw.Draw(fila).text((6, 4), "%s %s %s   ref | ligera%s" % (toma, modo, luz, "" if SIN_DIF else " | dif"), fill=(255, 255, 0))
    filas.append(np.asarray(fila))
# rejilla
n = len(filas); cols = COLS; rens = (n + cols - 1) // cols
h, w = filas[0].shape[:2]
lamina = np.zeros((rens * h, cols * w, 3), dtype=np.uint8)
for i, f in enumerate(filas):
    r, c = divmod(i, cols)
    lamina[r * h:(r + 1) * h, c * w:(c + 1) * w] = f
Image.fromarray(lamina).save(salida)
