"""Siluetas de los animales de THE FOG, trazadas a mano como curvas.

Cada animal mira a la derecha en un lienzo de 128 × 96 (mismas medidas que DibujoSiluetas.cs): las pezuñas en y = 90.
Las partes se componen con curvas cerradas suaves (Catmull-Rom) y las patas con su línea central y su grosor en cada
punto, para que tengan muslo, rodilla, corvejón y caña. Se rasteriza a 4x y se le come el borde con niebla.
"""
import math, random, io
import numpy as np
from PIL import Image, ImageFilter
import cairosvg

W, H, PIES = 128, 96, 90
ESC = 4


def suave(pts, cerrado=True, t=0.5):
    """Curva Catmull-Rom por los puntos, como camino SVG de Bézier cúbicas."""
    n = len(pts)
    if n < 3:
        return ""
    P = pts + pts[:3] if cerrado else [pts[0]] + pts + [pts[-1]]
    d = "M%.2f,%.2f" % tuple(P[1] if cerrado else pts[0])
    rng = range(1, n + 1) if cerrado else range(1, n)
    for i in rng:
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        c1 = (p1[0] + (p2[0] - p0[0]) * t / 3, p1[1] + (p2[1] - p0[1]) * t / 3)
        c2 = (p2[0] - (p3[0] - p1[0]) * t / 3, p2[1] - (p3[1] - p1[1]) * t / 3)
        d += " C%.2f,%.2f %.2f,%.2f %.2f,%.2f" % (c1 + c2 + tuple(p2))
    return d + (" Z" if cerrado else "")


def miembro(linea, anchos):
    """Pata o cola: contorno cerrado alrededor de una línea central con un grosor en cada punto."""
    izq, der = [], []
    n = len(linea)
    for i, (x, y) in enumerate(linea):
        a = linea[max(0, i - 1)]
        b = linea[min(n - 1, i + 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]
        lg = math.hypot(dx, dy) or 1
        nx, ny = -dy / lg, dx / lg
        w = anchos[i] / 2
        izq.append((x + nx * w, y + ny * w))
        der.append((x - nx * w, y - ny * w))
    return suave(izq + der[::-1])


def pezuna(x, y, ancho=2.6, alto=2.2, mira=1):
    """Una pezuña: más ancha abajo, con la punta hacia delante."""
    return suave([(x - ancho / 2, y - alto), (x + ancho / 2 * 0.8, y - alto), (x + ancho / 2 + mira * 0.8, y), (x - ancho / 2, y)])


def svg(partes):
    def uno(p):
        if isinstance(p, tuple):
            return '<path transform="translate(%.2f,%.2f)" d="%s"/>' % (p[1], p[2], p[0])
        return '<path d="%s"/>' % p
    cuerpo = "".join(uno(p) for p in partes if p)
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d">'
            '<g fill="#0b0c0b" fill-rule="nonzero">%s</g></svg>' % (W * ESC, H * ESC, W, H, cuerpo))


def rasterizar(partes, semilla=11, niebla=True):
    png = cairosvg.svg2png(bytestring=svg(partes).encode())
    im = Image.open(io.BytesIO(png)).convert("RGBA")
    a = np.asarray(im.split()[3]).astype(np.float32) / 255.0
    if niebla:
        # Borde algo blando y comido por la niebla, más abajo (la niebla se pega al suelo y se come las pezuñas).
        rng = np.random.default_rng(semilla)
        hh, ww = a.shape
        ruido = np.zeros_like(a)
        for esc, peso in ((48, 0.55), (16, 0.3), (6, 0.15)):
            r = rng.random((hh // esc + 2, ww // esc + 2)).astype(np.float32)
            r = np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((ww + esc * 2, hh + esc * 2), Image.BICUBIC))[:hh, :ww] / 255.0
            ruido += r * peso
        ab = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(ESC * 0.9))).astype(np.float32) / 255.0
        borde = 1.0 - np.abs(ab * 2 - 1)
        y = np.arange(hh)[:, None] / ESC
        abajo = np.clip((y - (PIES - 9)) / 9.0, 0, 1)
        come = (borde * 0.75 + abajo * 0.55) * (1.0 - ruido)
        a = np.clip(ab * (1.0 - come * 0.9), 0, 1)
        a = np.clip((a - 0.12) / 0.75, 0, 1)
        a = a * a * (3 - 2 * a)
    al = (a * 255).astype(np.uint8)
    out = Image.new("RGBA", im.size, (11, 12, 11, 0))
    out.putalpha(Image.fromarray(al))
    return out
