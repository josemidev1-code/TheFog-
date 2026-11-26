"""Busca texels sueltos («sal») en el mapa de relieve y en el de color: píxeles que no se parecen a ninguno de sus vecinos.

  python sal_relieve.py <Fred_Normal.png> <Fred_Color.png> <salida.png>

Relieve: un texel es sal si su normal se aparta más de 25 grados de la mediana de sus 8 vecinos y esos vecinos, entre
sí, se parecen (desviación media respecto a su mediana < 8 grados). Color: lo mismo con 40 niveles y 8 niveles.
Deja una imagen con los texels marcados (rojo: relieve, amarillo: color) sobre el relieve atenuado, e imprime el
recuento y las primeras posiciones (x, y de la imagen, origen arriba a la izquierda).
"""
import sys

import numpy as np
from PIL import Image

nor = np.asarray(Image.open(sys.argv[1]).convert("RGB")).astype(np.float64)
col = np.asarray(Image.open(sys.argv[2]).convert("RGB")).astype(np.float64)
H, W = nor.shape[:2]
n = nor / 255.0 * 2 - 1
n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
fondo = (np.abs(nor - np.array([128, 128, 255])).max(axis=2) <= 1)


def vecinos(a):
    """Pila con los 8 vecinos de cada píxel."""
    return np.stack([np.roll(np.roll(a, dy, axis=0), dx, axis=1) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if (dx, dy) != (0, 0)])


v = vecinos(n)                                     # (8, H, W, 3)
med = np.median(v, axis=0); med /= np.maximum(np.linalg.norm(med, axis=2, keepdims=True), 1e-6)
ang = np.degrees(np.arccos(np.clip((n * med).sum(axis=2), -1, 1)))
disp = np.degrees(np.arccos(np.clip((v * med[None]).sum(axis=3), -1, 1))).mean(axis=0)
sal_n = (ang > 25) & (disp < 8) & ~fondo
vc = vecinos(col)
medc = np.median(vc, axis=0)
difc = np.abs(col - medc).max(axis=2)
dispc = np.abs(vc - medc[None]).max(axis=3).mean(axis=0)
negro = col.max(axis=2) == 0
sal_c = (difc > 40) & (dispc < 8) & ~negro
ys, xs = np.where(sal_n)
print("[sal] relieve: %d texels sueltos (de %d con dato); primeros (x, y, angulo): %s" % (
    sal_n.sum(), (~fondo).sum(), [(int(x), int(y), round(float(ang[y, x]), 1)) for x, y in zip(xs[:12], ys[:12])]))
ys, xs = np.where(sal_c)
print("[sal] color: %d texels sueltos; primeros (x, y, dif): %s" % (sal_c.sum(), [(int(x), int(y), int(difc[y, x])) for x, y in zip(xs[:12], ys[:12])]))
# Grano fino: diferencia angular media entre texels vecinos (horizontal) por bloques, para ver si hay ruido de muestreo
dh = np.degrees(np.arccos(np.clip((n[:, 1:] * n[:, :-1]).sum(axis=2), -1, 1)))
ok = ~fondo[:, 1:] & ~fondo[:, :-1]
print("[sal] relieve: angulo entre texels vecinos: media %.2f  mediana %.2f  p95 %.1f  p99 %.1f grados" % (
    dh[ok].mean(), np.median(dh[ok]), np.percentile(dh[ok], 95), np.percentile(dh[ok], 99)))
vis = (nor * 0.35).astype(np.uint8)
for m, c in ((sal_n, (255, 0, 0)), (sal_c, (255, 255, 0))):
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            vis[np.roll(np.roll(m, dy, axis=0), dx, axis=1)] = c
Image.fromarray(vis).save(sys.argv[3])
