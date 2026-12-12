# La libreta abierta del diario y las hojas sueltas (THE FOG, hilo interfaces 2).
#   python tools/laminas/papeles.py
# Referencia: guía de interfaces de Josemi, página 13 (diario = cuaderno abierto con letra a mano) y página 8 (la nota en
# la mano). Todo en «px1080». Las medidas de la libreta son las de LibretaFog.cs a 1080p (e = 4): tapa de 1464 × 864,
# hojas de 704 × 824 con 16 de lomo y 20 de vuelta de tapa. Si cambian allí, cambiar aquí LIBRO.
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import taller as T

MARGEN = 48                       # aire alrededor de cada lámina para su sombra (lo conoce LaminasFog por el nombre)
LIBRO = dict(ancho=1464, alto=864, vuelta=20, hoja_w=704, hoja_h=824, lomo=16)


def cuadricula(alto, ancho, paso, semilla, grosor=1.0):
    """Cuadrícula impresa de libreta: rayas finas, algo desiguales de tinta. 0..1."""
    X, Y = T.rejilla(alto, ancho)
    fx = np.abs(((X + paso * 0.5) % paso) - paso * 0.5)
    fy = np.abs(((Y + paso * 0.5) % paso) - paso * 0.5)
    raya = np.clip(grosor - np.minimum(fx, fy), 0, 1)
    tinta = 0.55 + 0.45 * T.ruido(alto, ancho, 70, semilla, 2)
    return (raya * tinta).astype(np.float32)


def hule(alto, ancho, semilla):
    """Tapa de hule negro: grano de piel prensada, rozaduras claras en cantos y esquinas."""
    celda = T.ruido(alto, ancho, 3, semilla, 2)
    poro = T.grano(alto, ancho, semilla + 1, 0.9)
    nube = T.ruido(alto, ancho, 180, semilla + 2, 3)
    altura = (celda - 0.5) * 1.3 + (poro - 0.5) * 0.9
    base = np.array([0.075, 0.072, 0.068], np.float32)
    col = base[None, None, :] * (0.8 + 0.5 * nube[..., None]) * (0.85 + 0.3 * celda[..., None])
    return col, altura.astype(np.float32)


