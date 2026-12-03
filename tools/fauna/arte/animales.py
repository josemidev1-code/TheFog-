"""Los animales, postura a postura. Coordenadas en el lienzo de 128 × 96, mirando a la derecha, pezuñas en y = 90."""
from siluetas import suave, miembro, pezuna


def mover(pts, dx=0, dy=0):
    return [(x + dx, y + dy) for x, y in pts]


# ------------------------------------------------------------------ corzo

def corzo(p):
    partes = []
    if p == 3:
        # Salto: el cuerpo estirado y algo inclinado hacia arriba, las manos recogidas, las patas de atrás empujando.
        cuerpo = [(78, 44), (64, 45), (50, 48), (40, 50), (33, 54), (31, 60), (35, 64), (46, 63), (60, 60), (72, 57), (82, 54), (86, 48)]
        cuello = [(75, 46), (82, 39.5), (88.5, 33.5), (94.5, 33.5), (91, 42), (86.5, 52.5), (78.5, 53)]
        cabeza = [(87, 31.5), (91, 28), (95, 28.2), (99.5, 31), (104, 34.5), (102.5, 38), (96.5, 38.8), (90.5, 37.5)]
        partes += [suave(cuerpo), suave(cuello), suave(cabeza)]
        partes += [suave([(89.5, 30.5), (85.5, 24), (85, 19), (88.5, 22), (92.5, 29)]), suave([(92, 29.2), (91.5, 22), (94.5, 18), (95.5, 24), (94.5, 29.8)])]
        partes += [miembro([(92.5, 29), (93, 22.5), (92, 17)], [1.6, 1.1, 0.5]), miembro([(94.5, 29), (96, 22.5), (96.5, 17)], [1.6, 1.1, 0.5])]
        partes += [miembro([(80, 54), (88, 58), (92, 62), (88, 66)], [6, 4, 2.6, 2])]          # mano recogida
        partes += [miembro([(76, 56), (83, 62), (86, 67), (82, 70)], [5.5, 3.8, 2.4, 1.9])]
        partes += [miembro([(38, 55), (30, 63), (22, 70), (14, 76)], [12, 7, 3.2, 2.2])]       # patas de atrás, estiradas
        partes += [miembro([(44, 56), (37, 66), (30, 74), (22, 82)], [10, 6, 3, 2.1])]
        return partes
    alerta = p == 2
    cuerpo = [(74, 51), (61, 52.5), (49, 52), (39, 49.5), (33.5, 50.5), (30.5, 55), (30.8, 62), (34.5, 67.5), (46, 69.5), (60, 70), (72, 69.5), (80.5, 68), (86, 62), (85.5, 55)]
    partes.append((suave(cuerpo), 0, -5))
    if alerta:
        # La cabeza alta y vuelta hacia quien mira: cuello recto, la cara de frente, las dos orejas abiertas.
        partes.append((suave([(72, 53), (78, 45), (84, 36.5), (91, 34.5), (92, 43), (88.5, 53), (86.5, 59), (78, 59)]), 0, -5))
        partes.append((suave([(84.5, 28.5), (88.5, 25.5), (92.5, 26.5), (94.5, 31), (93.5, 37), (90.5, 41), (87.5, 41), (84.5, 37), (83.5, 32.5)]), 0, -5))
        partes.append((suave([(85.5, 28.5), (79, 24), (75, 23.5), (79, 28), (85, 31.5)]), 0, -5))
        partes.append((suave([(92.5, 27.5), (99, 23), (103, 22.5), (99, 27), (93.5, 31.5)]), 0, -5))
        partes.append((miembro([(87.5, 26.5), (86.5, 20), (84.5, 15)], [1.7, 1.2, 0.5]), 0, -5))
        partes.append((miembro([(86.6, 20.5), (84.5, 19.5)], [0.9, 0.5]), 0, -5))
        partes.append((miembro([(90.5, 26.5), (91.5, 20), (93.5, 15)], [1.7, 1.2, 0.5]), 0, -5))
        partes.append((miembro([(91.4, 20.5), (93.5, 19.5)], [0.9, 0.5]), 0, -5))
    else:
        partes.append((suave([(72, 52), (79, 45), (86, 38.5), (91.5, 36), (96.5, 40), (92, 47.5), (88, 58), (78, 59)]), 0, -5))
        partes.append((suave([(88.5, 34.5), (92.5, 31), (96.5, 31.2), (101, 33.8), (105.5, 37.2), (104.4, 40.8), (98.5, 42), (92.5, 41)]), 0, -5))
        partes.append((suave([(91.5, 33.5), (87.5, 27), (86.8, 22), (90.5, 25), (94.5, 31.5)]), 0, -5))
        partes.append((suave([(93.8, 32), (93.2, 25), (96.2, 21), (97.3, 27), (96.5, 32.5)]), 0, -5))
        partes.append((miembro([(94.5, 31.5), (94.8, 25), (93.6, 19.5)], [1.7, 1.2, 0.5]), 0, -5))
        partes.append((miembro([(94.7, 25.8), (96.8, 23.6)], [1, 0.5]), 0, -5))
        partes.append((miembro([(96.4, 31.6), (97.8, 25), (98.2, 19.5)], [1.7, 1.2, 0.5]), 0, -5))
    # Patas: las manos casi rectas (codo, rodilla, caña); las de atrás con el corvejón hacia atrás.
    s = {0: 1, 1: -1, 2: 0}[p]
    partes.append(miembro([(82, 57), (82, 67), (81.5 + s, 77), (82.5 + 2 * s, 85), (83 + 2.5 * s, 88.6)], [7, 5, 3.3, 2.2, 2.1]))
    partes.append(miembro([(78, 58), (77, 68), (76 - s, 78), (75 - 2.5 * s, 85), (74.5 - 3 * s, 88.6)], [6, 4.4, 3.1, 2.1, 2]))
    partes.append(miembro([(37, 51), (42.5, 62), (38.5 - s, 74), (39 - 1.5 * s, 82), (40 - 2 * s, 88.6)], [12, 8, 3.5, 2.3, 2.1]))
    partes.append(miembro([(43, 52), (48, 63), (44.5 + s, 74.5), (46 + 2 * s, 82), (47.5 + 2.5 * s, 88.6)], [10, 7, 3.3, 2.2, 2]))
    for x in (83 + 2.5 * s, 74.5 - 3 * s, 40 - 2 * s, 47.5 + 2.5 * s):
        partes.append(pezuna(x, 90, 2.6, 2.0))
    return partes


