"""Recorte ampliado de una toma de tomas.py: referencia (med_) a la izquierda y ligera (lig_) a la derecha.

  python zoom.py <carpeta_tomas> <modo> <luz> <toma> <x0> <y0> <x1> <y1> <factor> <salida.png> [modo2 luz2 ...]

Las coordenadas son píxeles de la toma (origen arriba a la izquierda). Si se dan más pares «modo luz», se apilan
debajo con el mismo recorte (para ver el mismo sitio con color, en arcilla, sin relieve...).
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

carpeta, toma = sys.argv[1], sys.argv[4]
x0, y0, x1, y1, factor = [int(v) for v in sys.argv[5:10]]
salida = sys.argv[10]
pares = [(sys.argv[2], sys.argv[3])] + [(sys.argv[i], sys.argv[i + 1]) for i in range(11, len(sys.argv) - 1, 2)]
GRIS = (150, 153, 158)
filas = []
for modo, luz in pares:
    trozos = []
    for pref in ("med", "lig"):
        ruta = os.path.join(carpeta, "%s_%s_%s_%s.png" % (pref, modo, luz, toma))
        if not os.path.exists(ruta):
            continue
        im = Image.open(ruta).convert("RGBA")
        fondo = Image.new("RGBA", im.size, GRIS + (255,)); fondo.alpha_composite(im)
        r = fondo.convert("RGB").crop((x0, y0, x1, y1)).resize(((x1 - x0) * factor, (y1 - y0) * factor), Image.NEAREST)
        ImageDraw.Draw(r).text((4, 2), "%s %s %s" % ("REF" if pref == "med" else "LIGERA", modo, luz), fill=(255, 255, 0))
        trozos.append(np.asarray(r))
    filas.append(np.concatenate(trozos, axis=1))
Image.fromarray(np.concatenate(filas, axis=0)).save(salida)
print("[zoom]", salida)
