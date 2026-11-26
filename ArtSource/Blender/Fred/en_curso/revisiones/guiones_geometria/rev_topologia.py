"""Revisión de la malla de juego de Fred: recuento, topología y limpieza.

  blender -b --factory-startup --disable-autoexec Fred_Malla.blend -P rev_topologia.py -- <Fred_media.blend> <salida.json>

Solo lee. Mide sobre el objeto «Fred»: triángulos, vértices, caras que no son triángulos, aristas de borde y no
variedad, vértices no variedad, piezas sueltas, caras degeneradas y duplicadas, vértices duplicados o sin usar,
coherencia de la orientación, normales hacia dentro (por rayos), cruces consigo misma, pliegues cerrados,
y la caja envolvente frente a la de «Fred_media».
"""
import json
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

argv = sys.argv[sys.argv.index("--") + 1:]
MEDIA, SALIDA = argv[0], argv[1]
R = {}


def di(clave, valor):
    R[clave] = valor
    print("[rev] %s = %s" % (clave, valor), flush=True)


# ---- el archivo
di("objetos", [(o.name, o.type) for o in bpy.data.objects])
di("mallas", [m.name for m in bpy.data.meshes])
di("materiales", [m.name for m in bpy.data.materials])
di("imagenes", [(i.name, i.filepath, tuple(i.size), i.colorspace_settings.name, bool(i.packed_file)) for i in bpy.data.images])
di("esqueletos", [a.name for a in bpy.data.armatures])
ob = bpy.data.objects["Fred"]
me = ob.data
di("posicion", tuple(round(v, 6) for v in ob.location))
di("giro", tuple(round(v, 6) for v in ob.rotation_euler))
di("escala", tuple(round(v, 6) for v in ob.scale))
di("matriz_identidad", bool(np.allclose(np.array(ob.matrix_world), np.eye(4), atol=1e-7)))
di("padre", ob.parent.name if ob.parent else None)
di("modificadores", [(m.name, m.type) for m in ob.modifiers])
di("grupos_de_vertices", [g.name for g in ob.vertex_groups])
di("claves_de_forma", bool(me.shape_keys))
di("ranuras_de_material", [s.material.name if s.material else None for s in ob.material_slots])
di("indices_de_material_usados", sorted(set(p.material_index for p in me.polygons)))
di("mapas_uv", [u.name for u in me.uv_layers])
di("atributos", [(a.name, a.domain, a.data_type) for a in me.attributes])
di("normales_personalizadas", bool(me.has_custom_normals))
di("caras_suaves", int(sum(1 for p in me.polygons if p.use_smooth)))
di("aristas_vivas", int(sum(1 for e in me.edges if e.use_edge_sharp)))
for m in bpy.data.materials:
    d = {"nodos": m.use_nodes}
    for at in ("blend_method", "surface_render_method", "use_backface_culling", "alpha_threshold", "use_transparency_overlap"):
        if hasattr(m, at):
            d[at] = getattr(m, at)
    if m.use_nodes:
        d["tipos"] = sorted(n.type for n in m.node_tree.nodes)
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                d["alpha"] = n.inputs["Alpha"].default_value
                d["alpha_enlazado"] = n.inputs["Alpha"].is_linked
                d["metal"] = n.inputs["Metallic"].default_value
                d["rugosidad"] = n.inputs["Roughness"].default_value
                d["base_enlazada"] = n.inputs["Base Color"].is_linked
                d["normal_enlazada"] = n.inputs["Normal"].is_linked
            if n.type == "TEX_IMAGE":
                d.setdefault("texturas", []).append((n.image.name if n.image else None, n.interpolation, n.extension))
    di("material_" + m.name, d)

# ---- recuento y topología
bm = bmesh.new()
bm.from_mesh(me)
bm.verts.ensure_lookup_table(); bm.edges.ensure_lookup_table(); bm.faces.ensure_lookup_table()
di("vertices", len(bm.verts))
di("aristas", len(bm.edges))
di("caras", len(bm.faces))
di("caras_no_triangulo", sum(1 for f in bm.faces if len(f.verts) != 3))
di("triangulos", sum(len(f.verts) - 2 for f in bm.faces))
di("euler_V-E+F", len(bm.verts) - len(bm.edges) + len(bm.faces))
di("aristas_de_borde", sum(1 for e in bm.edges if e.is_boundary))
di("aristas_sueltas", sum(1 for e in bm.edges if e.is_wire))
di("aristas_no_variedad", sum(1 for e in bm.edges if not e.is_manifold))
di("aristas_con_mas_de_dos_caras", sum(1 for e in bm.edges if len(e.link_faces) > 2))
di("vertices_no_variedad", sum(1 for v in bm.verts if not v.is_manifold))
di("vertices_sin_caras", sum(1 for v in bm.verts if not v.link_faces))
di("aristas_orientacion_incoherente", sum(1 for e in bm.edges if e.is_manifold and not e.is_contiguous))
di("volumen_con_signo_m3", round(bm.calc_volume(signed=True), 5))