# ------------------------------------------------------------------ jabalí

def jabali(p):
    partes = []
    hoza = p <= 1
    u = -1.2 if p == 3 else 0
    cuerpo = [(28, 52), (36, 49), (50, 46), (64, 43), (76, 40), (84, 44), (88, 52), (86, 62), (82, 74), (72, 76.5), (58, 76), (44, 75.5), (32, 74), (26, 69), (24, 61)]
    partes.append(suave(mover(cuerpo, 0, u)))
    # La crin: una cresta de pelo hirsuto e irregular sobre la cruz y el cuello, no una sierra.
    import random as _r
    rr = _r.Random(7 + p)
    arriba = []
    for i in range(15):
        x = 54 + i * 2.1
        base = 46.3 - (x - 54) * 0.19 if x < 80 else 41.3 + (x - 80) * 0.9
        arriba.append((x, base - 1.2 - rr.uniform(0.4, 2.4) * (1.0 if 3 <= i <= 11 else 0.55) + u))
    abajo = [(86, 46 + u), (76, 44.5 + u), (64, 47 + u), (54, 49.5 + u)]
    partes.append(suave(arriba + abajo, t=0.35))
    if hoza:
        m = 0 if p == 0 else 1.5
        cab = [(80, 44), (88, 48), (95, 58), (101 + m, 70), (104 + m, 79), (106 + m, 85), (104 + m, 88.5), (99 + m, 88), (96 + m, 82), (88, 76), (82, 70)]
        partes.append(suave(cab))
        partes.append(suave([(87, 50), (85, 42), (88, 41.5), (91, 49)]))       # oreja
        partes.append(miembro([(100 + m, 84), (103 + m, 81.5)], [1.4, 0.7]))   # el colmillo
    else:
        cab = [(80, 42 + u), (89, 46 + u), (96, 54 + u), (104, 62 + u), (109, 67 + u), (109.5, 72 + u), (105, 74.5 + u), (96, 74 + u), (88, 72 + u), (82, 66 + u)]
        partes.append(suave(cab))
        partes.append(suave([(88, 48 + u), (86, 40 + u), (89, 39.5 + u), (92, 47 + u)]))
        partes.append(miembro([(103, 72 + u), (106, 69.5 + u)], [1.4, 0.7]))
    partes.append(miembro([(25, 55 + u), (21.5, 61 + u), (20.5, 67 + u)], [2.2, 1.5, 1.1]))   # el rabo
    partes.append(suave([(19, 66 + u), (22, 66 + u), (21.5, 70.5 + u), (19.5, 70.5 + u)]))   # su pincel
    s = {0: 0.25, 1: -0.25, 2: 1, 3: -1}[p]
    partes.append(miembro([(80, 70), (81 + s, 79), (81.5 + 2.5 * s, 85), (82 + 3 * s, 88.6)], [8.5, 5.2, 3.6, 3.2]))
    partes.append(miembro([(74, 71), (73 - s, 79), (72 - 2.5 * s, 85), (71.5 - 3 * s, 88.6)], [7.5, 4.8, 3.4, 3]))
    partes.append(miembro([(33, 67), (37, 75), (35 - s, 81), (35.5 - 2.5 * s, 88.6)], [12, 6.4, 3.6, 3.2]))
    partes.append(miembro([(40, 69), (44, 76), (42.5 + s, 82), (43.5 + 3 * s, 88.6)], [10, 5.8, 3.4, 3]))
    for x in (82 + 3 * s, 71.5 - 3 * s, 35.5 - 2.5 * s, 43.5 + 3 * s):
        partes.append(pezuna(x, 90, 3.6, 2.4))
    return partes



