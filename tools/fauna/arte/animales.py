"""Los animales, postura a postura. Coordenadas en el lienzo de 128 × 96, mirando a la derecha, pezuñas en y = 90.

Segunda pasada (3/12/2026): proporciones sacadas de la anatomía de cada especie (cruz, grupa, largo de patas respecto
a la alzada, corvejón hacia atrás), cabezas con su forma propia (el corzo de cuña corta y orejas grandes, el jabalí de
cuña larga con el disco, el lobo de cráneo ancho y hocico largo), el búho real sin cuello y con penachos de pluma, y
los cuervos vistos desde abajo con las alas abiertas, que es como se ven pasar por encima.
"""
import math
from siluetas import suave, miembro, pezuna


def mover(pts, dx=0, dy=0):
    return [(x + dx, y + dy) for x, y in pts]


def elipse(cx, cy, rx, ry, n=14, giro=0.0):
    c, s = math.cos(giro), math.sin(giro)
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = rx * math.cos(a), ry * math.sin(a)
        pts.append((cx + x * c - y * s, cy + x * s + y * c))
    return suave(pts)


def pata_delantera(hombro, codo, rodilla, menudillo, suelo, anchos):
    """Mano: antebrazo, rodilla (carpo) y caña casi rectos."""
    return miembro([hombro, codo, rodilla, menudillo, suelo], anchos)


def pata_trasera(cadera, babilla, corvejon, menudillo, suelo, anchos):
    """Pata de atrás: muslo grueso, el corvejón apuntando hacia atrás y la caña bajando hacia delante."""
    return miembro([cadera, babilla, corvejon, menudillo, suelo], anchos)


# ------------------------------------------------------------------ corzo: anda A, anda B, alerta, salto

def _corzo_cabeza(partes, alerta, dy=0):
    if alerta:
        # Cuello más vertical, la cabeza alta y medio vuelta hacia quien mira: se le ven las dos orejas abiertas.
        partes.append(suave(mover([(75, 52), (80, 43), (86, 33), (92, 30), (95, 35), (93, 45), (90, 55), (82, 60)], 0, dy)))
        partes.append(suave(mover([(86.5, 29), (90, 25.5), (94.5, 25.8), (97.5, 29.5), (98.5, 34), (96.8, 38.5), (93.5, 40), (90, 38), (87.5, 34)], 0, dy)))
        partes.append(suave(mover([(88, 28.5), (82, 23.5), (78.5, 23.2), (81, 27.5), (87, 31.5)], 0, dy)))      # oreja izquierda
        partes.append(suave(mover([(96, 28), (101.5, 22.8), (105, 22.8), (102, 27.5), (97, 31.5)], 0, dy)))     # oreja derecha
        # Las cuernas cortas del macho, de tres puntas, vistas casi de frente: dos varas que se abren un poco.
        partes.append(miembro(mover([(90.5, 26.5), (89.5, 20), (87.8, 13.5)], 0, dy), [1.9, 1.3, 0.6]))
        partes.append(miembro(mover([(89.5, 20.5), (86.8, 19.6)], 0, dy), [1.0, 0.5]))
        partes.append(miembro(mover([(88.6, 16), (90.2, 14.2)], 0, dy), [0.8, 0.4]))
        partes.append(miembro(mover([(94, 26.5), (95.2, 20), (97, 13.5)], 0, dy), [1.9, 1.3, 0.6]))
        partes.append(miembro(mover([(95.2, 20.5), (97.8, 19.6)], 0, dy), [1.0, 0.5]))
        partes.append(miembro(mover([(96.2, 16), (94.6, 14.2)], 0, dy), [0.8, 0.4]))
        return
    # De perfil: cuello grueso y algo inclinado; cabeza de cuña corta, frente recta, hocico romo.
    partes.append(suave(mover([(74, 52), (80, 45.5), (86, 38.5), (91, 34.5), (96, 37.5), (95, 43), (91, 52), (88, 59.5), (79, 60)], 0, dy)))
    partes.append(suave(mover([(89, 34), (92.5, 30.6), (97, 30.4), (101, 32.6), (105.6, 35.8), (106.4, 38.4), (103.6, 40.2), (98, 40.6), (93, 40)], 0, dy)))
    partes.append(suave(mover([(91.2, 32.6), (86.2, 26.2), (84.6, 22.2), (88.6, 24.4), (94, 31.2)], 0, dy)))    # oreja, grande y hacia atrás
    partes.append(miembro(mover([(95, 30.6), (94.6, 24), (93, 17.6)], 0, dy), [2.0, 1.3, 0.6]))              # cuerna
    partes.append(miembro(mover([(94.7, 25), (97.6, 22.6)], 0, dy), [1.1, 0.5]))                              # punta de delante
    partes.append(miembro(mover([(93.6, 20), (91.4, 18.2)], 0, dy), [0.9, 0.4]))                              # punta de atrás


