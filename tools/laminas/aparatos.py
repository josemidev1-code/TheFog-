# Los aparatos: el monitor portátil de cámaras («tablet») y el walkie (THE FOG, hilo interfaces 2).
#   python tools/laminas/aparatos.py
# Antes eran rectángulos lisos. Ahora son objetos pintados con relieve y luz (de arriba a la izquierda, como todo el
# juego de láminas): carcasa de plástico rozado, cantoneras de goma, tornillos, cristal hundido. Las medidas son las de
# BosqueInterfazPantallas.cs a 1080p (e = 4): pantalla de la tablet 1144 × 632; walkie 640 × 400 con la ventana en
# (32, 96)–(608, 304). El texto sigue poniéndolo el juego encima.
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import taller as T

MARGEN = 48


def sube(d, ancho):
    """Perfil de canto redondeado a partir de una distancia con signo (negativa dentro): 0 fuera, 1 a «ancho» px dentro."""
    t = np.clip(-d / float(ancho), 0, 1)
    return np.sqrt(1 - (1 - t) ** 2)


def plastico(H, W, semilla, base, grano=1.0):
    """Plástico inyectado mate: poro fino, nubes de roce y arañazos claros. Devuelve albedo, altura y mapa de brillo."""
    poro = T.grano(H, W, semilla, 0.8)
    nube = T.ruido(H, W, 160, semilla + 1, 3)
    medio = T.ruido(H, W, 22, semilla + 2, 2)
    col = np.array(base, np.float32)[None, None, :] * (0.86 + 0.28 * nube[..., None]) * (0.95 + 0.10 * medio[..., None])
    alt = (poro - 0.5) * 0.9 * grano
    # Arañazos: rayas finas y claras, casi todas en la misma dirección (de meterla y sacarla de la funda).
    im = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(im)
    r = T.azar(semilla + 5)
    for _ in range(int(W * H / 9000)):
        x, y = r.rand() * W, r.rand() * H
        a = math.radians(-20 + r.randn() * 22)
        l = 8 + r.rand() ** 2 * 90
        d.line([(x, y), (x + math.cos(a) * l, y + math.sin(a) * l)], fill=int(60 + r.rand() * 150), width=1)
    ara = T.suave(np.asarray(im, dtype=np.float32) / 255.0, 0.6)
    col = col + ara[..., None] * 0.10
    alt = alt - ara * 0.6
    brillo = 0.5 + 0.5 * nube
    return col, alt.astype(np.float32), brillo


def tornillo(X, Y, cx, cy, r, giro):
    """Cabeza de tornillo de estrella: altura (cazoleta + cruz) y máscara."""
    dd = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2)
    m = T.mascara(dd - r, 1.0)
    cabeza = np.sqrt(np.clip(1 - (dd / r) ** 2, 0, 1)) * 2.2
    c, s = math.cos(giro), math.sin(giro)
    u, v = (X - cx) * c + (Y - cy) * s, -(X - cx) * s + (Y - cy) * c
    cruz = np.minimum(np.maximum(np.abs(u) - r * 0.62, np.abs(v) - r * 0.13), np.maximum(np.abs(v) - r * 0.62, np.abs(u) - r * 0.13))
    cabeza = cabeza - T.mascara(cruz, 0.8) * 2.4
    return m, cabeza


def componer_sobre(col, alt, col2, alt2, m):
    return col * (1 - m[..., None]) + col2 * m[..., None], alt * (1 - m) + alt2 * m