# ------------------------------------------------------------------ zorro: corre (estirado, recogido)

def zorro(p):
    partes = []
    est = p == 0
    u = 0 if est else -1.5      # recogido, el lomo se arquea
    lomo = [(82, 58), (70, 58.5 + u), (58, 58.6 + u), (46, 58.6 + u * 0.5), (39, 60), (36, 64), (37.5, 68.5), (44, 70.6), (54, 70.4), (64, 70.8), (75, 71.4), (84, 69), (87.5, 63.5)]
    partes.append(suave(lomo))
    partes.append(suave([(79, 59), (85.5, 53.5), (91.5, 51), (95, 54.5), (91.5, 61.5), (88, 69), (80, 70)]))       # cuello y pecho
    partes.append(suave([(89, 50.2), (93, 47.2), (97, 47.6), (101, 50.6), (109.5, 54.2), (108, 56.6), (100, 57.6), (92.8, 57)]))
    partes.append(suave([(90.6, 49), (89.2, 39.8), (94.6, 47.6)], t=0.25))                                          # las orejas, grandes
    partes.append(suave([(94.2, 47.6), (96.8, 39.2), (98.8, 48.8)], t=0.25))
    # La cola: gruesa, casi tan larga como el cuerpo, flotando detrás al correr.
    cola = [(39, 61), (31, 62), (23, 63.8), (15, 66), (8.5, 68.5)] if est else [(39, 62), (31, 65), (23.5, 68), (16, 70), (10, 71)]
    partes.append(miembro(cola, [6.5, 9.5, 10.5, 9, 4]))
    if est:      # galope estirado: manos adelante, patas atrás
        patas = [[(83, 67), (89, 74), (95, 80.5), (101, 86)], [(79, 68), (84.5, 76), (89, 82.5), (93.5, 88.6)],
                 [(43, 65), (36, 71.5), (30, 78.5), (24, 84)], [(48, 66), (41.5, 74), (35.5, 81.5), (29.5, 88.6)]]
        anchos = [[7, 4.6, 3, 2.6], [7, 4.6, 3, 2.6], [11, 6, 3.4, 2.6], [11, 6, 3.4, 2.6]]
    else:        # recogido: las cuatro bajo el cuerpo
        patas = [[(83, 67), (81, 75), (76.5, 82), (72, 88.6)], [(79, 68), (76, 76), (71, 82), (67, 86.5)],
                 [(43, 65), (50.5, 72.5), (56, 80), (61, 88.6)], [(48, 66), (55, 73), (60.5, 79.5), (65.5, 84.5)]]
        anchos = [[7, 4.6, 3, 2.6], [7, 4.6, 3, 2.6], [11, 6, 3.4, 2.6], [11, 6, 3.4, 2.6]]
    for pt, an in zip(patas, anchos):
        partes.append(miembro(pt, an))
    return partes