def corzo(p):
    partes = []
    if p == 3:
        # Salto: todo el cuerpo estirado y subiendo; manos recogidas bajo el pecho, patas de atrás estiradas empujando.
        partes.append(suave([(80, 41), (66, 43), (52, 45.5), (40, 46), (32, 49.5), (29.5, 56), (33, 61.5), (44, 61.5), (58, 59.5), (71, 56.5), (82, 53.5), (88, 47)]))
        partes.append(suave([(78, 43.5), (84, 36), (90, 30), (95, 31), (93, 39), (89.5, 49.5), (82, 51)]))
        partes.append(suave([(88.5, 28.6), (92, 25.4), (96.4, 25.4), (100.4, 28), (104.6, 31.6), (104.6, 34.4), (101.4, 35.6), (96, 35.4), (91.4, 34.6)]))
        partes.append(suave([(90.6, 27.4), (84.2, 22.4), (82, 19), (86.8, 20.6), (93.4, 26.2)]))
        partes.append(miembro([(94.4, 25.6), (93.2, 19.4), (90.8, 13.6)], [1.9, 1.2, 0.5]))
        partes.append(miembro([(93.6, 20.2), (96.4, 17.6)], [1.0, 0.5]))
        partes.append(miembro([(83, 53), (88.5, 58.5), (93, 61), (90.5, 65.5), (88, 67)], [6.5, 4, 2.6, 2.1, 1.9]))     # manos recogidas
        partes.append(miembro([(78, 55), (82, 61), (86.5, 64.5), (83, 68.5), (80.5, 70)], [6, 3.8, 2.5, 2, 1.8]))
        partes.append(miembro([(36, 51), (30, 58), (22.5, 64), (15, 69.5), (9, 73)], [15, 8, 3.4, 2.4, 2]))           # patas de atrás estiradas
        partes.append(miembro([(42, 53), (36, 61), (28.5, 68), (21, 74.5), (15.5, 78.5)], [12, 6.5, 3.2, 2.3, 1.9]))
        return partes
    alerta = p == 2
    # Tronco: corto y hondo; la grupa redonda queda algo más alta que la cruz (el corzo «va cuesta abajo»).
    partes.append(suave([(76, 50.5), (64, 52), (52, 51.2), (42, 48.2), (35, 48.6), (30.4, 53), (29.6, 60), (32.6, 66.4), (40, 69.2), (52, 70), (64, 70.2), (74, 69.4), (82, 66.6), (86.6, 60.4), (85.6, 54)]))
    _corzo_cabeza(partes, alerta)
    # Patas finas, con la rodilla marcada delante y el corvejón detrás. s: el paso (0 parado, ±1 andando).
    s = {0: 1.0, 1: -1.0, 2: 0.0}[p]
    partes.append(pata_delantera((81, 60), (81.5, 69), (82 + 1.6 * s, 77.5), (82.6 + 3.2 * s, 85.6), (83 + 3.6 * s, 88.8), [8, 5.2, 3.2, 2.1, 2.0]))
    partes.append(pata_delantera((76, 61), (76, 70), (75.4 - 1.2 * s, 78), (74.8 - 2.6 * s, 85.6), (74.6 - 3 * s, 88.8), [7, 4.6, 3.0, 2.0, 1.9]))
    partes.append(pata_trasera((36, 57), (39.5, 66), (35 - 1.6 * s, 75.6), (35.8 - 2.2 * s, 85.6), (36.8 - 2.4 * s, 88.8), [16, 8.5, 3.6, 2.2, 2.0]))
    partes.append(pata_trasera((42, 58), (45, 67), (41.4 + 1.6 * s, 76), (42.6 + 3 * s, 85.6), (43.6 + 3.4 * s, 88.8), [13, 7.5, 3.4, 2.1, 1.9]))
    for x in (83 + 3.6 * s, 74.6 - 3 * s, 36.8 - 2.4 * s, 43.6 + 3.4 * s):
        partes.append(pezuna(x, 90, 2.5, 2.0))
    return partes


