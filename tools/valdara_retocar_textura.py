"""Termina una casa de Tripo del pueblo para la imagen del juego (180 líneas, paleta de 32 colores con tramado).

Color (sobre las mismas UV; la malla no se toca):
- Mediana: quita el grano y las manchas pequeñas de la textura de Tripo, que en el juego salen como ruido, sin emborronar
  los bordes de ventanas, puertas, sillares y tejas.
- Baja a 512 px: píxel gordo y limpio con el filtro Point.
- Se deshace el enfriado de la primera tanda (los blancos fríos caían en el gris verdoso de la paleta y la cal salía
  azulada), con más contraste entre cal, piedra, madera y teja, y la saturación justa para que no se funda todo.
- Pocos colores por casa, sin tramado: paños lisos, como una textura pintada a mano. El tramado ya lo pone el juego.
Material: mate y solo color. Se quitan el mapa de normales y el de rugosidad (brillo de plástico con la linterna, y a
180 líneas el relieve no se ve).

Uso: python tools/valdara_retocar_textura.py <carpeta_modelo> <nombre> [tam=512] [saturacion=1.3] [colores=28]
Parte de <nombre>_Grande_Color.png si existe (la deja tools/valdara_retocar.py, con la trasera) y, si no, de la .jpg.
"""
import json
import os
import sys

from PIL import Image, ImageEnhance, ImageFilter

carpeta, nombre = sys.argv[1], sys.argv[2]
TAM = int(sys.argv[3]) if len(sys.argv) > 3 else 512
SATURACION = float(sys.argv[4]) if len(sys.argv) > 4 else 1.3
COLORES = int(sys.argv[5]) if len(sys.argv) > 5 else 28
CALIDO = (1.06, 1.0, 0.89)   # multiplicadores R, G, B
CONTRASTE = 1.22

base = os.path.join(carpeta, nombre + "_Grande_Color")
# La .png vale si la acaba de dejar valdara_retocar.py (es más nueva que la .jpg de la preparación) o si ya no hay .jpg.
con_png = os.path.exists(base + ".png") and (not os.path.exists(base + ".jpg") or os.path.getmtime(base + ".png") > os.path.getmtime(base + ".jpg"))
origen = base + (".png" if con_png else ".jpg")
im = Image.open(origen).convert("RGB")
im.load()
im = im.filter(ImageFilter.MedianFilter(7))
im = im.resize((TAM, TAM), Image.BOX)
im = im.filter(ImageFilter.MedianFilter(3))
r, g, b = im.split()
r = r.point(lambda v: min(255, int(v * CALIDO[0])))
g = g.point(lambda v: min(255, int(v * CALIDO[1])))
b = b.point(lambda v: min(255, int(v * CALIDO[2])))
im = Image.merge("RGB", (r, g, b))
im = ImageEnhance.Color(im).enhance(SATURACION)
im = ImageEnhance.Contrast(im).enhance(CONTRASTE)
im = im.quantize(colors=COLORES, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
im.save(base + ".png", optimize=True)

# glTF: una sola textura (color), material mate.
ruta = os.path.join(carpeta, nombre + ".gltf")
with open(ruta, encoding="utf-8") as f:
    g = json.load(f)
g["images"] = [{"mimeType": "image/png", "name": nombre + "_Grande_Color", "uri": nombre + "_Grande_Color.png"}]
g["textures"] = [{"sampler": 0, "source": 0}]
for m in g["materials"]:
    m.pop("normalTexture", None)
    m["pbrMetallicRoughness"] = {"baseColorTexture": {"index": 0}, "metallicFactor": 0, "roughnessFactor": 1}
with open(ruta, "w", encoding="utf-8", newline="\n") as f:
    json.dump(g, f, indent="\t", separators=(",", ":"), ensure_ascii=False)
    f.write("\n")

# Fuera lo que ya no se usa (y su .meta, que Unity borraría igual).
for resto in ("_Grande_Color.jpg", "_Grande_Normal.png", "_Grande_Rugosidad.jpg"):
    for ext in ("", ".meta"):
        p = os.path.join(carpeta, nombre + resto + ext)
        if os.path.exists(p):
            os.remove(p)
print(f"VALDARA_TEXTURA {nombre}: {TAM} px, {COLORES} colores")