# ------------------------------------------------------------------ lobo: mira de frente, mira de perfil, anda A, anda B

def lobo(p):
    partes = []
    partes.append(suave([(76, 50), (62, 51.5), (48, 52.5), (38.5, 52.5), (32.5, 55.5), (31.5, 61.5), (35.5, 66.5), (46, 67.4), (58, 67.6), (70, 68.2), (80, 67.4), (86, 61.5), (85.5, 54)]))
    for i, (x, y) in enumerate([(66, 51), (70, 50.3), (74, 49.6), (78, 49.4)]):   # el pelo de la cruz, algo erizado
        partes.append(suave([(x - 2, y + 1), (x, y - 2.2 - (i % 2) * 0.8), (x + 2, y + 1)], t=0.3))
    partes.append(suave([(74, 51), (81.5, 44.5), (89.5, 40.5), (95.5, 43.5), (92, 51.5), (87.5, 61), (78, 61)]))
    if p == 0:   # la cara de frente: cráneo ancho, orejas cortas a los lados, el hocico largo bajando hacia quien mira
        partes.append(suave([(87.5, 37), (91, 34.5), (96, 34.5), (99.5, 37), (99, 42), (96.6, 46.5), (95, 50.6), (92, 50.6), (90.4, 46.5), (88, 42)]))
        partes.append(suave([(88, 38.6), (86.4, 30.4), (91.6, 35.4)], t=0.3))
        partes.append(suave([(95.4, 35.4), (100.6, 30.4), (99, 38.6)], t=0.3))
    else:
        partes.append(suave([(88.5, 39), (92.8, 35.4), (97, 36.2), (101.5, 39), (108.5, 42.4), (107.2, 46.2), (100.5, 47.6), (93.4, 47)]))
        partes.append(suave([(90.6, 37.8), (89.4, 29.2), (94, 35.4)], t=0.25))
        partes.append(suave([(93.6, 36.2), (94.2, 28.4), (97.6, 35.6)], t=0.25))
    partes.append(miembro([(34, 56), (31, 62), (29.6, 69), (30, 76.5)], [5.5, 7.5, 7.2, 5]))   # la cola, colgando hasta el corvejón
    s = {0: 0, 1: 0, 2: 1, 3: -1}[p]
    partes.append(miembro([(81, 63), (81.5, 72), (81 + s, 80.5), (82 + 2.5 * s, 88.6)], [8.5, 6, 4.4, 3.8]))
    partes.append(miembro([(76.5, 64), (76, 73), (75.5 - s, 81), (75 - 2.5 * s, 88.6)], [7.6, 5.4, 4, 3.6]))
    partes.append(miembro([(37, 59), (42.5, 69), (38.5 - s, 77.5), (38.5 - 2.5 * s, 88.6)], [13, 8, 4.4, 3.6]))
    partes.append(miembro([(43, 60), (48.5, 70), (45 + s, 78.5), (46 + 2.5 * s, 88.6)], [11, 7, 4, 3.4]))
    for x in (82 + 2.5 * s, 75 - 2.5 * s, 38.5 - 2.5 * s, 46 + 2.5 * s):
        partes.append(suave([(x - 2.4, 87.4), (x + 1.8, 87.4), (x + 3.4, 90), (x - 2.4, 90)]))
    return partes


# ------------------------------------------------------------------ búho real, posado: de frente, cabeza vuelta