# Vértices «pajarita»: el abanico de caras alrededor del vértice no es un solo ciclo.
pajaritas = 0
for v in bm.verts:
    caras = list(v.link_faces)
    if not caras:
        continue
    visto = {caras[0]}
    pila = [caras[0]]
    while pila:
        f = pila.pop()
        for e in f.edges:
            if v in e.verts:
                for g in e.link_faces:
                    if g not in visto:
                        visto.add(g); pila.append(g)
    if len(visto) != len(caras):
        pajaritas += 1
di("vertices_pajarita", pajaritas)

# Piezas sueltas (por aristas)
padre = list(range(len(bm.verts)))


def raiz(i):
    while padre[i] != i:
        padre[i] = padre[padre[i]]
        i = padre[i]
    return i


for e in bm.edges:
    a, b = raiz(e.verts[0].index), raiz(e.verts[1].index)
    if a != b:
        padre[a] = b
di("piezas_sueltas", len({raiz(i) for i in range(len(bm.verts))}))

# Caras degeneradas, duplicadas; aristas mínimas; vértices duplicados
areas = np.array([f.calc_area() for f in bm.faces])
di("area_minima_mm2", round(float(areas.min()) * 1e6, 4))
di("caras_area_menor_0.1_mm2", int((areas < 1e-7).sum()))
di("caras_area_menor_1_mm2", int((areas < 1e-6).sum()))
di("caras_area_menor_5_mm2", int((areas < 5e-6).sum()))
di("area_total_m2", round(float(areas.sum()), 5))
largos = np.array([e.calc_length() for e in bm.edges])
di("arista_minima_mm", round(float(largos.min()) * 1000, 3))
di("arista_media_mm", round(float(largos.mean()) * 1000, 2))
di("arista_maxima_mm", round(float(largos.max()) * 1000, 2))
di("aristas_menores_de_1_mm", int((largos < 0.001).sum()))
di("aristas_menores_de_2_mm", int((largos < 0.002).sum()))
claves = {}
for f in bm.faces:
    claves.setdefault(frozenset(v.index for v in f.verts), []).append(f.index)
di("caras_duplicadas", sum(len(v) - 1 for v in claves.values() if len(v) > 1))
kd = KDTree(len(bm.verts))
for v in bm.verts:
    kd.insert(v.co, v.index)
kd.balance()
dup = 0
for v in bm.verts:
    if len(kd.find_range(v.co, 1e-5)) > 1:
        dup += 1
di("vertices_duplicados_a_0.01_mm", dup)
cerca = 0
for v in bm.verts:
    if len(kd.find_range(v.co, 5e-4)) > 1:
        cerca += 1
di("vertices_con_otro_a_menos_de_0.5_mm", cerca)

# Valencias
val = np.array([len(v.link_edges) for v in bm.verts])
di("valencia_media", round(float(val.mean()), 2))
di("valencia_max", int(val.max()))
di("vertices_valencia_3", int((val == 3).sum()))
di("vertices_valencia_mayor_de_8", int((val > 8).sum()))
di("vertices_valencia_mayor_de_10", int((val > 10).sum()))
peores = np.argsort(-val)[:8]
di("vertices_de_mayor_valencia", [(int(val[i]), tuple(round(c, 3) for c in bm.verts[i].co)) for i in peores])

# Aspecto de los triángulos: arista más larga / altura sobre ella (equilátero = 1,155)
asp = []
for f in bm.faces:
    L = max(e.calc_length() for e in f.edges)
    a = f.calc_area()
    asp.append(L * L / (2.0 * a) if a > 1e-14 else 1e9)