def libreta():
    L = LIBRO
    W, H = L["ancho"] + 2 * MARGEN, L["alto"] + 2 * MARGEN + 40          # 40 de más abajo: la goma que cuelga
    X, Y = T.rejilla(H, W)
    x0, y0 = MARGEN, MARGEN
    x1, y1 = x0 + L["ancho"], y0 + L["alto"]

    # ---- Tapa
    col_t, alt_t = hule(H, W, 3)
    d_tapa = T.d_rect(X, Y, x0, y0, x1, y1, 16)
    cob_tapa = T.mascara(d_tapa, 1.2)
    # Canto de la tapa: sube en redondo; rozado claro (el hule deja ver la tela) en el canto y las esquinas.
    canto = np.clip(-d_tapa / 9.0, 0, 1)
    alt_t = alt_t + np.sqrt(canto) * 9.0
    roce = np.clip(1 - (-d_tapa) / 7.0, 0, 1) * T.escalon(T.ruido(H, W, 30, 8, 3), 0.42, 0.7)
    for (cx, cy) in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
        roce = np.maximum(roce, np.clip(1 - np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) / 46.0, 0, 1) * T.escalon(T.ruido(H, W, 12, 9, 2), 0.3, 0.6))
    col_t = col_t * (1 - roce[..., None]) + np.array([0.34, 0.31, 0.26], np.float32)[None, None, :] * roce[..., None]
    col_tapa = T.relieve(col_t, alt_t, fuerza=0.8, ambiente=0.5, difusa=0.75, especular=0.22, brillo=18.0)

    # ---- Hojas: dos bloques que suben desde el canto y caen hacia el lomo.
    hx0, hy0 = x0 + L["vuelta"], y0 + L["vuelta"]
    hw, hh, lomo = L["hoja_w"], L["hoja_h"], L["lomo"]
    centro = hx0 + hw + lomo * 0.5
    cob_h = np.zeros((H, W), np.float32)
    col_h = np.zeros((H, W, 3), np.float32)
    alt_h = np.zeros((H, W), np.float32)
    for lado in (0, 1):
        px0 = hx0 if lado == 0 else hx0 + hw + lomo
        # Las hojas de debajo asoman por fuera (2 px cada una, 6 capas) y por abajo.
        alb, alt = T.papel(H, W, 40 + lado, base=(0.90, 0.86, 0.74), envejecido=0.55, manchas=0.35, tono_canto=0.0)
        cq = cuadricula(H, W, 24.0, 50 + lado, 0.9)
        # La cuadrícula arranca en la esquina de la hoja.
        cq = np.roll(np.roll(cq, int(px0 % 24), axis=1), int(hy0 % 24), axis=0)
        alb = alb * (1 - cq[..., None] * np.array([0.40, 0.30, 0.20], np.float32)[None, None, :])
        d = T.d_rect(X, Y, px0, hy0, px0 + hw, hy0 + hh, 5)
        m = T.mascara(d + (T.ruido(H, W, 40, 60 + lado, 2) - 0.5) * 1.5, 1.0)
        # Curva de la hoja: plana y, en los últimos 90 px, se hunde hacia el lomo.
        al_lomo = (px0 + hw - X) if lado == 0 else (X - px0)
        caida = np.clip(1 - al_lomo / 110.0, 0, 1) ** 2
        fuera = (X - px0) if lado == 0 else (px0 + hw - X)
        sube = np.clip(fuera / 14.0, 0, 1)
        a = alt * 0.7 - caida * 22.0 + sube * 3.0 + (T.ruido(H, W, 300, 70 + lado, 2) - 0.5) * 5.0
        # Sombra del lomo sobre el papel y tono más sucio hacia el canto de fuera (dedos).
        alb = alb * (1 - 0.42 * caida[..., None] ** 1.2)
        dedos = np.clip(1 - fuera / 60.0, 0, 1) * (0.5 + 0.5 * T.ruido(H, W, 90, 80 + lado, 2))
        alb = alb * (1 - dedos[..., None] * np.array([0.10, 0.14, 0.20], np.float32)[None, None, :])
        col_h = col_h * (1 - m[..., None]) + alb * m[..., None]
        alt_h = alt_h * (1 - m) + a * m
        cob_h = np.maximum(cob_h, m)
    col_hojas = T.relieve(col_h, alt_h, fuerza=0.7, ambiente=0.42, difusa=0.80)

    # ---- Canto del bloque de hojas (las de debajo): rayas finas alrededor de las hojas, sobre la tapa.
    d_bloque = T.d_rect(X, Y, hx0 - 7, hy0 - 3, hx0 + 2 * hw + lomo + 7, hy0 + hh + 8, 5)
    bloque = T.mascara(d_bloque, 1.0) * (1 - cob_h)
    rayas = 0.72 + 0.28 * np.sin((X + Y * 0.0) * 2.4) * np.where(np.abs(Y - (hy0 + hh)) < 12, 0, 1) + 0.0
    rayas_h = 0.72 + 0.28 * np.sin(Y * 2.4)
    en_bajo = (Y > hy0 + hh - 1).astype(np.float32)
    tono_bloque = np.where(en_bajo > 0, rayas_h, rayas)
    col_bloque = np.array([0.66, 0.61, 0.50], np.float32)[None, None, :] * tono_bloque[..., None] * (0.8 + 0.2 * T.ruido(H, W, 50, 85, 2)[..., None])

    # ---- Lomo: canal oscuro con el cosido.
    d_lomo = np.abs(X - centro) - lomo * 0.5
    m_lomo = T.mascara(d_lomo, 1.5) * ((Y > hy0 - 2) & (Y < hy0 + hh + 6))
    hondo = np.array([0.10, 0.085, 0.07], np.float32)
    col = col_tapa.copy()
    col = col * (1 - bloque[..., None]) + col_bloque * bloque[..., None]
    col = col * (1 - cob_h[..., None]) + col_hojas * cob_h[..., None]
    col = col * (1 - m_lomo[..., None] * 0.92) + hondo[None, None, :] * m_lomo[..., None] * 0.92
    # Puntadas de hilo crudo.
    for yy in range(int(hy0 + 46), int(hy0 + hh - 30), 58):
        dd = T.d_rect(X, Y, centro - 3.2, yy, centro + 3.2, yy + 13, 2.5)
        mm = T.mascara(dd, 1.0)
        col = col * (1 - mm[..., None]) + np.array([0.60, 0.55, 0.44], np.float32)[None, None, :] * mm[..., None] * (0.75 + 0.25 * np.clip((yy + 6 - Y) / 6.0 + 0.5, 0, 1))[..., None]
    # Sombra de contacto de las hojas sobre la tapa.
    sombra_h = T.sombra_caida(np.maximum(cob_h, bloque), 3, 4, 3.5, 0.6) * (1 - np.maximum(cob_h, bloque))
    col = col * (1 - sombra_h[..., None] * cob_tapa[..., None])

    # ---- Cinta marcapáginas roja, saliendo por abajo en el centro.
    cx = centro - 250
    onda = np.sin((Y - y1) * 0.05) * 2.5
    d_c = np.maximum(np.abs(X - cx - onda) - 5.5, np.maximum(hy0 + hh - 30 - Y, Y - (y1 + 14)))
    # Corte en pico al final.
    d_c = np.maximum(d_c, (Y - (y1 + 14)) + np.abs(X - cx - onda) * -1.0 + 5.5)
    m_c = T.mascara(d_c, 1.0)
    tejido = 0.82 + 0.18 * np.sin(Y * 1.9) * np.sin(X * 1.9)
    col_c = np.array([0.42, 0.10, 0.08], np.float32)[None, None, :] * tejido[..., None] * (0.75 + 0.5 * np.clip(1 - np.abs(X - cx - onda + 2) / 5.0, 0, 1))[..., None]

    # ---- Goma elástica: cuelga por fuera, a la derecha (la libreta está abierta y la goma suelta).
    gx = x1 - 12
    onda_g = np.sin((Y - y0) * 0.011 + 0.6) * 5.0
    d_g = np.maximum(np.abs(X - gx - onda_g) - 6.0, np.maximum(y0 + 22 - Y, Y - (y1 + 34)))
    m_g = T.mascara(d_g, 1.0)
    tej_g = 0.80 + 0.20 * np.sin(Y * 2.2)
    col_g = np.array([0.11, 0.105, 0.10], np.float32)[None, None, :] * tej_g[..., None] * (0.7 + 0.9 * np.clip(1 - np.abs(X - gx - onda_g + 2.5) / 4.0, 0, 1))[..., None]

    cobertura = np.maximum(cob_tapa, np.maximum(m_c, m_g))
    sombra_goma = T.sombra_caida(m_g, 4, 5, 3.0, 0.55)
    col = col * (1 - sombra_goma[..., None] * (1 - m_g[..., None]))
    col = col * (1 - m_g[..., None]) + col_g * m_g[..., None]
    col = col * (1 - m_c[..., None]) + col_c * m_c[..., None]

    # Luz del flexo: cae de arriba a la izquierda.
    caida_luz = 1.10 - 0.34 * np.clip((X - x0) / L["ancho"] * 0.7 + (Y - y0) / L["alto"] * 0.3, 0, 1) ** 1.2
    col = np.clip(col * caida_luz[..., None], 0, 1)

    sombra = T.sombra_caida(cobertura, 12, 15, 13.0, 0.70)
    rgba = T.componer(col, cobertura, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.012)
    T.guardar(rgba, "libreta_abierta")


