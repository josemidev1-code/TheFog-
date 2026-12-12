"""Puerta de tablas de la casa del guardabosques: hoja maciza, manilla de verdad en el canto libre y sin huecos (9/12/2026).

  blender -b --factory-startup -P tools/puerta_guardabosques.py -- <carpeta_salida> [carpeta_de_vistas]

Sale <carpeta>/puerta_guardabosques.gltf (+ .bin y puerta_guardabosques.png). El constructor la busca en
Assets/Models/Retro/Blender/puerta_guardabosques/ y la cuelga con BosquePuertas.Colgar (Assets/Editor/Entorno).

Por qué: la puerta del pack (pieza «Door» de Cabana_Ampliada.fbx) es una caja plana de 92 triángulos con una foto de
99 x 256 píxeles pegada. La manilla está pintada en la foto, no existe, y los cuatro «cristales» de arriba son huecos
abiertos en la malla. Josemi (9/12): «el pomo está al revés y tiene agujeritos».

Qué es esta: una puerta de casa forestal hecha a mano. Por fuera, tablas verticales machihembradas y tres pernios
largos de forja; por dentro, tres travesaños y dos riostras en Z; manilla con su placa y bocallave por las dos caras
y un cerrojo de pasador por dentro. Sin cristal y sin ningún hueco.

Medidas y convenio (Blender, metros; no cambiar sin tocar BosquePuertas.cs):
  · La hoja mide lo mismo que la del pack: ANCHO x ALTO x GROSOR = 0,974 x 2,278 x 0,066. Así llena el mismo hueco
    con escala 1 y las referencias de Fred (que salen de la hoja) no se mueven.
  · El origen está en el pie del canto de la BISAGRA, en el centro del grosor. +X va hacia el canto libre (el de la
    manilla), +Z hacia arriba y -Y es la cara de FUERA. Vista desde fuera: bisagra a la izquierda, manilla a la derecha.
    Es lo que espera la animación de Fred (llama con la derecha, hacia el lado del pomo).
  · Cuatro vacíos hijos de la malla dicen dónde está cada cosa, para que Unity no tenga que adivinar ejes:
    M_Bisagra (0, 0, 0), M_Pomo (ANCHO, 0, 0), M_Alto (0, 0, ALTO) y M_Fuera (0, -GROSOR/2, 0).
  · Los herrajes van en la misma malla y NO pasan del ancho ni del alto de la hoja; en el grosor sobresalen lo mismo
    por las dos caras (SALE). El constructor toma el centro de la puerta de la caja del Renderer: si un herraje
    sobresaliera más por un lado, el punto donde llama Fred se correría. El guion lo comprueba al final.

Textura: un atlas de 256 x 256. La madera sale de la foto de la mesa de merendero de Poly Haven que ya está en el
proyecto (Assets/Models/Retro/PolyHaven/wooden_picnic_table/textures/wooden_picnic_table_top_diff_1k.jpg, CC0), oscurecida y
sin saturar: gris de intemperie por fuera, parda por dentro. El hierro y el acero de la manilla son colores planos con
algo de grano.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SALIDA = os.path.abspath(args[0]) if args else None
VISTAS = os.path.abspath(args[1]) if len(args) > 1 else None
RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOTO_MADERA = os.path.join(RAIZ, "Assets", "Models", "Retro", "PolyHaven", "wooden_picnic_table", "textures", "wooden_picnic_table_top_diff_1k.jpg")
NOMBRE = "puerta_guardabosques"

ANCHO, ALTO, GROSOR = 0.974, 2.278, 0.066
TABLAS = 0.040                      # grosor de las tablas verticales (lo demás, hasta GROSOR, son los travesaños de dentro)
Y_FUERA = -GROSOR * 0.5             # cara de fuera
Y_DENTRO_TABLAS = Y_FUERA + TABLAS  # cara de dentro de las tablas, donde apoyan travesaños y herrajes de dentro
Y_DENTRO = GROSOR * 0.5             # cara de dentro de los travesaños
SALE = 0.050                        # lo que sobresale la manilla de cada cara de la caja de la hoja
Z_MANILLA = 1.07                    # altura del eje de la manilla
X_MANILLA = ANCHO - 0.0725          # su eje, a 7 cm del canto libre
Z_CERROJO = 1.52

LADO = 256                          # el atlas
# Regiones del atlas en píxeles (x0, y0, x1, y1), con el origen arriba a la izquierda.
R_FUERA = (0, 0, 109, 256)          # tablas, cara de fuera (0,974 x 2,278 → 109 x 256)
R_DENTRO = (110, 0, 219, 256)       # tablas, cara de dentro
R_LISTON = (220, 0, 244, 256)       # una tabla suelta a lo largo: travesaños, riostras y cantos
R_HIERRO = (245, 0, 256, 64)        # hierro de forja: placas, pernios y cerrojo
R_ACERO = (245, 64, 256, 128)       # la manilla, pulida por el uso: es lo que tiene que verse sobre la madera
R_NEGRO = (245, 128, 256, 256)      # ojo de la cerradura y sombras


# ---------------------------------------------------------------- El atlas

def cargar(ruta):
    img = bpy.data.images.load(ruta)
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(h, w, 4)[::-1, :, :3].copy()          # filas de arriba abajo, RGB lineal de la imagen tal cual


def reducir(a, ancho, alto):
    """Reduce por promedio de bloques (la foto es mucho mayor que el destino)."""
    h, w, _ = a.shape
    ys = (np.arange(alto + 1) * h / alto).astype(int)
    xs = (np.arange(ancho + 1) * w / ancho).astype(int)
    out = np.empty((alto, ancho, 3), dtype=np.float32)
    for j in range(alto):
        fila = a[ys[j]:max(ys[j + 1], ys[j] + 1)]
        for i in range(ancho):
            out[j, i] = fila[:, xs[i]:max(xs[i + 1], xs[i] + 1)].reshape(-1, 3).mean(0)
    return out


def tono(a, saturacion, tinte, brillo):
    gris = a.mean(2, keepdims=True)
    return np.clip((gris + (a - gris) * saturacion) * np.array(tinte, dtype=np.float32) * brillo, 0.0, 1.0)


def hacer_atlas():
    rng = np.random.default_rng(1987)
    atlas = np.zeros((LADO, LADO, 3), dtype=np.float32)
    foto = cargar(FOTO_MADERA)                              # tablas verticales con sus juntas oscuras
    h, w, _ = foto.shape
    # Siete tablas de ancho. La foto es cuadrada y la puerta, alta: se apila con su reflejo para que no se vea el corte.
    x0, x1 = int(w * 0.035), int(w * 0.815)
    tira = foto[:, x0:x1]
    doble = np.concatenate([tira, tira[::-1]], axis=0)
    alto_px = int((x1 - x0) / (ANCHO / ALTO))
    doble = doble[:min(alto_px, doble.shape[0])]

    def cara(region, saturacion, tinte, brillo, espejo):
        rx0, ry0, rx1, ry1 = region
        a = reducir(doble[:, ::-1] if espejo else doble, rx1 - rx0, ry1 - ry0)
        a = tono(a, saturacion, tinte, brillo)
        yy = np.linspace(0.0, 1.0, ry1 - ry0)[:, None, None]
        xx = np.linspace(0.0, 1.0, rx1 - rx0)[None, :, None]
        # Humedad que sube del suelo, mugre alrededor de la manilla y cantos más oscuros.
        a *= 1.0 - 0.38 * np.clip((yy - 0.86) / 0.14, 0.0, 1.0) ** 1.5
        a *= 1.0 - 0.10 * np.clip(1.0 - yy / 0.05, 0.0, 1.0)
        zm = 1.0 - Z_MANILLA / ALTO
        xm = (X_MANILLA / ANCHO) if not espejo else (X_MANILLA / ANCHO)
        a *= 1.0 - 0.22 * np.exp(-(((xx - xm) / 0.16) ** 2 + ((yy - zm) / 0.07) ** 2))
        a *= 1.0 - 0.12 * (np.clip(1.0 - xx / 0.03, 0.0, 1.0) + np.clip(1.0 - (1.0 - xx) / 0.03, 0.0, 1.0))
        a *= 1.0 + (rng.random(a.shape[:2])[:, :, None] - 0.5) * 0.05
        atlas[ry0:ry1, rx0:rx1] = np.clip(a, 0.0, 1.0)

    cara(R_FUERA, 0.50, (0.97, 0.99, 1.0), 1.30, False)      # intemperie: gris, fría
    cara(R_DENTRO, 0.80, (1.0, 0.93, 0.84), 1.0, True)      # dentro: parda
    # El listón: una sola tabla de la foto, entera.
    rx0, ry0, rx1, ry1 = R_LISTON
    una = foto[:, int(w * 0.275):int(w * 0.355)]
    atlas[ry0:ry1, rx0:rx1] = tono(reducir(una, rx1 - rx0, ry1 - ry0), 0.72, (1.0, 0.94, 0.86), 0.9)
    # Hierro de forja: casi negro, con grano y una pizca de óxido.
    rx0, ry0, rx1, ry1 = R_HIERRO
    grano = rng.random((ry1 - ry0, rx1 - rx0))[:, :, None]
    atlas[ry0:ry1, rx0:rx1] = np.array([0.16, 0.15, 0.14], dtype=np.float32) * (0.8 + 0.45 * grano) + np.array([0.035, 0.012, 0.0], dtype=np.float32) * (grano > 0.86)
    rx0, ry0, rx1, ry1 = R_ACERO
    grano = rng.random((ry1 - ry0, rx1 - rx0))[:, :, None]
    atlas[ry0:ry1, rx0:rx1] = np.array([0.40, 0.385, 0.36], dtype=np.float32) * (0.85 + 0.3 * grano)
    rx0, ry0, rx1, ry1 = R_NEGRO
    atlas[ry0:ry1, rx0:rx1] = (0.018, 0.016, 0.015)
    # Sin bordes negros entre regiones: cada columna de separación copia a su vecina.
    for col in (109, 219, 244):
        atlas[:, col] = atlas[:, col - 1]
    return atlas


def guardar_png(atlas, ruta):
    img = bpy.data.images.new(NOMBRE, LADO, LADO, alpha=False)
    rgba = np.concatenate([atlas[::-1], np.ones((LADO, LADO, 1), dtype=np.float32)], axis=2)
    # La foto se leyó en sRGB y así se guarda: sin gestión de color de por medio.
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = ruta
    img.file_format = "PNG"
    img.save()
    img.colorspace_settings.name = "sRGB"
    return img


# ---------------------------------------------------------------- La malla

bpy.ops.wm.read_factory_settings(use_empty=True)
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")


def uv_de(region, s, t):
    """Punto (s, t) de una región del atlas, con s de izquierda a derecha y t de abajo arriba, en UV (origen abajo)."""
    x0, y0, x1, y1 = region
    m = 0.5                                   # medio píxel hacia dentro: no sangra la región de al lado
    px = x0 + m + (x1 - x0 - 2 * m) * s
    py = y1 - m - (y1 - y0 - 2 * m) * t
    return (px / LADO, 1.0 - py / LADO)


def cara(puntos, uvs, centro=None):
    """Una cara. Con «centro» (el de la pieza a la que pertenece, que es convexa) se ordena para que mire hacia fuera:
    cada cara lleva sus propios vértices, así que Blender no puede deducirlo después."""
    puntos = [Vector(p) for p in puntos]
    if centro is not None:
        normal = Vector((0.0, 0.0, 0.0))
        for i in range(len(puntos)):
            a, b = puntos[i], puntos[(i + 1) % len(puntos)]
            normal += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
        medio = sum(puntos, Vector((0.0, 0.0, 0.0))) / len(puntos)
        if normal.dot(medio - Vector(centro)) < 0.0:
            puntos, uvs = list(reversed(puntos)), list(reversed(uvs))
    vs = [bm.verts.new(p) for p in puntos]
    f = bm.faces.new(vs)
    for lazo, c in zip(f.loops, uvs):
        lazo[uv].uv = c
    return f


def caja(p0, ex, ey, ez, mapa):
    """Caja con una esquina en p0 y aristas ex, ey, ez (ex x ey = ez en sentido). «mapa» da, por cara, la región y cómo se
    recorre: {"-y": (region, s0, s1, t0, t1), ...}; las caras que no estén usan mapa["*"]. Las caras se nombran por la
    arista a la que son perpendiculares y su lado."""
    p0, ex, ey, ez = Vector(p0), Vector(ex), Vector(ey), Vector(ez)
    lados = {
        "-y": (p0, ex, ez), "+y": (p0 + ey + ex, -ex, ez),
        "-x": (p0 + ey, -ey, ez), "+x": (p0 + ex, ey, ez),
        "-z": (p0 + ey, ex, -ey), "+z": (p0 + ez, ex, ey),
    }
    for nombre, (o, a, b) in lados.items():
        region, s0, s1, t0, t1 = mapa.get(nombre, mapa["*"])
        cara([o, o + a, o + a + b, o + b],
             [uv_de(region, s0, t0), uv_de(region, s1, t0), uv_de(region, s1, t1), uv_de(region, s0, t1)], p0 + (ex + ey + ez) * 0.5)


def cilindro(centro, eje, radio, largo, lados, region=R_HIERRO):
    """Prisma de «lados» caras a lo largo de «eje» (unitario), centrado en «centro»."""
    eje = Vector(eje).normalized()
    otro = Vector((0, 0, 1)) if abs(eje.z) < 0.9 else Vector((1, 0, 0))
    u = eje.cross(otro).normalized()
    v = eje.cross(u)
    c = Vector(centro)
    aro = [u * math.cos(2 * math.pi * i / lados) * radio + v * math.sin(2 * math.pi * i / lados) * radio for i in range(lados)]
    a, b = c - eje * largo * 0.5, c + eje * largo * 0.5
    for i in range(lados):
        j = (i + 1) % lados
        cara([a + aro[i], a + aro[j], b + aro[j], b + aro[i]],
             [uv_de(region, 0.1, 0.1), uv_de(region, 0.9, 0.1), uv_de(region, 0.9, 0.9), uv_de(region, 0.1, 0.9)], c)
    tapa = [uv_de(region, 0.5 + 0.4 * math.cos(2 * math.pi * i / lados), 0.5 + 0.4 * math.sin(2 * math.pi * i / lados)) for i in range(lados)]
    cara([a + p for p in aro], tapa, c)
    cara([b + p for p in aro], tapa, c)


HIERRO = {"*": (R_HIERRO, 0.1, 0.9, 0.1, 0.9)}
ACERO = {"*": (R_ACERO, 0.1, 0.9, 0.1, 0.9)}
NEGRO = {"*": (R_NEGRO, 0.2, 0.8, 0.2, 0.8)}

# Las tablas: una caja que llena el hueco entero. La cara de fuera y la de dentro llevan cada una su región; los cantos, el listón.
caja((0, Y_FUERA, 0), (ANCHO, 0, 0), (0, TABLAS, 0), (0, 0, ALTO), {
    "-y": (R_FUERA, 0.0, 1.0, 0.0, 1.0),
    "+y": (R_DENTRO, 0.0, 1.0, 0.0, 1.0),
    "*": (R_LISTON, 0.15, 0.85, 0.0, 1.0),
})


def liston(x0, x1, z0, z1, t0=0.05, t1=0.55):
    """Travesaño horizontal por dentro: la veta corre a lo ancho (la región del listón, girada)."""
    p0, ex, ey, ez = Vector((x0, Y_DENTRO_TABLAS, z0)), Vector((x1 - x0, 0, 0)), Vector((0, Y_DENTRO - Y_DENTRO_TABLAS, 0)), Vector((0, 0, z1 - z0))
    # Cara de dentro (+y), girada 90 grados: lo largo del travesaño va a lo alto de la región.
    medio = p0 + (ex + ey + ez) * 0.5
    o, a, b = p0 + ey + ex, -ex, ez
    cara([o, o + a, o + a + b, o + b], [uv_de(R_LISTON, 0.08, t0), uv_de(R_LISTON, 0.08, t1), uv_de(R_LISTON, 0.92, t1), uv_de(R_LISTON, 0.92, t0)], medio)
    for o, a, b in ((p0 + ey, -ey, ez), (p0 + ex, ey, ez), (p0 + ey, ex, -ey), (p0 + ez, ex, ey)):      # cantos (el de las tablas no se ve)
        cara([o, o + a, o + a + b, o + b], [uv_de(R_LISTON, 0.3, t0), uv_de(R_LISTON, 0.3, t1), uv_de(R_LISTON, 0.6, t1), uv_de(R_LISTON, 0.6, t0)], medio)


def riostra(xa, za, xb, zb, ancho_tabla):
    """Tabla en diagonal de (xa, za) a (xb, zb), por dentro, algo más fina que los travesaños."""
    d = Vector((xb - xa, 0, zb - za))
    largo = d.length
    d.normalize()
    n = Vector((-d.z, 0, d.x)) * (ancho_tabla * 0.5)
    y0, y1 = Y_DENTRO_TABLAS, Y_DENTRO - 0.006
    a, b = Vector((xa, 0, za)), Vector((xb, 0, zb))
    base = [a - n, a + n, b + n, b - n]
    dentro = [Vector((p.x, y1, p.z)) for p in base]
    fuera = [Vector((p.x, y0, p.z)) for p in base]
    medio = Vector(((xa + xb) * 0.5, (y0 + y1) * 0.5, (za + zb) * 0.5))
    cara([dentro[0], dentro[1], dentro[2], dentro[3]],
         [uv_de(R_LISTON, 0.08, 0.45), uv_de(R_LISTON, 0.92, 0.45), uv_de(R_LISTON, 0.92, 0.98), uv_de(R_LISTON, 0.08, 0.98)], medio)
    for i in range(4):
        j = (i + 1) % 4
        cara([fuera[j], fuera[i], dentro[i], dentro[j]],
             [uv_de(R_LISTON, 0.3, 0.5), uv_de(R_LISTON, 0.3, 0.9), uv_de(R_LISTON, 0.6, 0.9), uv_de(R_LISTON, 0.6, 0.5)], medio)


# Tres travesaños y dos riostras en Z (suben desde el lado de la bisagra, como se arman para que la hoja no descuelgue).
TRAV = [(0.185, 0.335), (1.245, 1.395), (1.945, 2.095)]
for i, (z0, z1) in enumerate(TRAV):
    liston(0.035, ANCHO - 0.035, z0, z1, 0.03 + 0.3 * i, 0.38 + 0.3 * i)
riostra(0.125, TRAV[0][1] + 0.045, ANCHO - 0.245, TRAV[1][0] - 0.045, 0.115)
riostra(0.125, TRAV[1][1] + 0.045, ANCHO - 0.245, TRAV[2][0] - 0.045, 0.115)

# La manilla, por las dos caras: placa larga con bocallave, cuello y palanca hacia la bisagra.
for cara_y, hacia in ((Y_FUERA, -1.0), (Y_DENTRO_TABLAS, 1.0)):
    tope = (Y_FUERA - SALE) if hacia < 0 else (Y_DENTRO + SALE)       # hasta dónde llega la palanca: lo mismo por las dos caras
    y_placa = cara_y + hacia * 0.005
    ya, yb = sorted((cara_y, y_placa))
    caja((X_MANILLA - 0.023, ya, Z_MANILLA - 0.145), (0.046, 0, 0), (0, yb - ya, 0), (0, 0, 0.225), HIERRO)
    # Cuello: de la placa a la palanca.
    y_cuello0, y_cuello1 = sorted((y_placa, tope - hacia * 0.008))
    cilindro((X_MANILLA, (y_cuello0 + y_cuello1) * 0.5, Z_MANILLA), (0, 1, 0), 0.011, y_cuello1 - y_cuello0, 8, R_ACERO)
    # Palanca: del eje hacia la bisagra, 12,5 cm, algo caída por el uso.
    yp0, yp1 = sorted((tope - hacia * 0.016, tope))
    caja((X_MANILLA - 0.125, yp0, Z_MANILLA - 0.012), (0.139, 0, 0), (0, yp1 - yp0, 0), (0, 0, 0.019), ACERO)
    caja((X_MANILLA - 0.125, yp0, Z_MANILLA - 0.020), (0.020, 0, 0), (0, yp1 - yp0, 0), (0, 0, 0.008), ACERO)   # el remate de la punta
    # Bocallave: un ojo negro sobre la placa.
    yo0, yo1 = sorted((y_placa, y_placa + hacia * 0.0015))
    caja((X_MANILLA - 0.005, yo0, Z_MANILLA - 0.105), (0.010, 0, 0), (0, yo1 - yo0, 0), (0, 0, 0.026), NEGRO)

# Tres pernios largos de forja por fuera (la hoja abre hacia fuera: los nudos quedan a la vista).
for zc in (0.26, 1.14, 2.02):
    caja((0.0, Y_FUERA - 0.005, zc - 0.021), (0.36, 0, 0), (0, 0.005, 0), (0, 0, 0.042), HIERRO)
    caja((0.36, Y_FUERA - 0.005, zc - 0.013), (0.05, 0, 0), (0, 0.005, 0), (0, 0, 0.026), HIERRO)       # la punta, más estrecha
    cilindro((0.013, Y_FUERA - 0.013, zc), (0, 0, 1), 0.012, 0.11, 8)
    for xt in (0.09, 0.20, 0.31):                                                                        # cabezas de clavo
        caja((xt - 0.007, Y_FUERA - 0.009, zc - 0.007), (0.014, 0, 0), (0, 0.004, 0), (0, 0, 0.014), HIERRO)

# Cerrojo de pasador por dentro, sobre las tablas: placa, dos puentes, pasador y pomo.
x0c = ANCHO - 0.215
caja((x0c, Y_DENTRO_TABLAS, Z_CERROJO - 0.026), (0.195, 0, 0), (0, 0.004, 0), (0, 0, 0.052), HIERRO)
for xp in (x0c + 0.022, x0c + 0.135):
    caja((xp, Y_DENTRO_TABLAS + 0.004, Z_CERROJO - 0.018), (0.028, 0, 0), (0, 0.020, 0), (0, 0, 0.036), HIERRO)
cilindro((x0c + 0.105, Y_DENTRO_TABLAS + 0.013, Z_CERROJO), (1, 0, 0), 0.0075, 0.20, 6)
cilindro((x0c + 0.085, Y_DENTRO_TABLAS + 0.034, Z_CERROJO), (0, 1, 0), 0.008, 0.026, 6)

me = bpy.data.meshes.new("Door_Tablas")
bm.to_mesh(me)
bm.free()
for p in me.polygons:
    p.use_smooth = False

# ---------------------------------------------------------------- Comprobaciones de la malla
co = np.array([list(v.co) for v in me.vertices])
mn, mx = co.min(0), co.max(0)
assert mn[0] >= -1e-6 and mx[0] <= ANCHO + 1e-6, "un herraje se sale del ancho de la hoja: %.4f a %.4f" % (mn[0], mx[0])
assert mn[2] >= -1e-6 and mx[2] <= ALTO + 1e-6, "un herraje se sale del alto de la hoja"
assert abs(mn[1] + mx[1]) < 1e-5, "los herrajes no sobresalen lo mismo por las dos caras: y de %.4f a %.4f" % (mn[1], mx[1])
assert abs(mx[1] - (GROSOR * 0.5 + SALE)) < 1e-5

# ---------------------------------------------------------------- Material, objetos y exportación
atlas = hacer_atlas()
mat = bpy.data.materials.new("Puerta_Guardabosques")
mat.use_nodes = True
bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
bsdf.inputs["Roughness"].default_value = 0.9
bsdf.inputs["Metallic"].default_value = 0.0
tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
tex.interpolation = "Closest"
mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
mat.node_tree.nodes.active = tex
me.materials.append(mat)

ob = bpy.data.objects.new("Door_Tablas", me)
bpy.context.scene.collection.objects.link(ob)
for nombre, lugar in (("M_Bisagra", (0, 0, 0)), ("M_Pomo", (ANCHO, 0, 0)), ("M_Alto", (0, 0, ALTO)), ("M_Fuera", (0, Y_FUERA, 0))):
    vacio = bpy.data.objects.new(nombre, None)
    vacio.empty_display_size = 0.05
    vacio.location = lugar
    vacio.parent = ob
    bpy.context.scene.collection.objects.link(vacio)

tris = sum(len(p.vertices) - 2 for p in me.polygons)
print("[puerta] hoja de %.3f x %.3f x %.3f m; con herrajes, y de %.3f a %.3f; %d triángulos, %d vértices"
      % (ANCHO, ALTO, GROSOR, mn[1], mx[1], tris, len(me.vertices)))

destino_png = os.path.join(SALIDA if SALIDA else (VISTAS or "/tmp"), NOMBRE + ".png")
os.makedirs(os.path.dirname(destino_png), exist_ok=True)
tex.image = guardar_png(atlas, destino_png)

if SALIDA:
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.gltf(filepath=os.path.join(SALIDA, NOMBRE + ".gltf"), export_format="GLTF_SEPARATE",
                              use_selection=True, export_yup=True, export_apply=False, export_image_format="AUTO",
                              export_keep_originals=True)
    print("[puerta] exportada en", SALIDA)

# ---------------------------------------------------------------- Vistas de comprobación (opcional)
if VISTAS:
    os.makedirs(VISTAS, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.display.shading.show_cavity = True
    sc.display.shading.show_backface_culling = True       # si una cara mirase hacia dentro, se vería el hueco
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 420, 760
    sc.world = bpy.data.worlds.new("mundo")
    sc.world.color = (0.30, 0.30, 0.32)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    c = Vector((ANCHO * 0.5, 0.0, ALTO * 0.5))
    tomas = [("fuera", Vector((0, -1, 0)), "ORTHO", 2.5, c), ("dentro", Vector((0, 1, 0)), "ORTHO", 2.5, c),
             ("fuera_3_4", Vector((0.55, -1, 0.12)), "ORTHO", 2.6, c), ("dentro_3_4", Vector((-0.55, 1, 0.12)), "ORTHO", 2.6, c),
             ("manilla_fuera", Vector((-0.5, -1, 0.25)), "ORTHO", 0.5, Vector((X_MANILLA - 0.04, 0, Z_MANILLA))),
             ("manilla_dentro", Vector((0.5, 1, 0.25)), "ORTHO", 0.7, Vector((X_MANILLA - 0.06, 0, Z_MANILLA + 0.2))),
             ("canto", Vector((1, 0, 0)), "ORTHO", 0.5, Vector((ANCHO, 0, Z_MANILLA)))]
    for nombre, d, tipo, escala, centro in tomas:
        cam.data.type = tipo
        cam.data.ortho_scale = escala
        cam.location = centro + d.normalized() * 6.0
        cam.rotation_euler = (centro - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(VISTAS, "puerta_%s.png" % nombre)
        bpy.ops.render.render(write_still=True)
    print("[puerta] vistas en", VISTAS)