asp = np.array(asp)
di("aspecto_mediana", round(float(np.median(asp)), 2))
di("aspecto_p95", round(float(np.percentile(asp, 95)), 2))
di("aspecto_p99", round(float(np.percentile(asp, 99)), 2))
di("aspecto_max", round(float(asp.max()), 2))
di("caras_aspecto_mayor_de_8", int((asp > 8).sum()))
di("caras_aspecto_mayor_de_10", int((asp > 10).sum()))
lista = []
for i in np.argsort(-asp)[:25]:
    f = bm.faces[i]
    c = f.calc_center_median()
    lista.append((round(float(asp[i]), 1), tuple(round(v, 3) for v in c), round(max(e.calc_length() for e in f.edges) * 1000, 1)))
di("caras_de_peor_aspecto(aspecto,centro,arista_larga_mm)", lista)

# Pliegues: ángulo entre las normales de dos caras vecinas
bm.normal_update()
pl150 = pl120 = 0
sitios = []
for e in bm.edges:
    if len(e.link_faces) == 2:
        d = e.link_faces[0].normal.dot(e.link_faces[1].normal)
        if d < -0.5:
            pl120 += 1
        if d < -0.866:
            pl150 += 1
            m = (e.verts[0].co + e.verts[1].co) * 0.5
            sitios.append((round(d, 3), tuple(round(v, 3) for v in m), round(e.calc_length() * 1000, 1)))
di("aristas_con_pliegue_mayor_de_120_grados", pl120)
di("aristas_con_pliegue_mayor_de_150_grados", pl150)
di("pliegues_cerrados(cos,sitio,largo_mm)", sorted(sitios)[:30])

# Normales hacia dentro: desde el centro de cada cara, un rayo hacia fuera; si corta la malla un número impar de veces, mira hacia dentro.
bvh = BVHTree.FromBMesh(bm, epsilon=0.0)
dentro = []
for f in bm.faces:
    c = f.calc_center_median()
    n = f.normal
    o = c + n * 1e-5
    cortes = 0
    for _ in range(200):
        loc, nor, idx, dist = bvh.ray_cast(o, n)
        if loc is None:
            break
        cortes += 1
        o = loc + n * 1e-6
    if cortes % 2 == 1:
        dentro.append(f.index)
di("caras_con_la_normal_hacia_dentro(rayos)", len(dentro))
di("sitios_normal_hacia_dentro", [tuple(round(v, 3) for v in bm.faces[i].calc_center_median()) for i in dentro[:20]])

# Cruces consigo misma: pares de caras que se tocan sin compartir vértice
pares = bvh.overlap(bvh)
cruces = set()
for a, b in pares:
    if a >= b:
        continue
    va = {v.index for v in bm.faces[a].verts}
    vb = {v.index for v in bm.faces[b].verts}
    if va & vb:
        continue
    cruces.add((a, b))
di("pares_de_caras_que_se_cruzan", len(cruces))
di("sitios_de_cruce", [tuple(round(v, 3) for v in bm.faces[a].calc_center_median()) for a, b in list(cruces)[:20]])

# ---- caja envolvente frente a Fred_media
co = np.array([v.co[:] for v in bm.verts])
di("caja_min", [round(float(v), 4) for v in co.min(0)])
di("caja_max", [round(float(v), 4) for v in co.max(0)])
with bpy.data.libraries.load(MEDIA, link=False) as (de, a):
    a.objects = [n for n in de.objects if n == "Fred_media"]
med = a.objects[0]
di("media_matriz_identidad", bool(np.allclose(np.array(med.matrix_world), np.eye(4), atol=1e-7)))
n = len(med.data.vertices)
cm = np.empty(n * 3, dtype=np.float32); med.data.vertices.foreach_get("co", cm); cm = cm.reshape(n, 3)
mw = np.array(med.matrix_world)
cm = cm @ mw[:3, :3].T + mw[:3, 3]
di("media_triangulos", len(med.data.polygons))
di("media_caja_min", [round(float(v), 4) for v in cm.min(0)])
di("media_caja_max", [round(float(v), 4) for v in cm.max(0)])
di("diferencia_caja_min_mm", [round(float(v) * 1000, 2) for v in (co.min(0) - cm.min(0))])
di("diferencia_caja_max_mm", [round(float(v) * 1000, 2) for v in (co.max(0) - cm.max(0))])

with open(SALIDA, "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False, default=str)
print("[rev] hecho", flush=True)
