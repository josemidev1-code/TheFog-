# Piezas pequeñas: reloj, brújula, teclas, y la hoja arrancada y el billete del diario (THE FOG, hilo interfaces 2).
#   python tools/laminas/hud.py
# Referencia: guía de interfaces de Josemi, página 6 (reloj digital ámbar), página 16 (reloj y brújula arriba) y página 5
# (la tecla en su recuadro). El HUD sigue siendo poca cosa —en un juego de miedo estorba lo que brilla—: cristal oscuro,
# canto de metal gastado y nada más. Los dígitos del reloj son una tira dibujada aquí (no hace falta ninguna fuente).
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import taller as T
from aparatos import sube, plastico, tornillo, componer_sobre

MARGEN = 24                                 # aire para la sombra en las piezas pequeñas

# ---------------------------------------------------------------- Dígitos de siete segmentos
#        a
#      f   b
#        g
#      e   c
#        d
SEGMENTOS = {"0": "abcdef", "1": "bc", "2": "abged", "3": "abgcd", "4": "fgbc", "5": "afgcd", "6": "afgedc", "7": "abc",
             "8": "abcdefg", "9": "abfgcd"}
CELDA_W, CELDA_H = 44, 72


def segmentos(d, x, y, w, h, g, cuales, fill, S):
    """Dibuja los segmentos dados de un dígito de w × h con trazo g, inclinado 6 grados, a escala S."""
    incl = math.tan(math.radians(6))
    def p(u, v):
        return ((x + u + (h / 2 - v) * incl) * S, (y + v) * S)
    q = g * 0.5
    hueco = 1.2
    def horizontal(v):
        return [p(q + hueco, v), p(g + hueco, v - q), p(w - g - hueco, v - q), p(w - q - hueco, v), p(w - g - hueco, v + q), p(g + hueco, v + q)]
    def vertical(u, v0, v1):
        return [p(u, v0 + q + hueco), p(u + q, v0 + g + hueco), p(u + q, v1 - g - hueco), p(u, v1 - q - hueco), p(u - q, v1 - g - hueco), p(u - q, v0 + g + hueco)]
    formas = {"a": horizontal(q), "g": horizontal(h / 2), "d": horizontal(h - q),
              "f": vertical(q, q, h / 2), "b": vertical(w - q, q, h / 2), "e": vertical(q, h / 2, h - q), "c": vertical(w - q, h / 2, h - q)}
    for c in cuales:
        d.polygon(formas[c], fill=fill)


def digitos():
    """Tira de 12 celdas: 0–9, los dos puntos y el «8» fantasma (todos los segmentos, apagados). Blanco: lo tiñe el juego."""
    S = 4
    n = 12
    im = Image.new("L", (CELDA_W * n * S, CELDA_H * S), 0)
    d = ImageDraw.Draw(im)
    w, h, g = 28, 54, 6.5
    ox, oy = (CELDA_W - w) / 2 - 1, (CELDA_H - h) / 2
    for i in range(10):
        segmentos(d, i * CELDA_W + ox, oy, w, h, g, SEGMENTOS[str(i)], 255, S)
    # Dos puntos.
    for v in (0.34, 0.66):
        cx, cy = 10 * CELDA_W + CELDA_W / 2 + (0.5 - v) * h * math.tan(math.radians(6)), oy + h * v
        d.rectangle([(cx - 3.3) * S, (cy - 3.3) * S, (cx + 3.3) * S, (cy + 3.3) * S], fill=255)
    segmentos(d, 11 * CELDA_W + ox, oy, w, h, g, "abcdefg", 255, S)
    a = np.asarray(im.resize((CELDA_W * n, CELDA_H), Image.LANCZOS), dtype=np.float32) / 255.0
    # Resplandor del filamento: un halo corto alrededor de cada segmento encendido.
    halo = T.suave(a, 3.2) * 0.55
    # El halo no se sale de su celda (si no, al recortar un dígito asomaría el vecino).
    X, _ = T.rejilla(CELDA_H, CELDA_W * n)
    en_celda = np.clip(np.minimum(X % CELDA_W, CELDA_W - (X % CELDA_W)) / 5.0, 0, 1)
    alfa = np.clip(a + halo * (1 - a), 0, 1) * en_celda
    v = np.clip(0.82 + 0.18 * a, 0, 1)
    rgba = np.dstack([v, v, v, alfa]).astype(np.float32)
    T.guardar(rgba, "reloj_digitos", previa_sobre=(18, 14, 8))


