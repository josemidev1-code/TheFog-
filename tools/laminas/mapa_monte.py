# El mapa del monte de Valdara, dibujado a lápiz sobre una hoja doblada (THE FOG, hilo interfaces 2).
#   python tools/laminas/mapa_monte.py
# Referencia: la guía de interfaces de Josemi, página 4 («plano de papel dibujado a lápiz») y los mapas de Silent Hill 2
# y Firewatch (el personaje apunta encima con lápiz rojo). Los datos del terreno están en tools/laminas/datos/monte.json
# (copia de MundoBosque.cs) y los rótulos se leen de BosqueGuion.cs: si cambia cualquiera de los dos, volver a lanzarlo.
# Escribe Assets/Resources/UI/laminas/mapa_monte.bytes (la hoja, PNG con transparencia), mapa_monte_datos.json (dónde cae
# cada metro del mundo y cada anotación de Daniel) y las marcas a lápiz rojo (mapa_marca_*.bytes).
import json, math, os, re, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import taller as T

GUION = os.path.join(T.P, "Assets", "Scripts", "Entorno", "BosqueGuion.cs")
MENORES = {"de", "del", "la", "el", "los", "las", "y", "a", "al", "en"}


def constantes(ruta):
    """Las cadenas con nombre de BosqueGuion.cs: Nombre = "texto"."""
    fuente = open(ruta, encoding="utf-8").read()
    res = {}
    for m in re.finditer(r'\b([A-Za-z_][A-Za-z0-9_]*)\s*=\s*"((?:[^"\\]|\\.)*)"', fuente):
        res.setdefault(m.group(1), m.group(2).replace('\\"', '"').replace("\\n", "\n"))
    return res


def de_mano(t):
    """«CUARTEL DEL GUARDA» -> «Cuartel del Guarda»: como lo rotularía alguien a mano. Solo toca las palabras en mayúsculas."""
    res = []
    for i, p in enumerate(t.split(" ")):
        if p != p.upper() or not any(c.isalpha() for c in p):
            res.append(p)
            continue
        m = p.lower()
        res.append(m if (i > 0 and m in MENORES) else m[:1].upper() + m[1:])
    return " ".join(res)


def chaikin(pts, veces=3):
    for _ in range(veces):
        nuevo = [pts[0]]
        for i in range(len(pts) - 1):
            (ax, ay), (bx, by) = pts[i], pts[i + 1]
            nuevo.append((ax * 0.75 + bx * 0.25, ay * 0.75 + by * 0.25))
            nuevo.append((ax * 0.25 + bx * 0.75, ay * 0.25 + by * 0.75))
        nuevo.append(pts[-1])
        pts = nuevo
    return pts


def desplazada(pts, d):
    res = []
    n = len(pts)
    for i in range(n):
        j0, j1 = max(0, i - 1), min(n - 1, i + 1)
        tx, ty = pts[j1][0] - pts[j0][0], pts[j1][1] - pts[j0][1]
        l = math.hypot(tx, ty) or 1.0
        res.append((pts[i][0] - ty / l * d, pts[i][1] + tx / l * d))
    return res


def dist_polilinea(x, y, pts):
    mejor = 1e9
    for i in range(len(pts) - 1):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]
        dx, dy = bx - ax, by - ay
        l2 = dx * dx + dy * dy
        t = 0.0 if l2 < 1e-9 else max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / l2))
        mejor = min(mejor, math.hypot(x - (ax + dx * t), y - (ay + dy * t)))
    return mejor