# ------------------------------------------------------------------ jabalí: hoza A, hoza B, anda A, anda B

def jabali(p):
    partes = []
    hoza = p <= 1
    u = -0.8 if p == 3 else 0.0
    # Todo el peso delante: la cruz alta y peluda, el lomo cayendo hacia una grupa pequeña, el vientre hondo.
    cuerpo = [(26, 56), (31, 51), (42, 48), (54, 45), (66, 41.5), (76, 39), (84, 42), (89, 50), (88, 61), (84, 71), (76, 75.4), (62, 75.8), (48, 75), (36, 73.4), (28, 69.6), (24.6, 63)]
    partes.append(suave(mover(cuerpo, 0, u)))
    # La crin: una cresta de cerdas que abulta la cruz; el borde, a mechones desiguales echados hacia atrás.
    import random as _r
    rr = _r.Random(13 + p)
    cresta = []
    for i in range(9):
        x = 50 + i * 4.0
        base = 47.2 - (x - 50) * 0.24 + u
        alto = (1.6 + rr.uniform(0, 1.4)) * (1.0 if 2 <= i <= 6 else 0.5)
        cresta += [(x - 1.6, base - alto * 0.55), (x - 0.6, base - alto)]
    partes.append(suave(cresta + [(87, 45 + u), (78, 44 + u), (62, 48 + u), (50, 50.4 + u)], t=0.4))
    if hoza:
        m = 0.0 if p == 0 else 1.6
        # La cabeza baja hasta el suelo: cuña larga, la frente recta y el disco del hocico hozando.
        cab = [(78, 41), (86.5, 44.5), (93, 52), (99 + m, 63), (103.5 + m, 74), (106.5 + m, 82.5), (107 + m, 87.4), (103.4 + m, 89), (99.4 + m, 87.4), (95.6 + m, 80.4), (89, 74), (82, 68)]
        partes.append(suave(cab))
        partes.append(suave([(85.6, 46.6), (84.2, 39.6), (86.4, 37.8), (90.8, 45)], t=0.35))                       # oreja, pequeña y tiesa
        partes.append(miembro([(101.4 + m, 82.6), (104.4 + m, 79.6), (104.8 + m, 77.8)], [1.6, 1.0, 0.5]))       # colmillo
    else:
        cab = [(78, 40 + u), (87, 44 + u), (95, 51 + u), (103, 58.6 + u), (110, 63.6 + u), (112, 66.6 + u), (111.4, 70.8 + u), (107.6, 72 + u), (98, 71.4 + u), (89, 69.6 + u), (82, 64 + u)]
        partes.append(suave(cab))
        partes.append(suave([(86, 46 + u), (84.8, 38.6 + u), (87.2, 36.8 + u), (91, 44.4 + u)], t=0.35))
        partes.append(miembro([(105.4, 70.4 + u), (108.4, 67.4 + u), (108.4, 65.4 + u)], [1.6, 1.0, 0.5]))
    partes.append(miembro(mover([(25.6, 57), (22.4, 62), (21.6, 68)], 0, u), [2.0, 1.4, 1.0]))               # el rabo
    partes.append(suave(mover([(20, 67), (23, 67), (22.6, 71.6), (20.4, 71.6)], 0, u)))                       # su borla
    # Patas cortas: brazo grueso metido en el cuerpo y una caña fina hasta la pezuña.
    s = {0: 0.3, 1: -0.3, 2: 1.0, 3: -1.0}[p]
    partes.append(pata_delantera((80, 66), (80.6, 74), (81 + 1.4 * s, 80), (81.6 + 2.6 * s, 86), (82 + 3 * s, 88.8), [10, 6.4, 3.6, 2.8, 2.8]))
    partes.append(pata_delantera((74, 67), (74, 75), (73.4 - 1.2 * s, 81), (72.8 - 2.4 * s, 86), (72.4 - 2.8 * s, 88.8), [9, 5.8, 3.4, 2.6, 2.6]))
    partes.append(pata_trasera((33, 64), (36.6, 73), (33.6 - 1.6 * s, 80.4), (34.6 - 1.8 * s, 86), (35.2 - 2 * s, 88.8), [14, 7.4, 3.6, 2.8, 2.8]))
    partes.append(pata_trasera((40, 65), (43.4, 74), (40.6 + 1.8 * s, 81), (42 + 2.8 * s, 86), (42.8 + 3.2 * s, 88.8), [12, 6.8, 3.4, 2.6, 2.6]))
    for x in (82 + 3 * s, 72.4 - 2.8 * s, 35.2 - 2 * s, 42.8 + 3.2 * s):
        partes.append(pezuna(x, 90, 3.4, 2.3))
    return partes


