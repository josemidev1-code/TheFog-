"""Escribe marcas_final.json: las marcas revisadas del esqueleto de Fred = las del primer ajuste + las correcciones de la revisión.

  blender -b --factory-startup -P hacer_marcas_final.py -- <marcas_del_otro.json> <marcas_final.json>

(No usa bpy: se lanza con Blender solo por tener un Python a mano.)

Mismo formato que la entrada: {"unidades": ..., "huesos": {nombre: {"cabeza": [x, y, z], "cola": [x, y, z]}}, "extras": {...}}.
Las correcciones van aquí escritas, con su motivo, para que se pueda rehacer el archivo y ver qué se tocó.
Después de aplicarlas se comprueba: cadena del tronco continua y en x = 0, lados simétricos, root sin tocar.
"""
import json
import os
import sys

argv = sys.argv[sys.argv.index("--") + 1:]
entrada, salida = os.path.abspath(argv[0]), os.path.abspath(argv[1])
with open(entrada, encoding="utf-8") as f:
    datos = json.load(f)
H = datos["huesos"]

# ---- Correcciones de la revisión (hueso, extremo, valor nuevo, motivo)
# Unión cráneo-cuello: el primer ajuste la puso en z = 1,595 creyendo que ahí estaba el lóbulo de la oreja, pero en la
# malla la oreja va de z = 1,565 (borde inferior del lóbulo) a 1,64, con el hueco del conducto en 1,60-1,61: 1,595 es el
# centro de la oreja, no el lóbulo. El lóbulo ocupa 1,565-1,59, la nuca hace su entrante en 1,54-1,555 y el cráneo empieza
# a ensanchar en 1,56-1,57. La articulación baja al centro del lóbulo, z = 1,578 (1,7 cm). La y (0,0175) estaba bien
# (1-1,5 cm por detrás del conducto) y se deja, así head sigue vertical.
Z_CRANEO = 1.578
CORRECCIONES = [
    ("head", "cabeza", [H["head"]["cabeza"][0], H["head"]["cabeza"][1], Z_CRANEO],
     "union craneo-cuello al lobulo de la oreja (estaba a la altura del conducto, 1,7 cm alta)"),
    ("neck", "cola", [H["head"]["cabeza"][0], H["head"]["cabeza"][1], Z_CRANEO],
     "la cola de neck sigue a la cabeza de head (cadena continua)"),
]

for hueso, extremo, nuevo, motivo in CORRECCIONES:
    antes = H[hueso][extremo]
    d = sum((a - b) ** 2 for a, b in zip(antes, nuevo)) ** 0.5
    print("[final] %s.%s: (%+.4f, %+.4f, %.4f) -> (%+.4f, %+.4f, %.4f)  [%.1f mm]  %s" % (hueso, extremo, *antes, *nuevo, 1000 * d, motivo))
    H[hueso][extremo] = [round(v, 4) for v in nuevo]

# ---- Comprobaciones de coherencia
errores = []
tronco = ["hips", "spine", "chest", "neck", "head"]
for a, b in zip(tronco[:-1], tronco[1:]):
    if any(abs(u - v) > 1e-9 for u, v in zip(H[a]["cola"], H[b]["cabeza"])):
        errores.append("cadena rota entre %s y %s" % (a, b))
for h in tronco:
    if abs(H[h]["cabeza"][0]) > 1e-9 or abs(H[h]["cola"][0]) > 1e-9:
        errores.append("%s no esta en x = 0" % h)
for k in H:
    if k.endswith(".L"):
        r = k[:-2] + ".R"
        for e in ("cabeza", "cola"):
            a, b = H[k][e], H[r][e]
            if abs(a[0] + b[0]) > 1e-9 or abs(a[1] - b[1]) > 1e-9 or abs(a[2] - b[2]) > 1e-9:
                errores.append("%s / %s no son simetricos" % (k, r))
if H["root"]["cabeza"] != [0.0, 0.0, 0.0] or H["root"]["cola"] != [0.0, 0.0, 0.15]:
    errores.append("root tocado")
if len(H) != 20:
    errores.append("no hay 20 huesos")
if errores:
    raise SystemExit("[final] ERROR: " + "; ".join(errores))

with open(salida, "w", encoding="utf-8") as f:
    json.dump(datos, f, indent=2, ensure_ascii=False)
    f.write("\n")
print("[final] %d huesos, %d extras; escrito %s" % (len(H), len(datos.get("extras", {})), salida))
