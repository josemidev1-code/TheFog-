"""Busca motas (píxeles sueltos mucho más claros u oscuros que su entorno) en tomas de tomas.py.

  python motas.py <carpeta_tomas> <prefijo> <modo> <luz> <toma1,toma2,...> [umbral]

Una mota es un píxel dentro de la silueta cuya luminancia se aparta de la mediana de su vecindad de 5x5 en más del
umbral (por defecto 70 niveles). Imprime cuántas hay por toma (claras y oscuras) y las posiciones de las primeras,
para poder comparar entre la referencia y la ligera, y entre modos (si la mota sale en «albedo» es de la textura
de color; si sale en «arcilla» es del relieve; si solo sale con luz y cambia con las muestras, es ruido del render).
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

carpeta, pref, modo, luz, tomas = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5].split(",")
UMBRAL = float(sys.argv[6]) if len(sys.argv) > 6 else 70.0
tot_c = tot_o = 0
for toma in tomas:
    im = Image.open(os.path.join(carpeta, "%s_%s_%s_%s.png" % (pref, modo, luz, toma))).convert("RGBA")
    a = np.asarray(im)[..., 3]
    g = im.convert("L")
    med = np.asarray(g.filter(ImageFilter.MedianFilter(5))).astype(np.float64)
    v = np.asarray(g).astype(np.float64)
    # solo bien dentro de la silueta (erosión de 3 px)
    dentro = np.asarray(Image.fromarray((a == 255).astype(np.uint8) * 255).filter(ImageFilter.MinFilter(7))) > 0
    claras = dentro & (v - med > UMBRAL)
    oscuras = dentro & (med - v > UMBRAL)
    tot_c += claras.sum(); tot_o += oscuras.sum()
    ys, xs = np.where(claras)
    print("[motas] %s %-8s %-7s %-16s claras %4d  oscuras %4d  | primeras claras (x,y): %s" % (
        pref, modo, luz, toma, claras.sum(), oscuras.sum(), [(int(x), int(y)) for x, y in zip(xs[:6], ys[:6])]))
print("[motas] %s %s %s TOTAL claras %d oscuras %d" % (pref, modo, luz, tot_c, tot_o))