def hoja(nombre, lado_w, lado_h, semilla, base, envejecido, manchas, canto, mordida=3.0, extra=None, satinado=0.0, pliegue=False):
    """Una hoja suelta con su sombra. Se dibuja a 9 cortes (LaminasFog.Hoja): el centro tiene que aguantar estirarse."""
    W, H = lado_w + 2 * MARGEN, lado_h + 2 * MARGEN
    alb, alt = T.papel(lado_h, lado_w, semilla, base=base, envejecido=envejecido, manchas=manchas, tono_canto=canto)
    X, Y = T.rejilla(lado_h, lado_w)
    if extra is not None:
        alb, alt = extra(alb, alt, X, Y)
    if pliegue:
        # Doblada en tres, como una carta: dos dobleces horizontales.
        for k, s in ((1, 1.0), (2, -1.0)):
            dd = np.abs(Y - lado_h * k / 3.0 + (T.ruido(1, lado_w, 200, semilla + 30 + k, 1) - 0.5) * 3.0)
            alt = alt + s * np.clip(1 - dd / 34.0, 0, 1) ** 1.5 * 2.6
            raya = np.clip(1 - dd / 2.2, 0, 1)
            alb = np.clip(alb + raya[..., None] * 0.07, 0, 1)
    alt = alt * 0.8 + (T.ruido(lado_h, lado_w, 360, semilla + 40, 2) - 0.5) * 8.0
    col = T.relieve(alb, alt, fuerza=0.6, ambiente=0.42, difusa=0.80, especular=satinado, brillo=10.0)
    caida = 1.07 - 0.22 * np.clip(X / lado_w * 0.6 + Y / lado_h * 0.4, 0, 1) ** 1.3
    col = np.clip(col * caida[..., None], 0, 1)
    cob = T.canto_gastado(lado_h, lado_w, semilla, margen=3, mordida=mordida, esquinas=7.0)
    color = np.zeros((H, W, 3), np.float32)
    cobertura = np.zeros((H, W), np.float32)
    color[MARGEN:MARGEN + lado_h, MARGEN:MARGEN + lado_w] = col
    cobertura[MARGEN:MARGEN + lado_h, MARGEN:MARGEN + lado_w] = cob
    sombra = T.sombra_caida(cobertura, 8, 10, 9.0, 0.62)
    rgba = T.componer(color, cobertura, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.012, semilla=semilla)
    T.guardar(rgba, nombre)


