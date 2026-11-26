"""Compara dos tiras de vistas (referencia y revisada) hechas con vistas.py: diferencia de color y siluetas.

  python comparar.py <ref.png> <rev.png> <carpeta_salida> <prefijo> <ancho_de_cada_vista> [nombres separados por comas]

Para cada vista de la tira:
  - silueta = píxeles que no son del color del fondo (se toma el de la esquina superior izquierda);
  - coincidencia de siluetas (intersección / unión) y píxeles que sobran o faltan;
  - diferencia media de color (0-255, media de |dR|,|dG|,|dB|) dentro de la silueta común, y percentil 95;
  - deja <prefijo>_<vista>.png con  referencia | revisada | diferencia x4 | siluetas (rojo: falta, verde: sobra).
Además parte la silueta en franjas de altura para decir dónde se concentra la diferencia.
"""
import sys
import os

import numpy as np
from PIL import Image

ref_ruta, rev_ruta, out, prefijo, ancho = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], int(sys.argv[5])
nombres = sys.argv[6].split(",") if len(sys.argv) > 6 else None
os.makedirs(out, exist_ok=True)
ref = np.asarray(Image.open(ref_ruta).convert("RGB")).astype(np.int32)
rev = np.asarray(Image.open(rev_ruta).convert("RGB")).astype(np.int32)
assert ref.shape == rev.shape, (ref.shape, rev.shape)
alto = ref.shape[0]
n = ref.shape[1] // ancho
fondo = ref[0, 0]
print("[comparar] fondo", fondo.tolist(), "vistas", n, "tamano", ref.shape)


def silueta(im):
    """Píxeles que se apartan del color del fondo más de 6 niveles en algún canal."""
    return (np.abs(im - fondo).max(axis=2) > 6)


for i in range(n):
    a = ref[:, i * ancho:(i + 1) * ancho]
    b = rev[:, i * ancho:(i + 1) * ancho]
    sa, sb = silueta(a), silueta(b)
    inter, union = (sa & sb).sum(), (sa | sb).sum()
    falta, sobra = (sa & ~sb).sum(), (~sa & sb).sum()
    d = np.abs(a - b).mean(axis=2)
    comun = sa & sb
    nombre = nombres[i] if nombres else str(i)
    print("[comparar] %-14s IoU %.4f  falta %5d px  sobra %5d px  de %6d | dif.media %.2f  p95 %.1f  p99 %.1f  max %.0f | dif. en toda la union %.2f" % (
        nombre, inter / max(union, 1), falta, sobra, sa.sum(), d[comun].mean(), np.percentile(d[comun], 95), np.percentile(d[comun], 99), d[comun].max(),
        d[sa | sb].mean()))
    # Por franjas de altura (10 franjas de la silueta de la referencia)
    filas = np.where(sa.any(axis=1))[0]
    if len(filas):
        f0, f1 = filas[0], filas[-1] + 1
        cortes = np.linspace(f0, f1, 11).astype(int)
        trozos = []
        for k in range(10):
            m = comun[cortes[k]:cortes[k + 1]]
            dd = d[cortes[k]:cortes[k + 1]]
            trozos.append("%.1f" % (dd[m].mean() if m.any() else 0.0))
        print("[comparar]    franjas de arriba abajo (dif. media): " + " ".join(trozos))
    # Media de color (para ver si hay un tinte)
    print("[comparar]    color medio ref %s  rev %s" % (np.round(a[comun].mean(axis=0), 1).tolist(), np.round(b[comun].mean(axis=0), 1).tolist()))
    dif_img = np.clip(np.abs(a - b) * 4, 0, 255).astype(np.uint8)
    sil = np.zeros_like(dif_img)
    sil[comun] = (70, 70, 70)
    sil[sa & ~sb] = (255, 0, 0)
    sil[~sa & sb] = (0, 255, 0)
    junto = np.concatenate([a.astype(np.uint8), b.astype(np.uint8), dif_img, sil], axis=1)
    Image.fromarray(junto).save(os.path.join(out, "%s_%s.png" % (prefijo, nombre)))
