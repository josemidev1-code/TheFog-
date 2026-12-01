"""Dibuja la hoja de revisión y exporta los PNG de cada animal y postura."""
import os, sys
from PIL import Image
from siluetas import rasterizar, W, H, ESC
import animales

salida = sys.argv[1] if len(sys.argv) > 1 else "png"
os.makedirs(salida, exist_ok=True)
filas = []
for nombre, (fn, n) in animales.ANIMALES.items():
    fila = []
    for p in range(n):
        im = rasterizar(fn(p), semilla=11 + p * 31 + len(nombre) * 7)
        im.resize((W * 2, H * 2), Image.LANCZOS).save(os.path.join(salida, "%s_%d.png" % (nombre, p)))
        fila.append(im)
    filas.append(fila)
cw, ch = W * ESC // 2, H * ESC // 2
hoja = Image.new("RGB", (cw * 4, ch * len(filas)), (138, 140, 128))
for r, fila in enumerate(filas):
    for c, im in enumerate(fila):
        hoja.paste(im.resize((cw, ch), Image.LANCZOS), (c * cw, r * ch), im.resize((cw, ch), Image.LANCZOS))
hoja.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "hoja.png"))
print("hoja.png", hoja.size)
