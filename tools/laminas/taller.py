# Taller de láminas de la interfaz de THE FOG (hilo interfaces 2, 9/12/2026).
# Herramientas comunes para pintar las láminas (mapa, libreta, papeles, tablet, walkie, piezas del HUD) como imágenes de
# verdad: ruido para el papel, formas por distancia, relieve iluminado (mapa de alturas + luz rasante, como una foto con
# flexo), sombra caída, trazo de lápiz y el acabado «pantalla vieja» (5 bits por canal con tramado).
# Solo necesita numpy y Pillow. Todo con semilla fija: la misma entrada da la misma imagen.
# Medida de las láminas: píxeles de una pantalla de 1080 de alto («px1080»). El juego las escala con alto/1080.
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

AQUI = os.path.dirname(os.path.abspath(__file__))
P = os.path.dirname(os.path.dirname(AQUI))
DESTINO = os.path.join(P, "Assets", "Resources", "UI", "laminas")
PREVIAS = os.path.join(P, "docs", "capturas", "laminas")
FUENTES = os.path.join(P, "Assets", "Resources", "Fuentes")

LUZ = np.array([-0.55, -0.62, 0.56])           # de arriba a la izquierda, rasante (x a la derecha, y hacia abajo, z al ojo)
LUZ = LUZ / np.linalg.norm(LUZ)
CALIDA = np.array([1.00, 0.90, 0.72])          # color de la bombilla
FRIA = np.array([0.62, 0.70, 0.80])            # relleno del ambiente


# ------------------------------------------------------------------ Ruido
def azar(semilla):
    return np.random.RandomState(semilla & 0x7FFFFFFF)


def suave(a, radio):
    """Desenfoque gaussiano de una matriz 2D de float (separable; los radios grandes se hacen a escala reducida)."""
    if radio <= 0:
        return a
    a = np.asarray(a, dtype=np.float32)
    if radio > 6.0:
        # A menor tamaño y vuelta a ampliar: mucho más rápido y sin diferencia apreciable.
        f = int(radio // 3)
        alto, ancho = a.shape
        ch = Image.fromarray(a, mode="F").resize((max(1, ancho // f), max(1, alto // f)), Image.BOX)
        b = suave(np.asarray(ch, dtype=np.float32), radio / f)
        return np.asarray(Image.fromarray(b, mode="F").resize((ancho, alto), Image.BICUBIC), dtype=np.float32)
    n = int(math.ceil(radio * 3.0))
    k = np.exp(-0.5 * (np.arange(-n, n + 1) / float(radio)) ** 2).astype(np.float32)
    k /= k.sum()
    res = a
    for eje in (0, 1):
        ext = np.pad(res, [(n, n) if e == eje else (0, 0) for e in (0, 1)], mode="edge")
        suma = np.zeros_like(res)
        largo = res.shape[eje]
        for i, w in enumerate(k):
            suma += w * (ext[i:i + largo, :] if eje == 0 else ext[:, i:i + largo])
        res = suma
    return res


def ruido(alto, ancho, celda, semilla, octavas=1, persistencia=0.5):
    """Ruido de valor suave entre 0 y 1; «celda» = tamaño en px de la mancha más grande."""
    r = azar(semilla)
    total = np.zeros((alto, ancho), np.float32)
    amp, suma = 1.0, 0.0
    for o in range(octavas):
        c = max(1.0, celda / (2 ** o))
        gw, gh = int(ancho / c) + 3, int(alto / c) + 3
        g = Image.fromarray((r.rand(gh, gw) * 255).astype(np.uint8))
        g = g.resize((int(gw * c), int(gh * c)), Image.BICUBIC)
        a = np.asarray(g, dtype=np.float32)[:alto, :ancho] / 255.0
        total += a * amp
        suma += amp
        amp *= persistencia
    return total / suma


def grano(alto, ancho, semilla, radio=0.0):
    """Ruido fino (un valor por píxel), opcionalmente algo desenfocado, entre 0 y 1."""
    a = azar(semilla).rand(alto, ancho).astype(np.float32)
    if radio > 0:
        a = suave(a, radio)
        a = (a - a.min()) / max(1e-6, a.max() - a.min())
    return a


def fibras(alto, ancho, semilla, largo=14, cantidad=0.004):
    """Fibrillas del papel: rayitas cortas en todas direcciones. Devuelve 0..1."""
    r = azar(semilla)
    im = Image.new("L", (ancho, alto), 0)
    d = ImageDraw.Draw(im)
    n = int(ancho * alto * cantidad)
    for _ in range(n):
        x, y = r.rand() * ancho, r.rand() * alto
        a = r.rand() * math.pi
        l = largo * (0.3 + r.rand())
        d.line([x, y, x + math.cos(a) * l, y + math.sin(a) * l], fill=int(60 + r.rand() * 140), width=1)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), dtype=np.float32) / 255.0


# ------------------------------------------------------------------ Formas (distancia con signo: negativo = dentro)
def rejilla(alto, ancho):
    y, x = np.mgrid[0:alto, 0:ancho].astype(np.float32)
    return x + 0.5, y + 0.5


def d_rect(X, Y, x0, y0, x1, y1, radio=0.0):
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    hx, hy = (x1 - x0) * 0.5 - radio, (y1 - y0) * 0.5 - radio
    qx, qy = np.abs(X - cx) - hx, np.abs(Y - cy) - hy
    fuera = np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2)
    dentro = np.minimum(np.maximum(qx, qy), 0)
    return fuera + dentro - radio


def d_circulo(X, Y, cx, cy, r):
    return np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) - r


