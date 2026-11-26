"""Busca manchas: zonas compactas donde la ligera y la referencia difieren aunque se emborronen las dos imágenes.

  python manchas.py <carpeta_tomas> <modo> <luz> <toma1,toma2,...> [umbral] [radio_de_desenfoque] [salida.png]

Emborrona las dos tomas (para que no cuenten ni la nitidez ni un desplazamiento de un par de píxeles), resta, y
agrupa los píxeles por encima del umbral en manchas conexas, dentro de la silueta común y lejos de su borde.
Imprime, por toma, las mayores: área en píxeles, caja, centro y diferencia media. Si se da una salida, guarda la
lámina de la primera toma con las manchas recuadradas.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

carpeta, modo, luz, tomas = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4].split(",")
UMBRAL = float(sys.argv[5]) if len(sys.argv) > 5 else 18.0
RADIO = float(sys.argv[6]) if len(sys.argv) > 6 else 3.0
SALIDA = sys.argv[7] if len(sys.argv) > 7 else None


def carga(pref, toma):
    im = Image.open(os.path.join(carpeta, "%s_%s_%s_%s.png" % (pref, modo, luz, toma))).convert("RGBA")
    a = np.asarray(im)[..., 3]
    return im, a


def etiqueta(m):
    """Componentes conexas (4 vecinos) por inundación; devuelve lista de (área, x0, y0, x1, y1, lista de píxeles)."""
    h, w = m.shape
    visto = np.zeros_like(m)
    res = []
    ys, xs = np.where(m)
    for y0, x0 in zip(ys, xs):
        if visto[y0, x0]:
            continue
        pila = [(y0, x0)]; visto[y0, x0] = True; px = []
        while pila:
            y, x = pila.pop(); px.append((y, x))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                yy, xx = y + dy, x + dx
                if 0 <= yy < h and 0 <= xx < w and m[yy, xx] and not visto[yy, xx]:
                    visto[yy, xx] = True; pila.append((yy, xx))
        p = np.array(px)
        res.append((len(px), p[:, 1].min(), p[:, 0].min(), p[:, 1].max(), p[:, 0].max(), p))
    return sorted(res, key=lambda t: -t[0])


for i, toma in enumerate(tomas):
    ia, aa = carga("med", toma); ib, ab = carga("lig", toma)
    fa = np.asarray(ia.convert("RGB").filter(ImageFilter.GaussianBlur(RADIO))).astype(np.float64)
    fb = np.asarray(ib.convert("RGB").filter(ImageFilter.GaussianBlur(RADIO))).astype(np.float64)
    comun = Image.fromarray(((aa == 255) & (ab == 255)).astype(np.uint8) * 255).filter(ImageFilter.MinFilter(int(RADIO) * 4 + 1))
    comun = np.asarray(comun) > 0
    d = np.abs(fa - fb).max(axis=2)
    m = (d > UMBRAL) & comun
    comps = [c for c in etiqueta(m) if c[0] >= 12]
    print("[manchas] %-7s %-7s %-17s px por encima de %.0f: %5d (%.2f%% de la silueta) | manchas de 12 px o mas: %d" % (
        modo, luz, toma, UMBRAL, m.sum(), 100.0 * m.sum() / max(comun.sum(), 1), len(comps)))
    for area, x0, y0, x1, y1, p in comps[:6]:
        dm = d[p[:, 0], p[:, 1]].mean()
        ca = fa[p[:, 0], p[:, 1]].mean(axis=0).round().astype(int).tolist(); cb = fb[p[:, 0], p[:, 1]].mean(axis=0).round().astype(int).tolist()
        print("[manchas]      area %4d px  caja (%d,%d)-(%d,%d)  ancho x alto %dx%d  dif.media %.0f  ref %s  lig %s" % (area, x0, y0, x1, y1, x1 - x0 + 1, y1 - y0 + 1, dm, ca, cb))
    if SALIDA and i == 0:
        junto = Image.new("RGB", (ia.width * 2, ia.height), (150, 153, 158))
        junto.paste(ia.convert("RGB"), (0, 0)); junto.paste(ib.convert("RGB"), (ia.width, 0))
        dr = ImageDraw.Draw(junto)
        for area, x0, y0, x1, y1, p in comps[:20]:
            dr.rectangle((ia.width + x0 - 3, y0 - 3, ia.width + x1 + 3, y1 + 3), outline=(255, 255, 0))
            dr.rectangle((x0 - 3, y0 - 3, x1 + 3, y1 + 3), outline=(255, 255, 0))
        junto.save(SALIDA)