def main():
    print("Libreta y papeles")
    libreta()
    # Hueso: la cuartilla de oficina amarilleada (cartas, partes, notas a máquina). Doblada en tres.
    hoja("papel_hueso", 920, 800, 11, (0.88, 0.83, 0.70), 0.7, 0.5, 0.45, pliegue=True)
    # Cuartilla: papel barato de bloc, más gris (la tira de la misión, avisos).
    hoja("papel_cuartilla", 640, 360, 12, (0.83, 0.80, 0.70), 0.5, 0.25, 0.35, mordida=2.5)
    # Membrete: papel oficial, más blanco y liso.
    hoja("papel_membrete", 920, 800, 13, (0.90, 0.88, 0.80), 0.4, 0.3, 0.30, pliegue=True)
    # Cebolla: copia de calco, fina, azulada y arrugada.
    def arrugas(alb, alt, X, Y):
        a = (T.ruido(alb.shape[0], alb.shape[1], 46, 21, 3) - 0.5)
        alt = alt + np.abs(a) * -7.0
        return alb, alt
    hoja("papel_cebolla", 920, 800, 14, (0.84, 0.86, 0.84), 0.35, 0.2, 0.25, extra=arrugas, satinado=0.06)
    # Cartulina: ficha gruesa, color manila.
    hoja("papel_cartulina", 640, 440, 15, (0.80, 0.69, 0.50), 0.5, 0.4, 0.40, mordida=1.5)
    print("Hecho.")


if __name__ == "__main__":
    main()