def caja_cristal(nombre, CW, CH, semilla, indice=False):
    """Una ventanilla: marco de metal oscuro gastado y cristal ahumado medio transparente (se ve el juego detrás)."""
    W, H = CW + 2 * MARGEN, CH + 2 * MARGEN
    X, Y = T.rejilla(H, W)
    x0, y0, x1, y1 = MARGEN, MARGEN, MARGEN + CW, MARGEN + CH
    col, alt, bri = plastico(H, W, semilla, (0.105, 0.100, 0.090))
    d_c = T.d_rect(X, Y, x0, y0, x1, y1, 9)
    cob = T.mascara(d_c, 1.0)
    alt = alt + sube(d_c, 5) * 6.0
    marco = 7
    d_v = T.d_rect(X, Y, x0 + marco, y0 + marco, x1 - marco, y1 - marco, 4)
    alt = alt - sube(d_v, 4) * 7.0
    m_v = T.mascara(d_v + 2.5, 1.0)
    # Latón que asoma donde la pintura se ha ido: en el canto de fuera.
    roce = np.clip(1 - np.abs(-d_c - 2.5) / 2.5, 0, 1) * T.escalon(T.ruido(H, W, 18, semilla + 7, 3), 0.36, 0.66)
    col = col * (1 - roce[..., None]) + np.array([0.46, 0.37, 0.20], np.float32)[None, None, :] * roce[..., None]
    luz = T.relieve(col, alt, fuerza=0.9, ambiente=0.5, difusa=0.8, especular=0.22, brillo=14.0, espec_mapa=bri)
    # Cristal ahumado: negro con sombra del marco arriba y a la izquierda, y un brillo corto.
    sombra_marco = np.maximum(np.clip(1 - (Y - y0 - marco) / 7.0, 0, 1), np.clip(1 - (X - x0 - marco) / 6.0, 0, 1))
    reflejo = np.exp(-(((X - x0) * 0.8 + (Y - y0) * 0.6 - CW * 0.18) / 26.0) ** 2) * 0.07
    cristal = np.array([0.030, 0.028, 0.024], np.float32)[None, None, :] + reflejo[..., None]
    alfa_cristal = np.clip(0.62 + 0.25 * sombra_marco + reflejo * 2.0, 0, 1)
    color = luz * (1 - m_v[..., None]) + cristal * m_v[..., None]
    cobertura = cob * (1 - m_v) + cob * m_v * alfa_cristal
    if indice:
        # El índice de la brújula: un triangulito de latón que baja del marco en el centro, y su raya en el cristal.
        cx = (x0 + x1) / 2
        d_t = np.maximum(np.abs(X - cx) * 1.5 + (Y - (y0 + marco + 9)), y0 + 2 - Y)
        m_t = T.mascara(d_t, 0.9)
        color = color * (1 - m_t[..., None]) + np.array([0.62, 0.50, 0.26], np.float32)[None, None, :] * m_t[..., None] * (0.8 + 0.4 * np.clip((cx - X) / 6.0 + 0.5, 0, 1))[..., None]
        cobertura = np.maximum(cobertura, m_t)
    sombra = T.sombra_caida(cob, 4, 5, 5.0, 0.6) * (1 - cob)
    rgba = T.componer(np.clip(color, 0, 1), cobertura, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.008, semilla=semilla)
    T.guardar(rgba, nombre, previa_sobre=(70, 78, 72))


def tecla(nombre, ancho):
    """Tecla de máquina de escribir vista de frente: aro de metal, cara negra algo cóncava. La letra la pone el juego."""
    S = 96
    W, H = ancho + 2 * 12, S + 2 * 12
    X, Y = T.rejilla(H, W)
    cx0, cx1, cy = 12 + S / 2, W - 12 - S / 2, 12 + S / 2 - 3
    # Distancia a un «estadio» (círculo estirado): vale para la redonda y para la larga.
    px = np.clip(X, cx0, cx1)
    dd = np.sqrt((X - px) ** 2 + (Y - cy) ** 2)
    R = S / 2 - 6
    m = T.mascara(dd - R, 1.0)
    aro = T.mascara(np.abs(dd - (R - 4.5)) - 4.5, 0.9)
    cara = T.mascara(dd - (R - 9), 0.9)
    metal = np.array([0.52, 0.50, 0.45], np.float32)[None, None, :] * (0.85 + 0.3 * T.ruido(H, W, 14, 301, 2)[..., None])
    negro = np.array([0.070, 0.068, 0.064], np.float32)[None, None, :] * (0.9 + 0.3 * T.ruido(H, W, 30, 302, 2)[..., None])
    col = metal * (1 - cara[..., None]) + negro * cara[..., None]
    alt = np.sqrt(np.clip(1 - ((dd - (R - 4.5)) / 4.5) ** 2, 0, 1)) * 5.0 * (1 - cara) + cara * (np.clip(dd / (R - 9), 0, 1) ** 2) * 3.0
    alt = alt + (T.grano(H, W, 303, 0.7) - 0.5) * 0.5
    luz = T.relieve(col, alt, fuerza=1.0, ambiente=0.5, difusa=0.8, especular=0.5, brillo=20.0, espec_mapa=1.0 - 0.7 * cara)
    sombra = T.sombra_caida(m, 3, 5, 3.5, 0.7) * (1 - m)
    rgba = T.componer(luz, m, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.008)
    T.guardar(rgba, nombre, previa_sobre=(60, 60, 56))