def buho(p):
    partes = []
    # Hombros anchos y el cuerpo estrechándose hacia la cola: las alas plegadas lo hacen un escudo, no un huevo.
    partes.append(suave([(64, 42), (73, 43.6), (77.6, 49.5), (78.2, 60), (75.8, 71), (71.2, 80), (66.4, 86.4), (61.6, 86.4), (56.8, 80), (52.2, 71), (49.8, 60), (50.4, 49.5), (55, 43.6)]))
    partes.append(suave([(61, 85), (67, 85), (66.4, 91), (61.6, 91)]))                     # la cola asoma por debajo
    partes.append(suave([(57.4, 86.4), (61, 86.4), (61, 90), (56.6, 90)]))                # las garras
    partes.append(suave([(67, 86.4), (70.6, 86.4), (71.4, 90), (67, 90)]))
    if p == 0:
        partes.append(suave([(53.6, 30), (58, 27), (64, 26.4), (70, 27), (74.4, 30), (76, 36), (73, 42), (64, 44.4), (55, 42), (52, 36)]))
        partes.append(suave([(56.4, 29.6), (49.6, 21.4), (51.4, 21.2), (59.2, 27.4)], t=0.2))            # los penachos, abiertos hacia fuera
        partes.append(suave([(68.8, 27.4), (76.6, 21.2), (78.4, 21.4), (71.6, 29.6)], t=0.2))
    else:        # la cabeza vuelta: el pico asoma de lado y los penachos se desplazan
        partes.append(suave([(54, 30), (60, 26.6), (67, 26.4), (73, 29), (76, 33.4), (78.8, 36), (76, 38.6), (72.6, 42), (64, 44.4), (55, 42), (52, 36)]))
        partes.append(suave([(57.6, 28.6), (54, 19.6), (55.8, 19.4), (61.4, 27)], t=0.2))
        partes.append(suave([(67.4, 27), (72.8, 19.6), (74.4, 20), (71.6, 28.8)], t=0.2))
    return partes


# ------------------------------------------------------------------ cuervos: alas arriba, alas abajo

def _plumas(bases, puntas, anchos=(3, 2.3, 0.9)):
    """Las primarias abiertas como dedos al final del ala."""
    out = []
    for (bx, by), (tx, ty) in zip(bases, puntas):
        out.append(miembro([(bx, by), ((bx * 0.45 + tx * 0.55), (by * 0.45 + ty * 0.55)), (tx, ty)], list(anchos)))
    return out


def cuervo(p):
    partes = []
    partes.append(suave([(36, 51), (48, 47.8), (68, 47), (80, 48.4), (87, 50.6), (80, 55.6), (68, 57.4), (48, 57.6), (36, 56.4)]))    # cuerpo
    partes.append(suave([(83, 48.6), (88, 46.6), (92.5, 47.8), (94.5, 51), (92, 54.4), (85.5, 55.4)]))                # cabeza
    partes.append(suave([(92, 48.6), (101, 51.2), (92, 53.4)], t=0.3))                                                # el pico, grueso
    partes.append(suave([(44, 50.6), (34, 49), (28, 50), (26.4, 53.6), (28, 57.4), (34, 58.4), (44, 56.6)]))         # la cola, abanico corto
    # El ala del cuervo es ancha y acaba en cinco primarias cortas y abiertas; la del fondo queda tapada.
    if p == 0:   # alas arriba
        partes.append(suave([(74, 49), (72.6, 40), (69.6, 31), (66.6, 24), (61, 20.6), (53, 20.4), (47.6, 22.6), (47, 30), (49, 40), (52, 49)]))
        partes += _plumas([(48.6, 22.4), (52.4, 20.8), (56.4, 20.2), (60.4, 20.4), (64.4, 22)],
                          [(42.6, 12.6), (47.6, 10.4), (53, 9.4), (58.6, 9.8), (64, 12)], (5, 4, 1.6))
    else:        # alas abajo, al final de la batida
        partes.append(suave([(74, 55.4), (71.6, 64), (68, 72), (64.6, 77.4), (58, 79), (50.4, 77.4), (48, 71), (50, 63), (52.6, 55.4)]))
        partes += _plumas([(49.6, 76.4), (53.4, 78.2), (57.4, 78.8), (61.2, 78.2), (64.4, 76.6)],
                          [(43, 85.4), (47.6, 88.4), (53, 89.8), (58.6, 89.6), (63.6, 87.4)], (5, 4, 1.6))
    return partes


ANIMALES = {"corzo": (corzo, 4), "jabali": (jabali, 4), "zorro": (zorro, 2), "lobo": (lobo, 4), "buho": (buho, 2), "cuervos": (cuervo, 2)}