class Mapa:
    def __init__(self, datos, textos):
        self.d, self.t = datos, textos
        v = datos["ventana"]
        self.ppm = datos["px_por_metro"]
        self.m = datos["margen"]
        self.wd, self.hd = int(round((v["x1"] - v["x0"]) * self.ppm)), int(round((v["z1"] - v["z0"]) * self.ppm))
        self.W, self.H = self.wd + 2 * self.m, self.hd + 2 * self.m
        self.r = T.azar(1987)
        self.lp = T.Lapiz(self.W, self.H, 1987)
        self.rojo = T.Lapiz(self.W, self.H, 1988)
        self.calvas = []                      # rectángulos (x0, y0, x1, y1) sin árboles ni curvas: rótulos y notas
        self.f_rotulo = T.fuente("Manuscrita-Regular.ttf", 36)
        self.f_titulo = T.fuente("Manuscrita-Regular.ttf", 78)
        self.f_sub = T.fuente("Manuscrita-Regular.ttf", 44)
        self.f_num = T.fuente("Manuscrita-Regular.ttf", 30)

    def px(self, x, z):
        v = self.d["ventana"]
        return (self.m + (x - v["x0"]) * self.ppm, self.m + (v["z1"] - z) * self.ppm)

    # ---------------------------------------------------------- rótulos
    def caja_texto(self, texto, fuente, en, ancla, giro=0.0, margen=7, ancho_m=None):
        x, y = self.px(*en)
        lineas = texto.split("\n")
        if ancho_m:
            # Texto que el juego parte en renglones (anotación larga): se reserva el ancho dado y dos renglones.
            w, h = ancho_m * self.ppm, fuente.size * 2.3
        else:
            w = max(fuente.getlength(l) for l in lineas)
            h = fuente.size * 1.05 * len(lineas)
        x0 = x if ancla == "izq" else x - w if ancla == "der" else x - w / 2
        if abs(giro) > 0.5:
            c, s = abs(math.cos(math.radians(giro))), abs(math.sin(math.radians(giro)))
            w2, h2 = w * c + h * s, w * s + h * c
            cx, cy = x0 + w / 2, y
            return (cx - w2 / 2 - margen, cy - h2 / 2 - margen, cx + w2 / 2 + margen, cy + h2 / 2 + margen)
        return (x0 - margen, y - h / 2 - margen, x0 + w + margen, y + h / 2 + margen)

    def reservar(self):
        d = self.d
        for r in d["rotulos"]:
            f = self.f_rotulo if "tam" not in r else T.fuente("Manuscrita-Regular.ttf", r["tam"])
            self.calvas.append(self.caja_texto(de_mano(self.t[r["guion"]]), f, r["en"], r["ancla"], r.get("giro", 0.0)))
        for k, n in d["notas"].items():
            if k.startswith("_"):
                continue
            self.calvas.append(self.caja_texto(self.t[n["guion"]], self.f_rotulo, n["en"], n["ancla"], n.get("giro", 0.0), ancho_m=n.get("ancho")))
        # Título, rosa, escala y sello.
        tx, ty = self.px(*d["titulo"]["en"])
        w = self.f_titulo.getlength(de_mano(self.t[d["titulo"]["guion"]]))
        self.calvas.append((tx - 10, ty - 12, tx + w + 26, ty + 140))
        rx, ry = self.px(*d["rosa"])
        self.calvas.append((rx - 62, ry - 86, rx + 62, ry + 66))
        ex, ey = self.px(*d["escala"]["en"])
        self.calvas.append((ex - 16, ey - 44, ex + d["escala"]["metros"] * self.ppm + 60, ey + 22))
        sx, sy = self.px(*SELLO_EN)
        self.calvas.append((sx - 82, sy - 82, sx + 82, sy + 82))

    def en_calva(self, x, y, margen=0.0):
        for (x0, y0, x1, y1) in self.calvas:
            if x0 - margen <= x <= x1 + margen and y0 - margen <= y <= y1 + margen:
                return True
        return False

    # ---------------------------------------------------------- relieve del monte (curvas de nivel)
    def curvas(self):
        """Curvas de nivel suaves, como calcadas del mapa del Servicio: finas, flojas y debajo de todo."""
        h = T.ruido(self.H, self.W, 520, 41, 3, 0.45) * 1.0 + T.ruido(self.H, self.W, 170, 42, 2) * 0.22
        niveles = 11.0
        f = h * niveles
        gy, gx = np.gradient(f)
        g = np.sqrt(gx * gx + gy * gy) + 1e-5
        dist = np.abs(f - np.round(f)) / g                       # distancia en px a la curva más cercana
        linea = np.clip(1.25 - dist, 0, 1)
        maestra = (np.round(f).astype(int) % 4 == 0)              # una de cada cuatro, más marcada
        linea = linea * np.where(maestra, 0.62, 0.36)
        # Trazo desigual: se pierde a ratos, como un lápiz flojo.
        linea *= 0.45 + 0.55 * T.escalon(T.ruido(self.H, self.W, 46, 43, 2), 0.25, 0.7)
        return linea.astype(np.float32)

    # ---------------------------------------------------------- arbolado
    def arbol(self, x, y, r, tipo):
        lp, rnd = self.lp, self.r
        if tipo == 0:
            # Copa de frondosa vista desde arriba: contorno a bollos.
            n = rnd.randint(5, 8)
            fase = rnd.rand() * 6.28
            pts = []
            for k in range(0, 360, 14):
                a = math.radians(k)
                rr = r * (0.80 + 0.22 * abs(math.sin(n * a / 2 + fase))) * (0.94 + rnd.rand() * 0.12)
                pts.append((x + math.cos(a) * rr, y + math.sin(a) * rr * 0.94))
            pts.append(pts[0])
            lp.borrar(pts)
            lp.trazo(pts, grosor=1.35, presion=0.74 + rnd.rand() * 0.2, temblor=0.35, paso=3.0, afinar=False)
            # Bollos de dentro.
            for _ in range(rnd.randint(1, 3)):
                a0 = rnd.rand() * 360
                lp.curva(x + (rnd.rand() - 0.5) * r * 0.5, y + (rnd.rand() - 0.5) * r * 0.5, r * (0.28 + rnd.rand() * 0.2), a0, a0 + 120 + rnd.rand() * 80,
                         grosor=1.0, presion=0.42, temblor=0.25, paso=3.0)
            # Sombra: rayitas abajo a la derecha (la luz del dibujo, de arriba a la izquierda).
            for k in range(rnd.randint(3, 5)):
                a = math.radians(20 + k * 16 + rnd.rand() * 8)
                x0, y0 = x + math.cos(a) * r * 0.45, y + math.sin(a) * r * 0.45
                x1, y1 = x + math.cos(a) * r * 0.86, y + math.sin(a) * r * 0.86
                lp.trazo([(x0, y0), (x1, y1)], grosor=1.0, presion=0.5, temblor=0.2, paso=4.0)
        else:
            # Pino visto desde arriba: estrella de puntas.
            n = rnd.randint(7, 10)
            fase = rnd.rand() * 6.28
            pts = []
            for k in range(n * 2):
                a = fase + math.pi * k / n
                rr = r * (1.0 if k % 2 == 0 else 0.52) * (0.9 + rnd.rand() * 0.2)
                pts.append((x + math.cos(a) * rr, y + math.sin(a) * rr))
            pts.append(pts[0])
            lp.borrar(pts)
            lp.trazo(pts, grosor=1.3, presion=0.76 + rnd.rand() * 0.2, temblor=0.2, paso=5.0, afinar=False)
            lp.curva(x, y, r * 0.16, 0, 360, grosor=1.2, presion=0.6, temblor=0.1, paso=2.0)
            for k in range(3):
                a = math.radians(25 + k * 20)
                lp.trazo([(x + math.cos(a) * r * 0.3, y + math.sin(a) * r * 0.3), (x + math.cos(a) * r * 0.7, y + math.sin(a) * r * 0.7)], grosor=1.0, presion=0.5, temblor=0.15)

    def arbolado(self, pista, sendero, penas):
        d, rnd = self.d, self.r
        claros = [(self.px(c[0], c[1]), c[2] * self.ppm) for c in d["claros"]]
        linea = [self.px(*p) for p in d.get("linea_collado", [])]
        # Manchas de arbolado: nadie dibuja todos los árboles de un monte; se dibujan rodales y se deja papel entre ellos.
        densidad = T.ruido(self.H, self.W, 150, 21, 2, 0.5)
        puestos, celdas, lado = [], {}, 30.0
        for _ in range(9000):
            x = self.m + 6 + rnd.rand() * (self.W - 2 * self.m - 12)
            y = self.m + 6 + rnd.rand() * (self.H - 2 * self.m - 12)
            r = 8.0 + rnd.rand() ** 1.6 * 8.5
            zona = math.sin(x * 0.006 + 1.3) + math.cos(y * 0.008 - 0.4) + (rnd.rand() - 0.5) * 1.2
            tipo = 1 if zona > -0.15 else 0
            azar_d = rnd.rand()
            cerca_camino = min(dist_polilinea(x, y, pista), dist_polilinea(x, y, sendero) + 14)
            # Junto a la pista y al sendero siempre hay árboles (son la referencia); lejos, solo en los rodales.
            if cerca_camino > 46 and densidad[int(y), int(x)] < 0.40 + azar_d * 0.16:
                continue
            if any(math.hypot(x - c[0], y - c[1]) < rad + r * 0.4 + (rnd.rand() - 0.5) * 10 for (c, rad) in claros):
                continue
            if dist_polilinea(x, y, pista) < 11 + r * 0.85 or dist_polilinea(x, y, sendero) < 5 + r * 0.8:
                continue
            if self.en_calva(x, y, r * 0.6):
                continue
            if linea and dist_polilinea(x, y, linea) < 3 + r * 0.8:      # la calle del tendido viejo
                continue
            if any(math.hypot(x - qx, y - qy) < qr + r + 3 for (qx, qy, qr) in penas):
                continue
            cx, cy = int(x // lado), int(y // lado)
            choca = False
            for ix in (cx - 1, cx, cx + 1):
                for iy in (cy - 1, cy, cy + 1):
                    for (ox, oy, orr) in celdas.get((ix, iy), ()):
                        if math.hypot(x - ox, y - oy) < (r + orr) * 0.80:
                            choca = True
                            break
                    if choca: break
                if choca: break
            if choca:
                continue
            celdas.setdefault((cx, cy), []).append((x, y, r))
            puestos.append((y, x, r, tipo))
        puestos.sort()
        for (y, x, r, tipo) in puestos:
            self.arbol(x, y, r, tipo)
        return len(puestos)

    # ---------------------------------------------------------- piezas
    def pena(self, x, y, r):
        lp, rnd = self.lp, self.r
        n = rnd.randint(5, 8)
        pts = []
        for k in range(n):
            a = 2 * math.pi * k / n + rnd.rand() * 0.5
            pts.append((x + math.cos(a) * r * (0.75 + rnd.rand() * 0.45), y + math.sin(a) * r * (0.7 + rnd.rand() * 0.4)))
        cerr = pts + [pts[0]]
        lp.borrar(cerr)
        lp.trazo(cerr, grosor=1.6, presion=0.85, temblor=0.25, paso=4.0, afinar=False)
        # Arista de dentro y sombra rayada en la cara de abajo a la derecha.
        cx, cy = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
        lp.trazo([pts[0], (cx + r * 0.1, cy - r * 0.05), pts[n // 2]], grosor=1.0, presion=0.5, temblor=0.2)
        sombra = [(cx, cy)] + [p for p in pts if (p[0] - cx) + (p[1] - cy) > -r * 0.15]
        if len(sombra) >= 3:
            sombra.sort(key=lambda p: math.atan2(p[1] - cy, p[0] - cx))
            lp.rayado(sombra, 52, separacion=3.2, grosor=1.0, presion=0.5)

    def casa(self):
        lp, d = self.lp, self.d
        cx, cy = self.px(*d["casa"])
        w, h = 12.5 * self.ppm, 7.0 * self.ppm           # el cuartel ampliado: 12,5 × 7 m, con el frente al este
        a = math.radians(d.get("casa_giro", 0))
        def p(u, v):
            return (cx + u * math.cos(a) - v * math.sin(a), cy + u * math.sin(a) + v * math.cos(a))
        esq = [p(-w / 2 - 8, -h / 2), p(w / 2 - 8, -h / 2), p(w / 2 - 8, h / 2), p(-w / 2 - 8, h / 2)]
        lp.borrar(esq)
        lp.trazo(esq + [esq[0]], grosor=2.0, presion=0.95, temblor=0.2, paso=5, afinar=False)
        lp.trazo([p(-w / 2 - 8, 0), p(w / 2 - 8, 0)], grosor=1.3, presion=0.8, temblor=0.2)          # cumbrera
        lp.rayado([p(-w / 2 - 8, 0), p(w / 2 - 8, 0), esq[2], esq[3]], math.degrees(a) + 90, separacion=3.4, grosor=1.0, presion=0.55)
        # Porche (frente al este) y chimenea.
        por = [p(w / 2 - 8, -h / 2 + 4), p(w / 2 + 1, -h / 2 + 4), p(w / 2 + 1, h / 2 - 4), p(w / 2 - 8, h / 2 - 4)]
        lp.trazo(por, grosor=1.2, presion=0.7, temblor=0.2)
        ch = p(-w * 0.18, -h * 0.22)
        lp.relleno([(ch[0] - 3, ch[1] - 3), (ch[0] + 3, ch[1] - 3), (ch[0] + 3, ch[1] + 3), (ch[0] - 3, ch[1] + 3)], 0.9)
        # Furgoneta y generador.
        fx, fy = self.px(*d["furgoneta"])
        fur = [(fx - 5, fy - 10), (fx + 5, fy - 10), (fx + 5, fy + 10), (fx - 5, fy + 10)]
        lp.borrar(fur); lp.trazo(fur + [fur[0]], grosor=1.2, presion=0.8, temblor=0.15, afinar=False)
        lp.trazo([(fx - 5, fy - 4), (fx + 5, fy - 4)], grosor=1.0, presion=0.6, temblor=0.1)
        gx, gy = self.px(*d["generador"])
        lp.relleno([(gx - 3, gy - 3), (gx + 3, gy - 3), (gx + 3, gy + 3), (gx - 3, gy + 3)], 0.75)

    def torre(self):
        lp, d = self.lp, self.d
        cx, cy = self.px(*d["torre"])
        l = 15.0
        esq = [(cx - l, cy - l), (cx + l, cy - l), (cx + l, cy + l), (cx - l, cy + l)]
        lp.borrar(esq)
        lp.trazo(esq + [esq[0]], grosor=2.0, presion=0.95, temblor=0.2, paso=5, afinar=False)
        lp.trazo([esq[0], esq[2]], grosor=1.3, presion=0.8, temblor=0.2)
        lp.trazo([esq[1], esq[3]], grosor=1.3, presion=0.8, temblor=0.2)
        for (ex, ey) in esq:                               # las cuatro zapatas
            lp.curva(ex, ey, 3.2, 0, 360, grosor=1.6, presion=0.9, temblor=0.1, paso=2)
        lp.curva(cx, cy, 5.0, 0, 360, grosor=1.3, presion=0.85, temblor=0.1, paso=2)
        # La antena: un rayito hacia arriba a la derecha.
        lp.trazo([(cx + l + 4, cy - l - 4), (cx + l + 16, cy - l - 20)], grosor=1.3, presion=0.8, temblor=0.2)
        for k in (1, 2):
            lp.curva(cx + l + 16, cy - l - 20, 5.0 * k, -70, 20, grosor=1.0, presion=0.6, temblor=0.1, paso=2)

    def caminos(self, pista, sendero):
        lp = self.lp
        izq, der = desplazada(pista, -5.5), desplazada(pista, 5.5)
        lp.borrar(izq + der[::-1])
        lp.trazo(izq, grosor=1.7, presion=0.9, temblor=0.5, paso=5, afinar=False)
        lp.trazo(der, grosor=1.7, presion=0.9, temblor=0.5, paso=5, afinar=False)
        # Rodadas: dos rayas flojas y discontinuas por dentro.
        lp.trazo(desplazada(pista, -1.8), grosor=1.0, presion=0.35, temblor=0.6, paso=5, discontinuo=(26, 30))
        lp.trazo(desplazada(pista, 1.8), grosor=1.0, presion=0.35, temblor=0.6, paso=5, discontinuo=(31, 34))
        # Sendero: una sola raya de trazos.
        lp.borrar(desplazada(sendero, -3) + desplazada(sendero, 3)[::-1])
        lp.trazo(sendero, grosor=1.8, presion=0.9, temblor=0.6, paso=4, discontinuo=(13, 8), afinar=False)

    def tendido(self):
        d, lp = self.d, self.lp
        if not d.get("postes"):
            return
        pts = [self.px(*d["casa"])] + [self.px(*p) for p in d["postes"]] + [self.px(*d["torre"])]
        pts[0] = (pts[0][0] - 28, pts[0][1])
        pts[-1] = (pts[-1][0] + 17, pts[-1][1])
        lp.trazo(pts, grosor=1.0, presion=0.6, temblor=0.15, paso=4, discontinuo=(3, 5), afinar=False)
        for (x, y) in pts[1:-1]:
            lp.curva(x, y, 3.4, 0, 360, grosor=1.3, presion=0.9, temblor=0.1, paso=2)
            lp.trazo([(x - 6, y - 5), (x + 6, y + 5)], grosor=1.2, presion=0.8, temblor=0.1)

    def linea_muerta(self):
        """La línea del Collado (hilo sendero, 9/12/2026): tendido viejo, sin servicio, FUERA del sendero. Raya fina de
        puntos de poste a poste y, en cada poste, un redondel con su travesaño. No se une ni a la casa ni a la torre."""
        d, lp = self.d, self.lp
        if not d.get("linea_collado"):
            return
        pts = [self.px(*p) for p in d["linea_collado"]]
        lp.trazo(pts, grosor=1.3, presion=0.8, temblor=0.15, paso=4, discontinuo=(6, 6), afinar=False)
        for i, (x, y) in enumerate(pts):
            (ax, ay), (bx, by) = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
            l = math.hypot(bx - ax, by - ay) or 1.0
            nx, ny = -(by - ay) / l, (bx - ax) / l                       # de través a la línea
            lp.curva(x, y, 4.2, 0, 360, grosor=1.5, presion=0.95, temblor=0.1, paso=2)
            lp.trazo([(x - nx * 10, y - ny * 10), (x + nx * 10, y + ny * 10)], grosor=1.4, presion=0.9, temblor=0.1)

    def hierba(self):
        """Matas sueltas en los claros."""
        lp, rnd = self.lp, self.r
        for c in self.d["claros"]:
            cx, cy = self.px(c[0], c[1])
            rad = c[2] * self.ppm
            for _ in range(int(rad * 0.32)):
                a, rr = rnd.rand() * 6.28, rad * math.sqrt(rnd.rand()) * 0.95
                x, y = cx + math.cos(a) * rr, cy + math.sin(a) * rr
                if self.en_calva(x, y, 4):
                    continue
                for k in (-1, 0, 1):
                    lp.trazo([(x + k * 2.2, y), (x + k * 3.6, y - 4.5 - rnd.rand() * 2)], grosor=1.0, presion=0.4, temblor=0.0, paso=3)

    def rotulos(self):
        d, lp = self.d, self.lp
        for r in d["rotulos"]:
            texto = de_mano(self.t[r["guion"]])
            f = self.f_rotulo if "tam" not in r else T.fuente("Manuscrita-Regular.ttf", r["tam"])
            x, y = self.px(*r["en"])
            capa = self.rojo if r.get("rojo") else lp
            giro = r.get("giro", 0.0)
            if abs(giro) > 0.5:
                capa.texto(x, y, texto, f, presion=0.9, angulo=giro)
            else:
                capa.texto(x, y, texto, f, presion=0.92, ancla={"izq": "lm", "der": "rm", "centro": "mm"}[r["ancla"]])
            if r.get("rojo"):
                w = f.getlength(texto)
                x0 = x if r["ancla"] == "izq" else x - w
                capa.trazo([(x0 - 2, y + 15), (x0 + w + 4, y + 13)], grosor=2.0, presion=0.9, temblor=0.5)
                capa.trazo([(x0 + 6, y + 19), (x0 + w - 3, y + 18)], grosor=1.6, presion=0.7, temblor=0.5)
            if "flecha" in r:
                fx, fy = self.px(*r["flecha"])
                w = f.getlength(texto)
                # Sale del canto del rótulo más cercano al sitio.
                x0 = x if r["ancla"] == "izq" else x - w if r["ancla"] == "der" else x - w / 2
                ox = min(max(fx, x0 + 8), x0 + w - 8)
                oy = y - 15 if fy < y else y + 15
                lp.trazo([(ox, oy), ((ox + fx) / 2 + 3, (oy + fy) / 2), (fx, fy)], grosor=1.5, presion=0.95, temblor=0.4, afinar=False)
                a = math.atan2(fy - oy, fx - ox)
                for s in (-0.45, 0.45):
                    lp.trazo([(fx, fy), (fx - math.cos(a + s) * 9, fy - math.sin(a + s) * 9)], grosor=1.2, presion=0.8, temblor=0.0, paso=3)

    def titulo(self):
        d, lp = self.d, self.lp
        x, y = self.px(*d["titulo"]["en"])
        t = de_mano(self.t[d["titulo"]["guion"]])
        lp.texto(x, y + 30, t, self.f_titulo, presion=1.0, ancla="lm")
        w = self.f_titulo.getlength(t)
        lp.trazo([(x - 4, y + 66), (x + w * 0.55, y + 62), (x + w + 14, y + 68)], grosor=2.2, presion=0.9, temblor=0.9)
        lp.trazo([(x + 14, y + 73), (x + w * 0.8, y + 72)], grosor=1.4, presion=0.6, temblor=0.7)
        lp.texto(x + 6, y + 104, de_mano(self.t[d["titulo"]["sub"]]), self.f_sub, presion=0.85, ancla="lm")

    def rosa(self):
        lp = self.lp
        cx, cy = self.px(*self.d["rosa"])
        R, r = 46.0, 9.0
        for k in range(4):
            a = math.radians(k * 90 - 90)
            p0 = (cx + math.cos(a) * (R if k == 0 else R * 0.72), cy + math.sin(a) * (R if k == 0 else R * 0.72))
            pl = (cx + math.cos(a - math.pi / 2) * r, cy + math.sin(a - math.pi / 2) * r)
            pr = (cx + math.cos(a + math.pi / 2) * r, cy + math.sin(a + math.pi / 2) * r)
            lp.trazo([pl, p0, pr], grosor=1.4, presion=0.9, temblor=0.2, paso=5, afinar=False)
            lp.trazo([(cx, cy), p0], grosor=1.0, presion=0.6, temblor=0.15)
            lp.rayado([(cx, cy), p0, pr], math.degrees(a) + 35, separacion=2.6, grosor=1.0, presion=0.6 if k == 0 else 0.45)
        for k in range(4):
            a = math.radians(k * 90 - 45)
            lp.trazo([(cx + math.cos(a) * 10, cy + math.sin(a) * 10), (cx + math.cos(a) * 24, cy + math.sin(a) * 24)], grosor=1.1, presion=0.7, temblor=0.15)
        lp.curva(cx, cy, 30, 0, 360, grosor=1.0, presion=0.45, temblor=0.3, paso=3)
        lp.texto(cx, cy - R - 20, self.t.get("Rumbos0", "N"), T.fuente("Manuscrita-Regular.ttf", 46), presion=1.0, ancla="mm")

    def escala(self):
        lp, d = self.lp, self.d
        x, y = self.px(*d["escala"]["en"])
        metros = d["escala"]["metros"]
        l = metros * self.ppm
        lp.trazo([(x, y), (x + l, y)], grosor=1.6, presion=0.95, temblor=0.25, paso=6, afinar=False)
        lp.trazo([(x, y + 6), (x + l, y + 6)], grosor=1.2, presion=0.8, temblor=0.25, paso=6, afinar=False)
        for k in range(5):
            xx = x + l * k / 4
            lp.trazo([(xx, y - 6), (xx, y + 7)], grosor=1.4, presion=0.9, temblor=0.1, paso=3)
        for k in (0, 2):
            lp.rayado([(x + l * k / 4, y), (x + l * (k + 1) / 4, y), (x + l * (k + 1) / 4, y + 6), (x + l * k / 4, y + 6)], 60, separacion=2.2, grosor=1.0, presion=0.75)
        lp.texto(x, y - 22, "0", self.f_num, presion=0.9, ancla="mm")
        lp.texto(x + l / 2, y - 22, str(metros // 2), self.f_num, presion=0.9, ancla="mm")
        lp.texto(x + l + 2, y - 22, "%d m" % metros, self.f_num, presion=0.9, ancla="mm")


SELLO_EN = (-106, -66)


def sello(W, H, cx, cy, lineas, semilla):
    """Sello de caucho en tinta violeta, gastado: dos aros, el texto en corona y el número en el centro. Devuelve 0..1."""
    S = 3
    im = Image.new("L", (W * S, H * S), 0)
    d = ImageDraw.Draw(im)
    R = 72 * S
    cx, cy = cx * S, cy * S
    for (rr, g) in ((R, 4 * S), (R - 7 * S, 1 * S + 1), (R * 0.52, 1 * S + 1)):
        d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], outline=255, width=int(g))
    f = T.fuente("SpecialElite-Regular.ttf", 14 * S)
    def corona(texto, radio, a0, sentido):
        ancho = sum(f.getlength(c) for c in texto) + 2 * S * (len(texto) - 1)
        ang = a0 - sentido * (ancho / radio) / 2
        for c in texto:
            w = f.getlength(c)
            a = ang + sentido * (w / radio) / 2
            g = Image.new("L", (int(w + 12 * S), int(26 * S)), 0)
            ImageDraw.Draw(g).text((g.width / 2, g.height / 2), c, font=f, fill=255, anchor="mm")
            giro = -math.degrees(a) - 90 if sentido > 0 else -math.degrees(a) + 90
            g = g.rotate(giro, expand=True, resample=Image.BICUBIC)
            x, y = cx + math.cos(a) * radio, cy + math.sin(a) * radio
            im.paste(255, (int(x - g.width / 2), int(y - g.height / 2)), g)
            ang += sentido * (w + 2 * S) / radio
    corona(lineas[0], R - 20 * S, -math.pi / 2, 1)
    corona(lineas[2], R - 19 * S, math.pi / 2, -1)
    d = ImageDraw.Draw(im)
    fg = T.fuente("SpecialElite-Regular.ttf", 13 * S)
    partes = lineas[1].split(" ")
    d.text((cx, cy - 8 * S), partes[0], font=fg, fill=255, anchor="mm")
    d.text((cx, cy + 9 * S), " ".join(partes[1:]), font=T.fuente("SpecialElite-Regular.ttf", 19 * S), fill=255, anchor="mm")
    for a in (0, math.pi):
        x, y = cx + math.cos(a) * (R - 20 * S), cy + math.sin(a) * (R - 20 * S)
        d.ellipse([x - 3 * S, y - 3 * S, x + 3 * S, y + 3 * S], fill=255)
    im = im.rotate(-13, center=(cx, cy), resample=Image.BICUBIC).resize((W, H), Image.LANCZOS)
    a = np.asarray(im, dtype=np.float32) / 255.0
    # Tinta desigual: el tampón apretó más de un lado y el caucho está comido.
    gasto = T.escalon(T.ruido(H, W, 26, semilla, 3), 0.16, 0.46) * (0.55 + 0.45 * T.ruido(H, W, 150, semilla + 1, 1))
    return np.clip(T.suave(a, 0.7) * gasto * 1.25, 0, 1)


def pliegues(H, W, columnas=4, filas=2):
    """Altura de una hoja que estuvo doblada: tejadillos alternos en cada doblez y algo de alabeo."""
    X, Y = T.rejilla(H, W)
    h = np.zeros((H, W), np.float32)
    desgaste = np.zeros((H, W), np.float32)
    signo = 1.0
    for k in range(1, columnas):
        x = W * k / columnas + (T.ruido(H, 1, 300, 60 + k, 1)[:, 0:1] - 0.5) * 3.0
        dd = np.abs(X - x)
        h += signo * np.clip(1 - dd / 70.0, 0, 1) ** 1.5 * 5.5
        desgaste = np.maximum(desgaste, np.clip(1 - dd / 2.6, 0, 1))
        signo = -signo
    for k in range(1, filas):
        y = H * k / filas + (T.ruido(1, W, 300, 70 + k, 1)[0:1, :] - 0.5) * 3.0
        dd = np.abs(Y - y)
        h += -np.clip(1 - dd / 70.0, 0, 1) ** 1.5 * 5.0
        desgaste = np.maximum(desgaste, np.clip(1 - dd / 2.6, 0, 1))
    h += (T.ruido(H, W, 420, 77, 2) - 0.5) * 9.0                       # alabeo de la hoja
    return h, desgaste


def marca(nombre, tam, dibuja, semilla, color=(0.62, 0.16, 0.12)):
    """Una marca suelta a lápiz rojo sobre transparente."""
    lp = T.Lapiz(tam, tam, semilla)
    dibuja(lp, tam)
    g = lp.cobertura(T.grano(tam, tam, semilla + 3, 0.6), mordida=0.5)
    rgba = np.zeros((tam, tam, 4), np.float32)
    rgba[..., :3] = np.array(color, np.float32)[None, None, :]
    rgba[..., 3] = np.clip(g * 1.1, 0, 1)
    T.guardar(rgba, nombre, previa_sobre=(214, 200, 166))


def main():
    datos = json.load(open(os.path.join(T.AQUI, "datos", "monte.json"), encoding="utf-8"))
    textos = constantes(GUION)
    m = re.search(r'Rumbos\s*=\s*\{\s*"([^"]+)"', open(GUION, encoding="utf-8").read())
    textos["Rumbos0"] = m.group(1) if m else "N"
    mp = Mapa(datos, textos)
    W, H = mp.W, mp.H
    print("Mapa del monte: hoja de %d x %d px1080, %.1f px por metro" % (W, H, mp.ppm))

    pista = chaikin([mp.px(*p) for p in datos["pista"]], 3)
    sendero = chaikin([mp.px(*p) for p in datos["sendero"]], 3)
    # Peñas: bloques en corona alrededor del claro de la torre, dejando libre el lado por donde llega el sendero.
    pe = datos["penas"]
    rp = T.azar(1987)
    cxp, cyp = mp.px(*pe["centro"])
    penas = []
    for k in range(pe["cuantas"]):
        a = math.radians(pe["desde"] + k * (pe["hasta"] - pe["desde"]) / (pe["cuantas"] - 1))
        rr = (pe["radio"][0] + rp.rand() * (pe["radio"][1] - pe["radio"][0])) * mp.ppm
        penas.append((cxp + math.cos(a) * rr, cyp - math.sin(a) * rr, (1.7 + rp.rand() * 1.5) * mp.ppm))

    mp.reservar()
    penas = [q for q in penas if not mp.en_calva(q[0], q[1], q[2])]        # ninguna peña debajo de un rótulo o de una nota
    n = mp.arbolado(pista, sendero, penas)
    print("  %d árboles" % n)
    mp.hierba()
    mp.caminos(pista, sendero)
    mp.tendido()
    mp.linea_muerta()
    for (x, y, r) in penas:
        mp.pena(x, y, r)
    mp.casa()
    mp.torre()
    mp.rotulos()
    mp.titulo()
    mp.rosa()
    mp.escala()
    # Marco del plano: un filete a lápiz con regla, que se pasa en las esquinas.
    q = mp.m - 14
    for (a, b) in (((q - 9, q), (W - q + 9, q)), ((W - q, q - 9), (W - q, H - q + 9)), ((W - q + 9, H - q), (q - 9, H - q)), ((q, H - q + 9), (q, q - 9))):
        mp.lp.trazo([a, b], grosor=1.5, presion=0.8, temblor=0.12, paso=12, afinar=False)

    # ---- Papel
    albedo, alt = T.papel(H, W, 1987, base=(0.87, 0.82, 0.68), envejecido=0.75, manchas=0.6, tono_canto=0.5)
    tooth = T.grano(H, W, 5, 0.55)
    hp, desgaste = pliegues(H, W)

    # ---- Curvas de nivel (debajo), fuera de claros, caminos y rótulos
    curvas = mp.curvas()
    tapa = np.zeros((H, W), np.float32)
    im = Image.new("L", (W, H), 0)
    dd = ImageDraw.Draw(im)
    for (x0, y0, x1, y1) in mp.calvas:
        dd.rectangle([x0, y0, x1, y1], fill=255)
    for c in datos["claros"]:
        cx, cy = mp.px(c[0], c[1]); rad = c[2] * mp.ppm * 0.8
        dd.ellipse([cx - rad, cy - rad, cx + rad, cy + rad], fill=255)
    dd.line(pista, fill=255, width=16)
    tapa = T.suave(np.asarray(im, dtype=np.float32) / 255.0, 5.0)
    X, Y = T.rejilla(H, W)
    dentro = T.mascara(T.d_rect(X, Y, mp.m - 14, mp.m - 14, W - mp.m + 14, H - mp.m + 14), 2.0)
    curvas = curvas * (1 - tapa) * dentro

    graf = mp.lp.cobertura(tooth, mordida=0.5, difuminado=0.10)
    # Las curvas no pisan lo dibujado encima: donde hay copa de árbol se pierden casi del todo.
    ocupado = T.suave((graf > 0.25).astype(np.float32), 5.0)
    graf = np.maximum(graf, curvas * (1 - 0.8 * np.clip(ocupado * 2.2, 0, 1)) * (0.6 + 0.4 * tooth))
    # En los dobleces el grafito se ha ido con el roce.
    graf = graf * (1 - 0.65 * desgaste)
    rojo = mp.rojo.cobertura(tooth, mordida=0.45) * (1 - 0.5 * desgaste)
    sx, sy = mp.px(*SELLO_EN)
    tinta = sello(W, H, sx, sy, datos["sello"], 31)

    col = albedo
    col = col * (1 - 0.5 * tinta[..., None]) + np.array([0.30, 0.22, 0.42], np.float32)[None, None, :] * 0.5 * tinta[..., None]
    col = T.revelar(col, graf, color=(0.19, 0.18, 0.18), fuerza=0.93)
    col = T.revelar(col, rojo, color=(0.60, 0.14, 0.10), fuerza=0.9)
    # Dobleces: la fibra rota se ve más clara y, justo al lado, una raya sucia.
    col = col + desgaste[..., None] * 0.10
    col = col * (1 - 0.10 * T.suave(desgaste, 2.5)[..., None])

    # ---- Luz de flexo sobre la hoja doblada
    altura = alt * 0.8 + hp
    col = T.relieve(col, altura, fuerza=0.55, ambiente=0.40, difusa=0.80)
    # La luz cae: más viva arriba a la izquierda, se apaga hacia abajo a la derecha.
    caida = 1.06 - 0.26 * np.clip(((X / W) * 0.55 + (Y / H) * 0.45), 0, 1) ** 1.3
    col = np.clip(col * caida[..., None], 0, 1)

    # ---- Canto, sombra y salida
    cob = T.canto_gastado(H, W, 1987, margen=12, mordida=4.0, esquinas=10.0)
    # Un pellizco roto en el cruce central de los dobleces, de tanto abrirla y cerrarla.
    dref = T.d_segmento(X, Y, W / 2 - 1, H / 2 - 4, W / 2 + 1, H / 2 + 3) - 1.2 + (T.ruido(H, W, 5, 91, 2) - 0.5) * 3
    cob = cob * (1 - T.mascara(dref, 1.2))
    lienzo_h, lienzo_w = H + 44, W + 44
    color = np.zeros((lienzo_h, lienzo_w, 3), np.float32)
    cobertura = np.zeros((lienzo_h, lienzo_w), np.float32)
    color[12:12 + H, 14:14 + W] = col
    cobertura[12:12 + H, 14:14 + W] = cob
    sombra = T.sombra_caida(cobertura, 9, 11, 9.0, 0.62)
    rgba = T.componer(color, cobertura, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.014)
    T.guardar(rgba, "mapa_monte")

    # ---- Datos para el juego
    v = datos["ventana"]
    anclas = {"izq": 0, "centro": 1, "der": 2}
    notas = []
    for k, nn in datos["notas"].items():
        if k.startswith("_"):
            continue
        x, y = mp.px(*nn["en"])
        notas.append({"id": k, "x": round(x + 14, 1), "y": round(y + 12, 1), "ancla": anclas[nn["ancla"]], "giro": nn.get("giro", 0.0),
                      "ancho": round(nn.get("ancho", 0) * mp.ppm, 1)})
    salida = {"ancho": lienzo_w, "alto": lienzo_h, "origenX": 14 + mp.m, "origenY": 12 + mp.m, "pxPorMetro": mp.ppm,
              "x0": v["x0"], "z1": v["z1"], "x1": v["x1"], "z0": v["z0"], "letra": 36, "notas": notas}
    ruta = os.path.join(T.DESTINO, "mapa_monte_datos.json")
    json.dump(salida, open(ruta, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("  " + os.path.relpath(ruta, T.P))

    # ---- Marcas a lápiz rojo que el juego pone encima
    def yo(lp, t):
        c = t / 2
        # Punta de flecha hacia arriba (el rumbo lo da el juego girándola) con un circulito detrás.
        lp.trazo([(c - 13, c + 16), (c, c - 22), (c + 13, c + 16)], grosor=2.6, presion=1.0, temblor=0.3, paso=4, afinar=False)
        lp.trazo([(c - 13, c + 16), (c, c + 7), (c + 13, c + 16)], grosor=2.2, presion=0.95, temblor=0.3, paso=4, afinar=False)
        lp.rayado([(c - 12, c + 15), (c, c - 20), (c, c + 7)], 70, separacion=3.0, grosor=1.4, presion=0.85)
    marca("mapa_marca_yo", 64, yo, 11)

    def objetivo(lp, t):
        c = t / 2
        lp.curva(c, c, 34, -100, 290, grosor=2.6, presion=1.0, temblor=0.9, paso=4, afinar=True)
        lp.curva(c + 1, c - 1, 30, 40, 330, grosor=1.8, presion=0.7, temblor=0.9, paso=4)
    marca("mapa_marca_objetivo", 96, objetivo, 12)

    def tachado(lp, t):
        lp.trazo([(10, 14), (t - 12, t - 10)], grosor=3.0, presion=1.0, temblor=0.8, paso=5)
        lp.trazo([(t - 10, 12), (12, t - 14)], grosor=3.0, presion=1.0, temblor=0.8, paso=5)
    marca("mapa_marca_tachado", 72, tachado, 13)
    print("Hecho.")


if __name__ == "__main__":
    main()