# ------------------------------------------------------------------ zorro: trota A, trota B (cruza el claro)

def zorro(p):
    partes = []
    a = p == 0
    # Cuerpo largo y bajo, fino de cintura; el pecho algo más alto que la grupa.
    partes.append(suave([(82, 56.5), (70, 57.6), (58, 58.6), (47, 58.4), (40, 59.2), (35.6, 62.4), (35.8, 67.2), (40, 70.2), (50, 70.4), (60, 69.2), (70, 70), (79, 70.4), (85.6, 67.4), (88.4, 61.6)]))
    partes.append(suave([(80, 57.6), (86, 52.2), (92, 49.6), (95.6, 52.6), (92.6, 59.6), (89, 67.2), (81, 68)]))      # cuello y pecho
    # Cabeza: cráneo pequeño y un hocico largo y fino; orejas grandes, en punta, tiesas.
    partes.append(suave([(89.6, 49), (93.4, 46.2), (97.6, 46.6), (101.4, 49.2), (106.8, 51.6), (110.6, 53.2), (109.6, 54.8), (104, 55.6), (97.6, 56), (92.6, 55.2)]))
    partes.append(suave([(91, 48.2), (90.2, 38.2), (95.2, 46.8)], t=0.2))
    partes.append(suave([(94.4, 46.6), (97.2, 37.8), (99, 47.8)], t=0.2))
    # La cola: gruesa, casi tan larga como el cuerpo, baja y recta detrás.
    cola = [(38, 61.6), (30, 63.4), (22, 65.6), (14.6, 67.6), (8.6, 68.6)] if a else [(38, 61.6), (30, 63), (22, 64.6), (14.6, 66), (8.8, 66.4)]
    partes.append(miembro(cola, [5.5, 9.0, 10.2, 8.6, 3.6]))
    # Trote: manos y patas en diagonal; las patas finas y oscuras («calcetines»).
    s = 1.0 if a else -1.0
    partes.append(pata_delantera((83, 65), (83.4, 72), (84 + 3 * s, 79), (85 + 6 * s, 85.4), (85.6 + 7 * s, 88.4), [7.4, 4.8, 3.2, 2.6, 2.6]))
    partes.append(pata_delantera((78.4, 66), (78.4, 73), (77.6 - 2.6 * s, 80), (76.4 - 5 * s, 85.6), (76 - 5.6 * s, 88.6), [6.8, 4.4, 3.0, 2.5, 2.5]))
    partes.append(pata_trasera((40, 63), (45, 72), (40.6 - 3 * s, 79.6), (40.8 - 5.6 * s, 85.6), (41.2 - 6.4 * s, 88.6), [12, 7, 3.4, 2.6, 2.6]))
    partes.append(pata_trasera((45, 64), (50, 72.6), (46.4 + 3 * s, 80), (47.6 + 5.6 * s, 85.6), (48.2 + 6.2 * s, 88.4), [11, 6.6, 3.2, 2.5, 2.5]))
    return partes