def tablet(textos):
    PW, PH = 1144, 632                      # pantalla
    BL, BT, BB = 70, 46, 46                 # carcasa alrededor: lados, arriba, abajo
    W, H = PW + 2 * BL + 2 * MARGEN, PH + BT + BB + 2 * MARGEN
    X, Y = T.rejilla(H, W)
    x0, y0 = MARGEN, MARGEN
    x1, y1 = W - MARGEN, H - MARGEN
    sx0, sy0 = x0 + BL, y0 + BT
    sx1, sy1 = sx0 + PW, sy0 + PH

    # ---- Carcasa
    col, alt, bri = plastico(H, W, 101, (0.150, 0.150, 0.128))
    d_c = T.d_rect(X, Y, x0 + 6, y0 + 6, x1 - 6, y1 - 6, 30)
    cob = T.mascara(d_c, 1.2)
    alt = alt + sube(d_c, 16) * 16.0
    # Roce claro en el canto.
    roce = np.clip(1 - np.abs(-d_c - 6) / 5.0, 0, 1) * T.escalon(T.ruido(H, W, 26, 111, 3), 0.40, 0.72)
    col = col + roce[..., None] * np.array([0.16, 0.15, 0.12], np.float32)[None, None, :]

    # ---- Agarres laterales: costillas verticales hundidas a media altura.
    for lado in (0, 1):
        gx = x0 + 22 if lado == 0 else x1 - 22 - 26
        for k in range(9):
            yy = (y0 + y1) / 2 - 150 + k * 34
            d_r = T.d_rect(X, Y, gx, yy, gx + 26, yy + 18, 6)
            m = T.mascara(d_r, 1.0)
            alt = alt - sube(d_r, 5) * 5.0
            col = col * (1 - 0.25 * m[..., None])

    # ---- Cantoneras de goma: escuadras gruesas en las cuatro esquinas, con su tornillo.
    goma_c, goma_a, _ = plastico(H, W, 131, (0.070, 0.070, 0.066), grano=1.6)
    estria = np.sin((X + Y) * 0.55) * 0.5
    for i in range(4):
        der, aba = i & 1, i & 2
        ex = x1 if der else x0
        ey = y1 if aba else y0
        sgx, sgy = (-1 if der else 1), (-1 if aba else 1)
        # Escuadra: unión de dos brazos, uno a lo ancho y otro a lo alto.
        ax0, ax1 = sorted((ex, ex + sgx * 150))
        ay0, ay1 = sorted((ey, ey + sgy * 40))
        bx0, bx1 = sorted((ex, ex + sgx * 62))
        by0, by1 = sorted((ey, ey + sgy * 118))
        d_g = np.minimum(T.d_rect(X, Y, ax0, ay0, ax1, ay1, 14), T.d_rect(X, Y, bx0, by0, bx1, by1, 14))
        d_g = np.maximum(d_g, T.d_rect(X, Y, x0 - 2, y0 - 2, x1 + 2, y1 + 2, 30))
        m = T.mascara(d_g, 1.2)
        a2 = goma_a + sube(d_g, 9) * 9.0 + 20.0 + estria * 0.7
        col, alt = componer_sobre(col, alt, goma_c, a2, m)
        cob = np.maximum(cob, m)
        tx, ty = ex + sgx * 32, ey + sgy * 22
        mt, at = tornillo(X, Y, tx, ty, 8.5, 0.5 + i * 0.9)
        metal = np.array([0.36, 0.34, 0.30], np.float32)[None, None, :] * (0.8 + 0.4 * T.ruido(H, W, 6, 140 + i, 2)[..., None])
        hueco = T.mascara(np.sqrt((X - tx) ** 2 + (Y - ty) ** 2) - 12.0, 1.0)
        alt = alt - hueco * 5.0
        col, alt = componer_sobre(col, alt, metal, alt + at, mt)

    # ---- Piloto y rejilla del altavoz en el marco de arriba; chapa grabada en el de abajo.
    ly = y0 + BT * 0.52
    for k in range(7):                                  # ranuras del altavoz
        d_r = T.d_rect(X, Y, x1 - 330 + k * 16, ly - 9, x1 - 330 + k * 16 + 6, ly + 9, 3)
        alt = alt - sube(d_r, 3) * 5.0
        col = col * (1 - 0.6 * T.mascara(d_r, 1.0)[..., None])
    led_x = x0 + 250
    dd = np.sqrt((X - led_x) ** 2 + (Y - ly) ** 2)
    m_led = T.mascara(dd - 5.5, 1.0)
    alt = alt + np.sqrt(np.clip(1 - (dd / 5.5) ** 2, 0, 1)) * 3.0 * m_led - T.mascara(dd - 8.5, 1.0) * 2.0
    col = col * (1 - m_led[..., None]) + np.array([0.95, 0.55, 0.12], np.float32)[None, None, :] * m_led[..., None]

    # Chapa de aluminio remachada, con el rótulo grabado.
    rot = textos
    f = T.fuente("SpecialElite-Regular.ttf", 17)
    tw = f.getlength(rot)
    cx, cy = (x0 + x1) / 2, y1 - BB * 0.5 - 1
    px0, px1 = cx - tw / 2 - 30, cx + tw / 2 + 30
    d_p = T.d_rect(X, Y, px0, cy - 14, px1, cy + 14, 3)
    m_p = T.mascara(d_p, 1.0)
    cepillado = T.ruido(H, W, 3, 150, 1)
    cepillado = T.suave(np.repeat(T.azar(151).rand(H, 1), W, axis=1).astype(np.float32), 0.0) * 0.5 + cepillado * 0.5
    alu = np.array([0.42, 0.41, 0.37], np.float32)[None, None, :] * (0.75 + 0.5 * cepillado[..., None])
    im = Image.new("L", (W, H), 0)
    ImageDraw.Draw(im).text((cx, cy + 1), rot, font=f, fill=255, anchor="mm")
    letra = np.asarray(im, dtype=np.float32) / 255.0
    alu = alu * (1 - 0.75 * letra[..., None])
    a_p = alt + sube(d_p, 2) * 2.5 - letra * 1.6
    col, alt = componer_sobre(col, alt, alu, a_p, m_p)
    for xx in (px0 + 10, px1 - 10):
        dd = np.sqrt((X - xx) ** 2 + (Y - cy) ** 2)
        mr = T.mascara(dd - 3.2, 0.8)
        alt = alt + np.sqrt(np.clip(1 - (dd / 3.2) ** 2, 0, 1)) * 2.0 * mr
        col = col * (1 - 0.25 * mr[..., None])

    # ---- Hueco de la pantalla: bisel hacia dentro y cristal.
    d_s = T.d_rect(X, Y, sx0 - 7, sy0 - 7, sx1 + 7, sy1 + 7, 5)
    alt = alt - sube(d_s, 7) * 13.0
    m_s = T.mascara(T.d_rect(X, Y, sx0, sy0, sx1, sy1, 2), 1.0)
    bisel = T.mascara(d_s, 1.0) * (1 - m_s)
    col = col * (1 - 0.45 * bisel[..., None])

    luz = T.relieve(col, alt, fuerza=0.85, ambiente=0.46, difusa=0.78, especular=0.16, brillo=14.0, espec_mapa=bri, oclusion=0.05, radio_oclusion=7.0)
    # El piloto no se sombrea: emite.
    luz = luz * (1 - m_led[..., None]) + np.array([1.0, 0.62, 0.16], np.float32)[None, None, :] * m_led[..., None]
    halo = np.exp(-(np.sqrt((X - led_x) ** 2 + (Y - ly) ** 2) / 13.0) ** 2) * 0.35
    luz = np.clip(luz + halo[..., None] * np.array([1.0, 0.5, 0.1], np.float32)[None, None, :], 0, 1)
    # Cristal: casi negro, con el reflejo se encarga la lámina de encima.
    cristal = np.array([0.028, 0.034, 0.034], np.float32)[None, None, :] * (0.9 + 0.2 * T.ruido(H, W, 300, 160, 2)[..., None])
    luz = luz * (1 - m_s[..., None]) + cristal * m_s[..., None]
    caida = 1.08 - 0.28 * np.clip((X - x0) / (x1 - x0) * 0.6 + (Y - y0) / (y1 - y0) * 0.4, 0, 1) ** 1.2
    luz = np.clip(luz * np.where(m_s[..., None] > 0.5, 1.0, caida[..., None]), 0, 1)

    sombra = T.sombra_caida(cob, 12, 16, 14.0, 0.72)
    rgba = T.componer(luz, cob, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.010)
    T.guardar(rgba, "tablet_cuerpo")

    # ---- El cristal, encima de lo que pinta el juego: sombra del bisel, viñeta, reflejo, polvo y huellas.
    Xc, Yc = T.rejilla(PH, PW)
    negro = np.zeros((PH, PW), np.float32)
    borde = np.minimum(np.minimum(Xc, PW - Xc), np.minimum(Yc, PH - Yc))
    negro = np.maximum(negro, np.clip(1 - borde / 90.0, 0, 1) ** 2 * 0.42)                   # viñeta del tubo
    negro = np.maximum(negro, np.clip(1 - Yc / 16.0, 0, 1) * 0.55)                           # sombra del bisel de arriba
    negro = np.maximum(negro, np.clip(1 - Xc / 13.0, 0, 1) * 0.45)                           # y del de la izquierda
    blanco = np.zeros((PH, PW), np.float32)
    # Reflejo: una banda ancha en diagonal, de la ventana.
    u = (Xc * 0.86 + Yc * 0.5)
    blanco += np.exp(-((u - PW * 0.30) / 120.0) ** 2) * 0.050 + np.exp(-((u - PW * 0.47) / 36.0) ** 2) * 0.030
    blanco *= np.clip(1.15 - Yc / PH, 0, 1)
    # Huellas: manchas blandas de grasa.
    r = T.azar(171)
    for _ in range(5):
        cx, cy, rad = r.rand() * PW, PH * (0.35 + r.rand() * 0.6), 30 + r.rand() * 40
        dd = np.sqrt(((Xc - cx) / 1.0) ** 2 + ((Yc - cy) / 1.3) ** 2) / rad
        surcos = 0.6 + 0.4 * np.sin(np.sqrt((Xc - cx - 8) ** 2 + (Yc - cy + 12) ** 2) * 0.9)
        blanco += np.clip(1 - dd, 0, 1) ** 1.5 * surcos * 0.030
    # Polvo.
    polvo = (T.azar(172).rand(PH, PW) > 0.9992).astype(np.float32)
    blanco += T.suave(polvo, 0.7) * 0.5
    # Rayas de barrido muy flojas (pantalla de tubo).
    negro = np.maximum(negro, ((Yc.astype(int) % 3) == 0) * 0.07)
    alfa = np.clip(negro + blanco * (1 - negro), 0, 1)
    gris = np.clip(blanco / np.maximum(alfa, 1e-5), 0, 1)
    rgba = np.dstack([gris * 0.92, gris * 0.96, gris * 0.90, alfa]).astype(np.float32)
    T.guardar(rgba, "tablet_cristal", previa_sobre=(40, 70, 60))