def d_segmento(X, Y, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    l2 = dx * dx + dy * dy
    t = np.clip(((X - ax) * dx + (Y - ay) * dy) / max(l2, 1e-6), 0, 1)
    return np.sqrt((X - (ax + dx * t)) ** 2 + (Y - (ay + dy * t)) ** 2)


def mascara(d, borde=1.0):
    """De distancia a cobertura 0..1 con canto suavizado."""
    return np.clip(0.5 - d / borde, 0, 1)


def escalon(a, x0, x1):
    t = np.clip((a - x0) / (x1 - x0), 0, 1)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ Relieve iluminado
def normales(altura, fuerza=1.0):
    gy, gx = np.gradient(altura.astype(np.float32))
    nx, ny, nz = -gx * fuerza, -gy * fuerza, np.ones_like(altura, dtype=np.float32)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return nx / l, ny / l, nz / l


def relieve(albedo, altura, fuerza=1.0, ambiente=0.42, difusa=0.75, especular=0.0, brillo=24.0, luz=None,
            oclusion=0.0, radio_oclusion=6.0, espec_mapa=None, calida=CALIDA, fria=FRIA):
    """albedo: (alto, ancho, 3) en 0..1; altura: (alto, ancho) en px. Devuelve el color iluminado (0..1)."""
    L = LUZ if luz is None else np.asarray(luz, dtype=np.float32) / np.linalg.norm(luz)
    nx, ny, nz = normales(altura, fuerza)
    nl = np.clip(nx * L[0] + ny * L[1] + nz * L[2], 0, 1)
    plano = L[2]                                   # lo que recibe una superficie plana
    luzdif = difusa * nl / plano                   # 1 en lo plano
    col = albedo * (ambiente * fria[None, None, :] + (1 - ambiente) * luzdif[..., None] * calida[None, None, :])
    if oclusion > 0:
        hundido = np.clip((suave(altura, radio_oclusion) - altura) * oclusion, 0, 1)
        col = col * (1 - 0.75 * hundido[..., None])
    if especular > 0:
        # Blinn: mitad entre la luz y el ojo (0, 0, 1).
        hx, hy, hz = L[0], L[1], L[2] + 1.0
        hl = math.sqrt(hx * hx + hy * hy + hz * hz)
        nh = np.clip((nx * hx + ny * hy + nz * hz) / hl, 0, 1)
        e = np.power(nh, brillo) * especular
        if espec_mapa is not None:
            e = e * espec_mapa
        col = col + e[..., None] * calida[None, None, :]
    return np.clip(col, 0, 1)


def sombra_caida(cobertura, dx, dy, radio, fuerza=0.6):
    """Sombra de un objeto (cobertura 0..1) en la mesa: desplazada hacia donde no viene la luz y desenfocada."""
    s = np.roll(np.roll(cobertura, int(round(dy)), axis=0), int(round(dx)), axis=1)
    if dy > 0:
        s[:int(round(dy)), :] = 0
    if dx > 0:
        s[:, :int(round(dx))] = 0
    return np.clip(suave(s, radio) * fuerza, 0, 1)


def componer(color, cobertura, sombra=None):
    """Monta RGBA: el objeto con su cobertura y, por detrás, la sombra negra."""
    a = cobertura.astype(np.float32)
    if sombra is None:
        sombra = np.zeros_like(a)
    alfa = a + sombra * (1 - a)
    rgb = color * (a / np.maximum(alfa, 1e-6))[..., None]
    out = np.dstack([rgb, alfa])
    return np.clip(out, 0, 1)


# ------------------------------------------------------------------ Acabado y salida
BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], np.float32) / 16.0 - 0.5