# ------------------------------------------------------------------ lobo: mira de frente, parado, anda A, anda B

def lobo(p):
    partes = []
    # Largo y alto de patas, el pecho hondo y estrecho, la cintura recogida; la cabeza baja, a la altura del lomo.
    partes.append(suave([(78, 47.6), (66, 49.4), (54, 50.4), (42, 50.2), (34, 51.6), (29.6, 56), (30, 62), (34.4, 66), (44, 65.4), (56, 64.2), (66, 66.4), (76, 68.4), (84, 66.4), (88, 59), (86.8, 51.6)]))
    # El pelo largo de la cruz y la nuca: un abultado suave sobre los hombros, no una sierra.
    partes.append(suave([(66, 50.2), (72, 48), (78, 46.6), (83, 46.4), (86, 48.6), (84, 51.6), (73, 51.6)], t=0.45))
    baja = p >= 1
    if p == 0:
        # Parado mirando a quien le mira: el cuello alto, la cara de frente; cráneo ancho, orejas cortas, hocico hacia abajo.
        partes.append(suave([(76, 49), (82, 41.6), (88.6, 36.6), (95, 38), (95.4, 46), (92, 56), (88, 64), (80, 62)]))
        partes.append(suave([(86, 34.4), (90, 31.6), (96, 31.6), (100, 34.4), (100.2, 39.2), (97.6, 43.4), (96.2, 48.4), (93, 50), (89.8, 48.4), (88.4, 43.4), (85.8, 39.2)]))
        partes.append(suave([(86.6, 35.6), (84.8, 26.8), (90.6, 32.4)], t=0.25))
        partes.append(suave([(95.4, 32.4), (101.2, 26.8), (99.4, 35.6)], t=0.25))
    else:
        dy = 6.0 if baja and p >= 2 else 3.0
        # De perfil y con la cabeza baja: el cuello sale casi recto hacia delante.
        partes.append(suave([(76, 49), (84, 46), (92, 45 + dy), (98, 46.4 + dy), (97, 53.6 + dy), (92, 60 + dy * 0.5), (87, 65), (79, 62)]))
        partes.append(suave([(92.6, 43.6 + dy), (96.8, 40.6 + dy), (101, 41.4 + dy), (105, 44 + dy), (112, 47.4 + dy), (113.4, 49.6 + dy), (111.4, 51.6 + dy), (104.4, 52.8 + dy), (97.4, 52.4 + dy)]))
        partes.append(suave([(94.4, 42.6 + dy), (93.2, 34.6 + dy), (98, 41 + dy)], t=0.25))
        partes.append(suave([(97.4, 41.6 + dy), (98.4, 34 + dy), (101.6, 42 + dy)], t=0.25))
    # La cola, espesa, cuelga recta hasta el corvejón.
    partes.append(miembro([(33, 53.6), (29.4, 59), (27.6, 65.6), (27.2, 72), (27.8, 77.4)], [4.6, 6.4, 6.8, 5.4, 1.6]))
    s = {0: 0.0, 1: 0.0, 2: 1.0, 3: -1.0}[p]
    partes.append(pata_delantera((81, 60), (81.6, 70), (82 + 1.4 * s, 79), (82.8 + 2.8 * s, 86.4), (83.4 + 3.2 * s, 88.8), [9.5, 6.2, 4.0, 3.2, 3.2]))
    partes.append(pata_delantera((76, 61), (76, 71), (75.4 - 1.2 * s, 79.6), (74.8 - 2.4 * s, 86.4), (74.4 - 2.8 * s, 88.8), [8.5, 5.6, 3.8, 3.0, 3.0]))
    partes.append(pata_trasera((36, 57), (41, 67.2), (36.4 - 1.6 * s, 77), (37 - 2.2 * s, 86.4), (37.8 - 2.4 * s, 88.8), [15, 8.6, 4.2, 3.2, 3.2]))
    partes.append(pata_trasera((42, 58), (47, 68), (42.8 + 1.6 * s, 77.6), (43.8 + 3 * s, 86.4), (44.6 + 3.4 * s, 88.8), [13, 7.8, 4.0, 3.0, 3.0]))
    for x in (83.4 + 3.2 * s, 74.4 - 2.8 * s, 37.8 - 2.4 * s, 44.6 + 3.4 * s):   # manos de dedos, no pezuñas
        partes.append(suave([(x - 2.2, 87.2), (x + 1.6, 87.2), (x + 3.6, 89.2), (x + 3.2, 90.2), (x - 2.4, 90.2)]))
    return partes