def arrancada():
    """Lo que queda de una hoja arrancada, pegado al lomo: una tira de papel con el canto rasgado. 80 × 824."""
    W, H = 80, 824
    alb, alt = T.papel(H, W, 401, base=(0.91, 0.87, 0.75), envejecido=0.5, manchas=0.2, tono_canto=0.0)
    X, Y = T.rejilla(H, W)
    canto = 34 + (T.ruido(H, W, 60, 402, 2) - 0.5)[:, :1] * 30 + (T.ruido(H, W, 7, 403, 2) - 0.5)[:, :1] * 12
    canto = np.repeat(canto, W, axis=1)
    d = X - canto
    m = T.mascara(d, 1.2)
    # El rasgado deja ver la fibra: una franja más clara y pelosa junto al canto.
    fibra = np.clip(1 - np.abs(d + 4) / 5.0, 0, 1) * (0.5 + 0.5 * T.grano(H, W, 404, 0.5))
    alb = np.clip(alb + fibra[..., None] * 0.10, 0, 1)
    alt = alt + np.clip(d / 12.0 + 1, 0, 1) * 4.0
    col = T.relieve(alb, alt, fuerza=0.7, ambiente=0.45, difusa=0.8)
    col = col * (1 - 0.35 * np.clip(1 - X / 16.0, 0, 1)[..., None])            # sombra del lomo
    sombra = T.sombra_caida(m, 4, 3, 3.0, 0.55) * (1 - m)
    rgba = T.componer(col, m, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.010)
    T.guardar(rgba, "hoja_arrancada", previa_sobre=(150, 140, 110))


def billete():
    """Billete de cartón del coche de línea (tipo Edmondson, rosa pálido), con el picado del revisor. El texto lo pone el juego. 200 × 84."""
    CW, CH = 200, 84
    W, H = CW + 2 * MARGEN, CH + 2 * MARGEN
    alb, alt = T.papel(CH, CW, 411, base=(0.80, 0.66, 0.60), envejecido=0.6, manchas=0.3, tono_canto=0.5)
    X, Y = T.rejilla(CH, CW)
    # Filete impreso arriba y orla abajo.
    raya = T.mascara(np.abs(Y - 12) - 1.0, 0.8) * (X > 10) * (X < CW - 10)
    orla = T.mascara(np.abs(Y - (CH - 10)) - 2.5, 0.8) * (X > 10) * (X < CW - 10) * ((np.sin(X * 1.1) > 0) * 0.6 + 0.4)
    tinta = np.clip(raya + orla, 0, 1) * (0.5 + 0.5 * T.ruido(CH, CW, 20, 412, 2))
    alb = alb * (1 - 0.55 * tinta[..., None])
    col = T.relieve(alb, alt * 0.7, fuerza=0.6, ambiente=0.45, difusa=0.8)
    d = T.d_rect(X, Y, 1, 1, CW - 1, CH - 1, 3) + (T.ruido(CH, CW, 12, 413, 2) - 0.5) * 1.5
    m = T.mascara(d, 1.0)
    # Picado: un agujero en forma de muesca en el canto derecho.
    pic = T.mascara(np.sqrt((X - (CW - 30)) ** 2 + (Y - CH * 0.52) ** 2) - 6.5, 0.9)
    m = m * (1 - pic)
    color = np.zeros((H, W, 3), np.float32)
    cob = np.zeros((H, W), np.float32)
    color[MARGEN:MARGEN + CH, MARGEN:MARGEN + CW] = col
    cob[MARGEN:MARGEN + CH, MARGEN:MARGEN + CW] = m
    sombra = T.sombra_caida(cob, 4, 5, 4.0, 0.6)
    rgba = T.componer(color, cob, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.010)
    T.guardar(rgba, "billete", previa_sobre=(190, 180, 150))


def main():
    print("Piezas del HUD y del diario")
    digitos()
    caja_cristal("reloj_caja", 196, 84, 311)
    caja_cristal("brujula_caja", 600, 72, 321, indice=True)
    tecla("tecla", 96)
    tecla("tecla_larga", 192)
    arrancada()
    billete()
    print("Hecho.")


if __name__ == "__main__":
    main()
