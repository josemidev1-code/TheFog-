"""Texturas del suelo de Valdara, sacadas de las que ya tiene el proyecto (CC0), sin descargar nada.

Las texturas de suelo del proyecto son todas de tierra clara y seca: vistas desde arriba, Valdara parecía un desierto.
Aquí se gradúan hacia un monte húmedo de noviembre en la montaña de León: hojarasca oscura, prado verde apagado,
barro de corral y camino gris. Los mapas de normales son los originales (no cambian).
Uso (desde la raíz del proyecto): python tools/valdara_suelos.py
"""
import os

from PIL import Image, ImageEnhance

SRC = "Assets/Art/Retro/Suelo/"
DST = "Assets/Art/Retro/Suelo/Valdara/"
# nombre: (origen, saturación, brillo, contraste, tinte RGB)
TABLA = {
    "valdara_monte": ("forrest_ground_03/forrest_ground_03_Color.jpg", 0.75, 0.50, 1.15, (0.95, 1.0, 0.82)),
    "valdara_prado": ("grass_path_3/grass_path_3_Color.jpg", 0.80, 0.70, 1.10, (0.84, 1.0, 0.68)),
    "valdara_barro": ("Ground072/Ground072_1K-JPG_Color.jpg", 0.55, 0.52, 1.10, (1.0, 0.97, 0.9)),
    "valdara_camino": ("dry_ground_rocks/dry_ground_rocks_Color.jpg", 0.40, 0.68, 1.05, (0.98, 1.0, 1.0)),
}

os.makedirs(DST, exist_ok=True)
for nombre, (origen, sat, brillo, contraste, tinte) in TABLA.items():
    im = Image.open(SRC + origen).convert("RGB")
    r, g, b = im.split()
    im = Image.merge("RGB", tuple(c.point(lambda v, k=k: min(255, int(v * k))) for c, k in zip((r, g, b), tinte)))
    im = ImageEnhance.Color(im).enhance(sat)
    im = ImageEnhance.Brightness(im).enhance(brillo)
    im = ImageEnhance.Contrast(im).enhance(contraste)
    im.save(DST + nombre + "_Color.jpg", quality=90)
    print(nombre, im.resize((1, 1)).getpixel((0, 0)))