# ------------------------------------------------------------------ búho real, posado en el poste: de frente, cabeza vuelta

def buho(p):
    partes = []
    # Sin cuello: la cabeza, ancha y de tapa casi plana, es un tercio del alto y se apoya en unos hombros igual de anchos;
    # las alas plegadas caen por los costados y el cuerpo se estrecha hacia una cola corta.
    partes.append(suave([(64, 40), (74.4, 40.6), (79.6, 44.6), (81.2, 52), (81, 61), (78.8, 70), (74.6, 78.4), (69.2, 84.4),
                         (64, 86.2), (58.8, 84.4), (53.4, 78.4), (49.2, 70), (47, 61), (46.8, 52), (48.4, 44.6), (53.6, 40.6)]))
    partes.append(suave([(60.4, 83.4), (67.6, 83.4), (66.8, 90.6), (61.2, 90.6)]))                 # la cola asoma por delante del poste
    for x in (57.2, 66.4):                                                                           # las garras, agarradas al canto
        partes.append(suave([(x, 85), (x + 4.4, 85), (x + 5, 88.2), (x + 4, 90.2), (x + 0.4, 90.2), (x - 0.6, 88.2)]))
    if p == 0:
        # La cabeza de frente: ancha, con las mejillas del disco facial y una muesca en medio de la frente.
        partes.append(suave([(64, 30.6), (69, 29.6), (74.6, 30.4), (78.4, 34), (79.6, 40), (78.6, 45.4), (74.6, 50), (64, 52),
                             (53.4, 50), (49.4, 45.4), (48.4, 40), (49.6, 34), (53.4, 30.4), (59, 29.6)]))
        # Los penachos: mechones de pluma en las esquinas de la frente, cortos, echados hacia fuera.
        partes.append(suave([(50.6, 34.6), (47.4, 28.6), (45.4, 23.4), (48.4, 25.2), (53.8, 30.2), (57.4, 31.4)], t=0.45))
        partes.append(suave([(70.6, 31.4), (74.2, 30.2), (79.6, 25.2), (82.6, 23.4), (80.6, 28.6), (77.4, 34.6)], t=0.45))
        partes.append(suave([(55, 30.6), (64, 31.6), (73, 30.6), (73, 34), (55, 34)]))
    else:
        # La cabeza girada casi de perfil hacia quien pasa: la cara plana, el pico ganchudo asomando, un penacho tras otro.
        partes.append(suave([(56, 32.6), (61.6, 29.8), (68.4, 29.8), (74, 32.4), (78, 36.6), (80.6, 41.4), (79.4, 46), (75.4, 50.6),
                             (66, 52.4), (56.4, 50.4), (51, 45.4), (50.4, 39), (52.6, 35)]))
        partes.append(suave([(79.6, 41.6), (83.6, 43.4), (82.8, 47.4), (80, 46.8)], t=0.3))       # el pico
        partes.append(suave([(56.4, 34), (53.6, 26.6), (53.4, 21.8), (56.4, 23.6), (60.6, 29.6), (61.4, 31.4)], t=0.4))
        partes.append(suave([(63, 30.6), (64.6, 24.6), (66.8, 21.2), (68.4, 23), (68.2, 28.4), (68, 30.8)], t=0.4))
    return partes