def pantalla_vieja(rgba, niveles=32, tramado=1.0, grano_fino=0.012, semilla=7, desaturar=0.0):
    """Baja el color a «niveles» por canal con tramado ordenado y algo de grano: el aspecto de imagen de consola vieja."""
    a = rgba.astype(np.float32).copy()
    alto, ancho = a.shape[:2]
    rgb = a[..., :3]
    if desaturar > 0:
        gris = (rgb * np.array([0.299, 0.587, 0.114])).sum(axis=2, keepdims=True)
        rgb = rgb * (1 - desaturar) + gris * desaturar
    if grano_fino > 0:
        rgb = rgb + (azar(semilla).rand(alto, ancho, 1).astype(np.float32) - 0.5) * 2 * grano_fino
    if niveles:
        t = np.tile(BAYER4, (alto // 4 + 1, ancho // 4 + 1))[:alto, :ancho, None]
        rgb = np.floor(np.clip(rgb, 0, 1) * (niveles - 1) + 0.5 + t * tramado) / (niveles - 1)
    a[..., :3] = np.clip(rgb, 0, 1)
    return a


def a_imagen(rgba):
    return Image.fromarray((np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA" if rgba.shape[2] == 4 else "RGB")


def reducir(rgba, factor):
    """Reduce por un factor entero promediando (con el alfa premultiplicado para que los cantos no se ensucien)."""
    if factor == 1:
        return rgba
    alto, ancho = rgba.shape[0] // factor * factor, rgba.shape[1] // factor * factor
    a = rgba[:alto, :ancho].astype(np.float32)
    if a.shape[2] == 4:
        a = a.copy()
        a[..., :3] *= a[..., 3:4]
    a = a.reshape(alto // factor, factor, ancho // factor, factor, a.shape[2]).mean(axis=(1, 3))
    if a.shape[2] == 4:
        a[..., :3] /= np.maximum(a[..., 3:4], 1e-6)
    return a


def guardar(rgba, nombre, previa_sobre=(46, 48, 50), bytes_=True):
    """Guarda la lámina como PNG crudo con extensión .bytes (el juego la lee con LoadImage, sin depender del importador)
    y una vista previa sobre fondo oscuro en docs/capturas/laminas/."""
    os.makedirs(DESTINO, exist_ok=True)
    os.makedirs(PREVIAS, exist_ok=True)
    im = a_imagen(rgba)
    ruta = os.path.join(DESTINO, nombre + (".bytes" if bytes_ else ".png"))
    im.save(ruta, format="PNG", optimize=True)
    fondo = Image.new("RGB", im.size, previa_sobre)
    if im.mode == "RGBA":
        fondo.paste(im, (0, 0), im)
    else:
        fondo.paste(im, (0, 0))
    fondo.save(os.path.join(PREVIAS, nombre + ".jpg"), quality=86)        # la vista previa, ligera: solo es para mirarla
    print("  %-34s %4dx%-4d %7d bytes" % (os.path.relpath(ruta, P), im.width, im.height, os.path.getsize(ruta)))
    return im


def fuente(nombre, tam):
    return ImageFont.truetype(os.path.join(FUENTES, nombre), tam)


# ------------------------------------------------------------------ Papel
def papel(alto, ancho, semilla, base=(0.86, 0.80, 0.66), envejecido=0.5, manchas=0.5, tono_canto=0.35):
    """Albedo y altura de una hoja lisa: fibras, moteado, manchas de humedad, cantos tostados. (alto, ancho, 3), (alto, ancho)."""
    base = np.array(base, np.float32)
    nube = ruido(alto, ancho, 220, semilla, 4)
    medio = ruido(alto, ancho, 38, semilla + 1, 3)
    fino = grano(alto, ancho, semilla + 2, 0.7)
    fib = fibras(alto, ancho, semilla + 3)
    tono = 1.0 + (nube - 0.5) * 0.16 * envejecido + (medio - 0.5) * 0.07 + (fino - 0.5) * 0.06 - fib * 0.05
    col = base[None, None, :] * tono[..., None]
    # Amarilleo desigual: donde la nube es alta, más ocre.
    ocre = np.array([0.80, 0.66, 0.42], np.float32)
    k = escalon(nube, 0.45, 0.85) * 0.28 * envejecido
    col = col * (1 - k[..., None]) + ocre[None, None, :] * tono[..., None] * k[..., None]
    # Manchas de humedad: cercos irregulares, más oscuros en el borde.
    if manchas > 0:
        r = azar(semilla + 9)
        X, Y = rejilla(alto, ancho)
        for _ in range(int(3 + manchas * 5)):
            cx, cy, rad = r.rand() * ancho, r.rand() * alto, (0.04 + r.rand() * 0.10) * max(ancho, alto)
            d = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) / rad + (ruido(alto, ancho, 60, semilla + 20 + _, 3) - 0.5) * 0.9
            dentro = escalon(1.0 - d, 0.0, 0.25)
            cerco = np.exp(-((d - 1.0) / 0.06) ** 2)
            f = (dentro * 0.05 + cerco * 0.10) * manchas
            col = col * (1 - f[..., None] * np.array([0.6, 0.8, 1.2], np.float32)[None, None, :])
        # Motas de óxido.
        for _ in range(int(20 + manchas * 50)):
            cx, cy = r.rand() * ancho, r.rand() * alto
            rad = 0.8 + r.rand() * 2.2
            x0, x1, y0, y1 = int(max(0, cx - 8)), int(min(ancho, cx + 8)), int(max(0, cy - 8)), int(min(alto, cy + 8))
            if x1 <= x0 or y1 <= y0:
                continue
            dd = np.sqrt((X[y0:y1, x0:x1] - cx) ** 2 + (Y[y0:y1, x0:x1] - cy) ** 2)
            f = np.clip(1 - dd / rad, 0, 1) * (0.15 + r.rand() * 0.3)
            col[y0:y1, x0:x1] *= (1 - f[..., None] * np.array([0.5, 0.8, 1.0], np.float32)[None, None, :])
    # Cantos tostados.
    X, Y = rejilla(alto, ancho)
    borde = np.minimum(np.minimum(X, ancho - X), np.minimum(Y, alto - Y))
    q = (1 - escalon(borde + (medio - 0.5) * 40, 0, 0.09 * min(ancho, alto))) * tono_canto
    col = col * (1 - q[..., None] * np.array([0.35, 0.5, 0.7], np.float32)[None, None, :])
    altura = (fino - 0.5) * 0.5 + (medio - 0.5) * 1.2 + fib * 0.4
    return np.clip(col, 0, 1), altura.astype(np.float32)


def canto_gastado(alto, ancho, semilla, margen=10, mordida=6.0, esquinas=14.0):
    """Cobertura 0..1 de una hoja con el canto irregular: roído, con las esquinas romas y alguna rotura."""
    X, Y = rejilla(alto, ancho)
    d = d_rect(X, Y, margen, margen, ancho - margen, alto - margen, esquinas * 0.4)
    ondas = (ruido(alto, ancho, 90, semilla, 2) - 0.5) * mordida * 0.8 + (ruido(alto, ancho, 9, semilla + 1, 2) - 0.5) * mordida * 0.5
    d = d + ondas
    r = azar(semilla + 5)
    # Esquinas gastadas.
    for (cx, cy) in [(margen, margen), (ancho - margen, margen), (margen, alto - margen), (ancho - margen, alto - margen)]:
        rr = esquinas * (0.5 + r.rand())
        d = np.maximum(d, rr - np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) - rr * 0.2)
    return mascara(d, 1.6)


# ------------------------------------------------------------------ Lápiz
class Lapiz:
    """Lienzo de grafito: se dibuja con trazos temblones y de presión desigual; luego se «revela» sobre el papel
    (el grano del papel se come parte del trazo, como el lápiz de verdad)."""

    def __init__(self, ancho, alto, semilla, muestras=2):
        self.w, self.h, self.s = ancho, alto, muestras
        self.im = Image.new("L", (ancho * muestras, alto * muestras), 0)
        self.d = ImageDraw.Draw(self.im)
        self.r = azar(semilla)

    def _camino(self, puntos, temblor, paso):
        """Subdivide la polilínea cada «paso» px y le añade un temblor suave de mano."""
        pts = []
        for i in range(len(puntos) - 1):
            (ax, ay), (bx, by) = puntos[i], puntos[i + 1]
            n = max(1, int(math.hypot(bx - ax, by - ay) / paso))
            for k in range(n):
                t = k / n
                pts.append((ax + (bx - ax) * t, ay + (by - ay) * t))
        pts.append(puntos[-1])
        if temblor <= 0 or len(pts) < 3:
            return pts
        n = len(pts)
        # Temblor: paseo aleatorio suavizado, perpendicular al avance.
        ruido_ = self.r.randn(n)
        k = max(1, int(18 / paso))
        nucleo = np.ones(k) / k
        ruido_ = np.convolve(np.convolve(ruido_, nucleo, mode="same"), nucleo, mode="same") * temblor * math.sqrt(k)
        res = []
        for i, (x, y) in enumerate(pts):
            j0, j1 = max(0, i - 1), min(n - 1, i + 1)
            tx, ty = pts[j1][0] - pts[j0][0], pts[j1][1] - pts[j0][1]
            l = math.hypot(tx, ty) or 1.0
            res.append((x - ty / l * ruido_[i], y + tx / l * ruido_[i]))
        return res

    def trazo(self, puntos, grosor=1.6, presion=0.8, temblor=0.7, paso=4.0, discontinuo=None, afinar=True):
        """Trazo a lápiz. discontinuo = (largo, hueco) en px para una línea de rayas."""
        if len(puntos) < 2:
            return
        pts = self._camino(puntos, temblor, paso)
        n = len(pts)
        s = self.s
        fase = 0.0
        # Presión: varía despacio a lo largo del trazo.
        pr = 1.0 + np.convolve(self.r.randn(n + 8), np.ones(8) / 8, mode="same")[:n] * 0.5
        for i in range(n - 1):
            (ax, ay), (bx, by) = pts[i], pts[i + 1]
            l = math.hypot(bx - ax, by - ay)
            if discontinuo is not None:
                fase += l
                ciclo = discontinuo[0] + discontinuo[1]
                if (fase % ciclo) > discontinuo[0]:
                    continue
            p = presion * min(1.25, max(0.45, pr[i]))
            if afinar:                                   # el trazo entra y sale fino
                p *= min(1.0, 0.45 + i / 3.0, 0.45 + (n - 2 - i) / 3.0)
            v = int(max(0, min(255, p * 255)))
            self.d.line([ax * s, ay * s, bx * s, by * s], fill=v, width=max(1, int(round(grosor * s))))

    def curva(self, cx, cy, radio, a0=0.0, a1=360.0, **kw):
        n = max(6, int(abs(a1 - a0) / 360.0 * 2 * math.pi * radio / 3))
        pts = [(cx + math.cos(math.radians(a0 + (a1 - a0) * k / n)) * radio, cy + math.sin(math.radians(a0 + (a1 - a0) * k / n)) * radio) for k in range(n + 1)]
        self.trazo(pts, **kw)

    def borrar(self, poligono):
        """Limpia una zona (para que lo de delante tape lo de detrás)."""
        self.d.polygon([(x * self.s, y * self.s) for (x, y) in poligono], fill=0)

    def relleno(self, poligono, valor):
        self.d.polygon([(x * self.s, y * self.s) for (x, y) in poligono], fill=int(valor * 255))

    def rayado(self, poligono, angulo, separacion=3.0, grosor=1.0, presion=0.5, temblor=0.4):
        """Rayado de sombreado dentro de un polígono convexo (o casi): rayas paralelas con el ángulo dado."""
        xs = [p[0] for p in poligono]; ys = [p[1] for p in poligono]
        cx, cy = sum(xs) / len(xs), sum(ys) / len(ys)
        rad = max(math.hypot(x - cx, y - cy) for (x, y) in poligono) + 2
        ca, sa = math.cos(math.radians(angulo)), math.sin(math.radians(angulo))
        k = -rad
        while k <= rad:
            # Línea paralela a (ca, sa), desplazada k en la perpendicular; se recorta contra el polígono.
            ox, oy = cx - sa * k, cy + ca * k
            cortes = []
            m = len(poligono)
            for i in range(m):
                (ax, ay), (bx, by) = poligono[i], poligono[(i + 1) % m]
                den = (bx - ax) * sa - (by - ay) * ca
                if abs(den) < 1e-9:
                    continue
                u = ((ox - ax) * sa - (oy - ay) * ca) / den
                if 0 <= u <= 1:
                    px_, py_ = ax + (bx - ax) * u, ay + (by - ay) * u
                    cortes.append((px_ - ox) * ca + (py_ - oy) * sa)
            cortes.sort()
            for j in range(0, len(cortes) - 1, 2):
                t0, t1 = cortes[j] + self.r.rand() * 1.5, cortes[j + 1] - self.r.rand() * 1.5
                if t1 - t0 > 1.5:
                    self.trazo([(ox + ca * t0, oy + sa * t0), (ox + ca * t1, oy + sa * t1)], grosor=grosor, presion=presion * (0.7 + self.r.rand() * 0.5), temblor=temblor, paso=5.0)
            k += separacion * (0.8 + self.r.rand() * 0.4)

    def texto(self, x, y, t, fuente_, presion=0.85, ancla="la", angulo=0.0):
        """Letra escrita con el mismo lápiz (para rótulos fijos de la lámina)."""
        s = self.s
        f = fuente_.font_variant(size=int(fuente_.size * s))
        if abs(angulo) < 0.01:
            self.d.text((x * s, y * s), t, font=f, fill=int(presion * 255), anchor=ancla)
            return
        caja = f.getbbox(t, anchor="mm")
        w, h = caja[2] - caja[0] + 8 * s, caja[3] - caja[1] + 8 * s
        capa = Image.new("L", (int(w), int(h)), 0)
        ImageDraw.Draw(capa).text((w / 2, h / 2), t, font=f, fill=int(presion * 255), anchor="mm")
        capa = capa.rotate(angulo, expand=True, resample=Image.BICUBIC)
        self.im.paste(Image.eval(capa, lambda v: v), (int(x * s - capa.width / 2), int(y * s - capa.height / 2)), capa)
        self.d = ImageDraw.Draw(self.im)

    def cobertura(self, grano_papel=None, mordida=0.55, difuminado=0.0):
        """Grafito 0..1 a la resolución final. El grano del papel deja huecos claros en el trazo."""
        a = np.asarray(self.im.resize((self.w, self.h), Image.LANCZOS), dtype=np.float32) / 255.0
        a = suave(a, 0.45)
        if difuminado > 0:
            a = np.maximum(a, suave(a, 3.0) * difuminado)
        if grano_papel is not None:
            a = a * (1 - mordida + mordida * np.clip(grano_papel * 1.6, 0, 1))
        return np.clip(a, 0, 1)


def revelar(albedo, grafito, color=(0.20, 0.19, 0.18), fuerza=0.92):
    """Pone el grafito (o lápiz de color) sobre el papel."""
    c = np.array(color, np.float32)
    k = np.clip(grafito * fuerza, 0, 1)[..., None]
    return albedo * (1 - k) + c[None, None, :] * k * (0.55 + 0.45 * albedo)
