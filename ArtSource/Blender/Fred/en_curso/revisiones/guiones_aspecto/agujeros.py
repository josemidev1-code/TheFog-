"""Busca agujeros en la silueta de las tomas de tomas.py: píxeles con alfa < 1 rodeados de píxeles opacos.

  python agujeros.py <carpeta_tomas> <prefijo> <modo> <luz> <toma1,toma2,...>

Con fondo transparente, un píxel interior con alfa por debajo de 255 quiere decir que algún rayo ha atravesado la
malla sin tocarla (grieta entre caras, cara que falta) o que el material deja pasar la luz. Imprime cuántos hay por
toma, su alfa y su posición.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

carpeta, pref, modo, luz, tomas = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5].split(",")
total = 0
for toma in tomas:
    im = Image.open(os.path.join(carpeta, "%s_%s_%s_%s.png" % (pref, modo, luz, toma))).convert("RGBA")
    a = np.asarray(im)[..., 3]
    # interior: a 4 px o más del borde de la silueta (cierre morfológico para no perder los propios agujeros)
    solido = Image.fromarray((a > 0).astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    interior = np.asarray(solido.filter(ImageFilter.MinFilter(9))) > 0
    ag = interior & (a < 255)
    total += ag.sum()
    ys, xs = np.where(ag)
    print("[agujeros] %s %-7s %-7s %-17s %4d px con alfa<255 en el interior | (x, y, alfa): %s" % (
        pref, modo, luz, toma, ag.sum(), [(int(x), int(y), int(a[y, x])) for x, y in zip(xs[:8], ys[:8])]))
print("[agujeros] %s %s %s TOTAL %d" % (pref, modo, luz, total))
