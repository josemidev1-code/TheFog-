"""Texturas de los modelos del pueblo: tamaño y gradación hacia la paleta de THE FOG.

- Color: menos saturado (Tripo pinta ocres y tejas demasiado vivos para un pueblo húmedo de noviembre), algo más
  oscuro y frío, La gradación es global: no se inventan detalles.
- Todas las texturas, como mucho a 1024 px (Unity las baja a 1024 o 512 con el ajuste retro; así el repo pesa menos).
Uso: python tools/valdara_texturas.py <carpeta_del_modelo>
"""
import os
import sys

from PIL import Image, ImageEnhance

MAX = 1024
SATURACION = 0.72
BRILLO = 0.9
FRIO = (0.97, 0.99, 1.02)   # multiplicadores R, G, B

carpeta = sys.argv[1]
for f in sorted(os.listdir(carpeta)):
    if not f.lower().endswith((".png", ".jpg", ".jpeg")):
        continue
    ruta = os.path.join(carpeta, f)
    im = Image.open(ruta)
    im.load()
    if max(im.size) > MAX:
        im = im.resize((MAX, MAX * im.size[1] // im.size[0]), Image.LANCZOS)
    if "_Color" in f:
        modo = im.mode
        rgb = im.convert("RGB")
        rgb = ImageEnhance.Color(rgb).enhance(SATURACION)
        rgb = ImageEnhance.Brightness(rgb).enhance(BRILLO)
        r, g, b = rgb.split()
        r = r.point(lambda v: min(255, int(v * FRIO[0])))
        g = g.point(lambda v: min(255, int(v * FRIO[1])))
        b = b.point(lambda v: min(255, int(v * FRIO[2])))
        rgb = Image.merge("RGB", (r, g, b))
        if modo == "RGBA":
            rgb.putalpha(im.getchannel("A"))
        im = rgb
    if f.lower().endswith((".jpg", ".jpeg")):
        im.convert("RGB").save(ruta, quality=90)
    else:
        im.save(ruta, optimize=True)