def walkie():
    BW, BH = 640, 400
    ARR = 170                                # sitio por arriba para la antena y los mandos
    W, H = BW + 2 * MARGEN, BH + 2 * MARGEN + ARR
    X, Y = T.rejilla(H, W)
    x0, y0 = MARGEN, MARGEN + ARR
    x1, y1 = x0 + BW, y0 + BH

    col, alt, bri = plastico(H, W, 201, (0.118, 0.118, 0.110))
    d_c = T.d_rect(X, Y, x0, y0, x1, y1, 26)
    cob = T.mascara(d_c, 1.2)
    alt = alt + sube(d_c, 18) * 18.0
    roce = np.clip(1 - np.abs(-d_c - 5) / 5.0, 0, 1) * T.escalon(T.ruido(H, W, 24, 211, 3), 0.38, 0.7)
    col = col + roce[..., None] * np.array([0.17, 0.16, 0.13], np.float32)[None, None, :]

    # ---- Antena de goma (arriba a la derecha), con su tuerca; y dos mandos que asoman por el canto de arriba.
    ax = x1 - 92
    d_a = T.d_rect(X, Y, ax - 9, y0 - ARR + 14, ax + 9, y0 + 6, 9)
    m_a = T.mascara(d_a, 1.0)
    anillos = np.sin(Y * 0.9) * 0.25
    a_col = np.array([0.060, 0.060, 0.058], np.float32)[None, None, :] * (0.9 + 0.2 * T.ruido(H, W, 30, 221, 2)[..., None])
    a_alt = np.sqrt(np.clip(1 - ((X - ax) / 9.0) ** 2, 0, 1)) * 9.0 + anillos
    d_t = T.d_rect(X, Y, ax - 15, y0 - 22, ax + 15, y0 + 4, 3)
    m_t = T.mascara(d_t, 1.0)
    t_col = np.array([0.40, 0.38, 0.33], np.float32)[None, None, :] * (0.8 + 0.3 * (np.sin(X * 1.6) * 0.5 + 0.5)[..., None])
    t_alt = np.sqrt(np.clip(1 - ((X - ax) / 15.0) ** 2, 0, 1)) * 11.0
    extra_col = np.zeros((H, W, 3), np.float32)
    extra_alt = np.zeros((H, W), np.float32)
    extra_m = np.zeros((H, W), np.float32)
    extra_col, extra_alt = componer_sobre(extra_col, extra_alt, a_col, a_alt, m_a)
    extra_m = np.maximum(extra_m, m_a)
    extra_col, extra_alt = componer_sobre(extra_col, extra_alt, t_col, t_alt, m_t)
    extra_m = np.maximum(extra_m, m_t)
    for (kx, kw, kh) in ((x0 + 96, 30, 34), (x0 + 178, 22, 26)):              # volumen y silenciador
        d_k = T.d_rect(X, Y, kx - kw, y0 - kh, kx + kw, y0 + 6, 4)
        m_k = T.mascara(d_k, 1.0)
        moleteado = np.sin(X * 1.25) * 0.5 + 0.5
        k_col = np.array([0.085, 0.085, 0.082], np.float32)[None, None, :] * (0.7 + 0.6 * moleteado[..., None])
        k_alt = np.sqrt(np.clip(1 - ((X - kx) / float(kw)) ** 2, 0, 1)) * 12.0 + moleteado * 1.2
        extra_col, extra_alt = componer_sobre(extra_col, extra_alt, k_col, k_alt, m_k)
        extra_m = np.maximum(extra_m, m_k)
        # Raya blanca de posición.
        m_r = T.mascara(T.d_rect(X, Y, kx - 1.5 + kw * 0.3, y0 - kh + 4, kx + 1.5 + kw * 0.3, y0 - 4, 1), 0.8) * m_k
        extra_col = extra_col * (1 - m_r[..., None]) + 0.7 * m_r[..., None]
    extra_luz = T.relieve(extra_col, extra_alt, fuerza=0.9, ambiente=0.45, difusa=0.8, especular=0.25, brillo=16.0)

    # ---- Tira de Dymo arriba (el título lo escribe el juego encima): cinta negra brillante, con las puntas cortadas.
    d_d = T.d_rect(X, Y, x0 + 22, y0 + 12, x1 - 22, y0 + 60, 2)
    m_d = T.mascara(d_d, 1.0)
    dymo = np.array([0.035, 0.035, 0.038], np.float32)[None, None, :] * (0.9 + 0.3 * T.ruido(H, W, 80, 231, 2)[..., None])
    d_alt = T.suave(alt, 5.0) + 1.6 + (T.ruido(H, W, 120, 232, 2) - 0.5) * 1.0        # la cinta es lisa: no copia el poro del plástico
    col, alt = componer_sobre(col, alt, dymo, d_alt, m_d)
    bri = bri * (1 - m_d) + 2.2 * m_d

    # ---- Ventana: marco hundido y cristal verdoso.
    vx0, vy0, vx1, vy1 = x0 + 32, y0 + 96, x0 + 608, y0 + 304
    d_v = T.d_rect(X, Y, vx0 - 9, vy0 - 9, vx1 + 9, vy1 + 9, 6)
    alt = alt - sube(d_v, 8) * 12.0
    m_v = T.mascara(T.d_rect(X, Y, vx0, vy0, vx1, vy1, 3), 1.0)
    col = col * (1 - 0.5 * T.mascara(d_v, 1.0)[..., None] * (1 - m_v[..., None]))

    # ---- Abajo: rejilla del altavoz (izquierda), carril de los pilotos de canal (centro) y botón de hablar (derecha).
    for j in range(4):
        for i in range(12):
            cx, cy = x0 + 44 + i * 15 + (j % 2) * 7.5, y0 + 326 + j * 14
            dd = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2)
            m = T.mascara(dd - 3.6, 0.9)
            alt = alt - m * 6.0
            col = col * (1 - 0.8 * m[..., None])
    d_k = T.d_rect(X, Y, x0 + 248, y0 + 326, x0 + 392, y0 + 358, 8)
    alt = alt - sube(d_k, 4) * 4.0
    col = col * (1 - 0.35 * T.mascara(d_k, 1.0)[..., None])
    d_b = T.d_rect(X, Y, x0 + 452, y0 + 322, x0 + 604, y0 + 372, 10)
    m_b = T.mascara(d_b, 1.0)
    b_col = np.array([0.33, 0.085, 0.060], np.float32)[None, None, :] * (0.85 + 0.3 * T.ruido(H, W, 40, 241, 2)[..., None])
    estrias = np.sin(X * 0.7) * 0.9
    b_alt = alt + sube(d_b, 9) * 7.0 + estrias * np.clip(-d_b / 6.0, 0, 1)
    col, alt = componer_sobre(col, alt, b_col, b_alt, m_b)
    # Tornillos en las cuatro esquinas.
    for i, (tx, ty) in enumerate(((x0 + 16, y0 + 78), (x1 - 16, y0 + 78), (x0 + 16, y1 - 16), (x1 - 16, y1 - 16))):
        mt, at = tornillo(X, Y, tx, ty, 6.0, 0.3 + i * 1.1)
        metal = np.array([0.30, 0.29, 0.26], np.float32)[None, None, :] * np.ones((H, W, 1), np.float32)
        col, alt = componer_sobre(col, alt, metal, alt + at - 1.0, mt)

    luz = T.relieve(col, alt, fuerza=0.85, ambiente=0.46, difusa=0.78, especular=0.18, brillo=14.0, espec_mapa=bri, oclusion=0.05, radio_oclusion=6.0)
    # Cristal de la ventana: negro verdoso, con sombra del marco arriba y a la izquierda y un reflejo flojo.
    cristal = np.array([0.020, 0.040, 0.028], np.float32)[None, None, :] * np.ones((H, W, 1), np.float32)
    sombra_marco = np.maximum(np.clip(1 - (Y - vy0) / 14.0, 0, 1), np.clip(1 - (X - vx0) / 11.0, 0, 1)) * 0.6
    reflejo = np.exp(-(((X - vx0) * 0.8 + (Y - vy0) * 0.6 - 150) / 70.0) ** 2) * 0.035
    cristal = cristal * (1 - sombra_marco[..., None]) + reflejo[..., None]
    luz = luz * (1 - m_v[..., None]) + cristal * m_v[..., None]
    caida = 1.08 - 0.26 * np.clip((X - x0) / BW * 0.6 + (Y - y0) / BH * 0.4, 0, 1) ** 1.2
    luz = np.clip(luz * np.where(m_v[..., None] > 0.5, 1.0, caida[..., None]), 0, 1)

    # La antena y los mandos van detrás del cuerpo.
    total = extra_luz * (extra_m * (1 - cob))[..., None] + luz * cob[..., None]
    cobertura = np.maximum(cob, extra_m)
    total = total / np.maximum(cobertura, 1e-5)[..., None]
    sombra = T.sombra_caida(cobertura, 10, 13, 11.0, 0.72)
    rgba = T.componer(np.clip(total, 0, 1), cobertura, sombra)
    rgba = T.pantalla_vieja(rgba, niveles=48, tramado=0.8, grano_fino=0.010)
    T.guardar(rgba, "walkie_cuerpo")

    # ---- Piloto de canal: una lente redonda (blanca, la tiñe el juego) con su halo.
    n = 40
    Xl, Yl = T.rejilla(n, n)
    dd = np.sqrt((Xl - n / 2) ** 2 + (Yl - n / 2) ** 2)
    lente = T.mascara(dd - 6.0, 1.0)
    brillo = np.clip(1 - np.sqrt((Xl - n / 2 + 2) ** 2 + (Yl - n / 2 + 2) ** 2) / 4.0, 0, 1)
    halo = np.exp(-(dd / 10.0) ** 2) * 0.55
    alfa = np.clip(lente + halo * (1 - lente), 0, 1)
    v = np.clip(0.80 + 0.2 * brillo, 0, 1)
    rgba = np.dstack([v, v, v, alfa]).astype(np.float32)
    T.guardar(rgba, "piloto", previa_sobre=(20, 20, 20))


def main():
    print("Aparatos")
    datos = json.load(open(os.path.join(T.AQUI, "datos", "monte.json"), encoding="utf-8"))
    s = datos["sello"]
    tablet("%s  ·  %s" % (s[0], s[1]))
    walkie()
    print("Hecho.")


if __name__ == "__main__":
    main()