# ------------------------------------------------------------------ cuervos: vistos desde abajo, alas arriba, alas abajo

def _ala(raiz, borde_delante, borde_detras, punta_mano, puntas, anchos=(5.0, 3.8, 1.6)):
    """Un ala abierta vista desde abajo: brazo ancho y la mano acabada en primarias separadas como dedos."""
    partes = [suave([raiz] + borde_delante + [punta_mano[0], punta_mano[1]] + borde_detras[::-1] + [(raiz[0], raiz[1] + 5)])]
    (ax, ay), (bx, by) = punta_mano
    for i, (tx, ty) in enumerate(puntas):
        f = i / (len(puntas) - 1)
        x0, y0 = ax + (bx - ax) * f, ay + (by - ay) * f
        partes.append(miembro([(x0, y0), (x0 * 0.45 + tx * 0.55, y0 * 0.45 + ty * 0.55), (tx, ty)], list(anchos)))
    return partes


def _espejo(partes_fn, cx):
    """Las dos alas: la de la derecha, y la de la izquierda reflejada en x = cx."""
    der = partes_fn(lambda x: x)
    izq = partes_fn(lambda x: 2 * cx - x)
    return der + izq


def cuervo(p):
    partes = []
    cx = 64
    # Visto desde abajo según pasa: cuerpo robusto, la cabeza con el pico grueso asomando, cola en abanico redondeado.
    partes.append(elipse(cx, 52, 5.2, 10.5, 16))
    partes.append(elipse(cx, 41.4, 4.2, 4.6, 12))                                                    # cabeza
    partes.append(suave([(cx - 2, 38.6), (cx, 33.4), (cx + 2, 38.6)], t=0.3))                       # pico
    partes.append(suave([(cx - 3.6, 59), (cx - 7.6, 66.4), (cx - 6.4, 70.4), (cx - 2.6, 72), (cx, 72.4), (cx + 2.6, 72),
                         (cx + 6.4, 70.4), (cx + 7.6, 66.4), (cx + 3.6, 59)]))                      # cola
    def alas(m):
        if p == 0:
            # Alas arriba en una V abierta, las puntas algo vueltas hacia fuera.
            return _ala((m(cx + 3), 45), [(m(cx + 16), 38), (m(cx + 30), 30.4)], [(m(cx + 15), 53.6), (m(cx + 30), 46.4)],
                        [(m(cx + 39), 25.4), (m(cx + 41), 41.4)],
                        [(m(cx + 48.6), 20.4), (m(cx + 50.6), 25.6), (m(cx + 51.6), 31), (m(cx + 51), 36.4), (m(cx + 48.6), 41.4)])
        # Alas abajo, al final de la batida: el brazo recto y la mano caída, los dedos apuntando abajo.
        return _ala((m(cx + 3), 45.6), [(m(cx + 17), 43.6), (m(cx + 31), 45.6)], [(m(cx + 16), 58.6), (m(cx + 27), 61)],
                    [(m(cx + 39), 49.6), (m(cx + 34), 63.6)],
                    [(m(cx + 47.6), 58.4), (m(cx + 46.6), 63.6), (m(cx + 43.6), 68.4), (m(cx + 39.6), 71.4), (m(cx + 35.4), 72.6)])
    partes += _espejo(alas, cx)
    return partes


ANIMALES = {"corzo": (corzo, 4), "jabali": (jabali, 4), "zorro": (zorro, 2), "lobo": (lobo, 4), "buho": (buho, 2), "cuervos": (cuervo, 2)}
