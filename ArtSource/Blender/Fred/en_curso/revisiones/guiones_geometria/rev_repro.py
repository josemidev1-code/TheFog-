"""¿Es reproducible la malla entregada? Compara «Fred» del archivo abierto con «Fred» de otro .blend (el que sale de
volver a ejecutar aligerar.py sobre el original).

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_repro.py -- <otro Fred_Malla.blend>

Solo lee. Compara recuentos, coordenadas de vértices, el conjunto de caras (sin importar el orden) y las UV de cada
esquina (emparejando cada cara por sus tres vértices).
"""
import sys

import bpy
import numpy as np

otro = sys.argv[sys.argv.index("--") + 1]


def datos(me):
    n = len(me.vertices); f = len(me.polygons)
    co = np.empty(n * 3, dtype=np.float32); me.vertices.foreach_get("co", co)
    tri = np.empty(len(me.loops), dtype=np.int32); me.loops.foreach_get("vertex_index", tri)
    uv = np.empty(len(me.loops) * 2, dtype=np.float32); me.uv_layers.active.data.foreach_get("uv", uv)
    return n, f, co.reshape(n, 3), tri.reshape(f, 3), uv.reshape(f, 3, 2)


def por_cara(d):
    """{(v0, v1, v2 ordenados): {vértice: uv}}"""
    r = {}
    for t, u in zip(d[3], d[4]):
        r[tuple(sorted(int(i) for i in t))] = {int(i): u[k] for k, i in enumerate(t)}
    return r


a = datos(bpy.data.objects["Fred"].data)
with bpy.data.libraries.load(otro, link=False) as (de, hacia):
    hacia.meshes = [n for n in de.meshes if n == "Fred"]
b = datos(hacia.meshes[0])
print("[rev] entregada: %d vertices, %d caras; reproducida: %d vertices, %d caras" % (a[0], a[1], b[0], b[1]))
if a[0] == b[0] and a[1] == b[1]:
    print("[rev] diferencia maxima de coordenadas (mm): %.6f" % (float(np.abs(a[2] - b[2]).max()) * 1000))
    print("[rev] caras en el mismo orden y con las mismas esquinas: %s (distintas: %d)" % (bool((a[3] == b[3]).all()), int((a[3] != b[3]).any(1).sum())))
    A, B = por_cara(a), por_cara(b)
    comunes = set(A) & set(B)
    print("[rev] caras (como conjunto de tres vertices) comunes: %d de %d; solo en la entregada: %d; solo en la reproducida: %d" % (len(comunes), len(A), len(set(A) - set(B)), len(set(B) - set(A))))
    dif = np.array([max(float(np.abs(A[k][v] - B[k][v]).max()) for v in k) for k in comunes]) * 1024
    print("[rev] UV de las caras comunes: diferencia maxima %.4f px a 1024; caras con mas de 0.01 px: %d; con mas de 1 px: %d" % (float(dif.max()), int((dif > 0.01).sum()), int((dif > 1.0).sum())))
    # ¿en qué zona están las que difieren?
    cen = {k: a[2][list(k)].mean(0) for k in comunes}
    mal = [k for k, d in zip(comunes, dif) if d > 1.0]
    if mal:
        c = np.array([cen[k] for k in mal])
        print("[rev] caras con UV distinta: caja x %.2f..%.2f, y %.2f..%.2f, z %.2f..%.2f" % (c[:, 0].min(), c[:, 0].max(), c[:, 1].min(), c[:, 1].max(), c[:, 2].min(), c[:, 2].max()))
