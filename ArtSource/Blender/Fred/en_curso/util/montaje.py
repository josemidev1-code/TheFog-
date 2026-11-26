"""Pega imágenes en una rejilla:  python montaje.py <salida.png> <columnas> <escala> <imagen> [<imagen> ...]"""
import sys

from PIL import Image

salida, columnas, escala = sys.argv[1], int(sys.argv[2]), float(sys.argv[3])
ims = [Image.open(p).convert("RGB") for p in sys.argv[4:]]
if escala != 1.0:
    ims = [im.resize((max(1, int(im.width * escala)), max(1, int(im.height * escala))), Image.LANCZOS) for im in ims]
w, h = max(im.width for im in ims), max(im.height for im in ims)
filas = (len(ims) + columnas - 1) // columnas
hoja = Image.new("RGB", (w * columnas, h * filas), (40, 40, 40))
for i, im in enumerate(ims):
    hoja.paste(im, ((i % columnas) * w, (i // columnas) * h))
hoja.save(salida)
print("montaje", salida, hoja.size)
