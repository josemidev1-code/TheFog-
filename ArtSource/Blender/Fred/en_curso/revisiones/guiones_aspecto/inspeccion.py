"""Inspección de un .blend de Fred: objetos, malla, material y nodos, imágenes. No guarda nada.

  blender -b --factory-startup --disable-autoexec <archivo.blend> -P inspeccion.py
"""
import bpy
import numpy as np


def p(*a):
    print("[insp]", *a, flush=True)


p("archivo", bpy.data.filepath)
for o in bpy.data.objects:
    p("objeto", o.name, o.type, "loc", tuple(round(v, 5) for v in o.location), "rot", tuple(round(v, 5) for v in o.rotation_euler),
      "esc", tuple(round(v, 5) for v in o.scale), "padre", o.parent.name if o.parent else None, "oculto_render", o.hide_render)
    if o.type != "MESH":
        continue
    me = o.data
    nv = len(me.vertices)
    co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(nv, 3)
    p("  vertices", nv, "caras", len(me.polygons), "aristas", len(me.edges), "min", co.min(axis=0).round(4).tolist(), "max", co.max(axis=0).round(4).tolist())
    lados = np.empty(len(me.polygons), dtype=np.int32); me.polygons.foreach_get("loop_total", lados)
    p("  caras por lados", {int(k): int((lados == k).sum()) for k in np.unique(lados)})
    suave = np.empty(len(me.polygons), dtype=bool); me.polygons.foreach_get("use_smooth", suave)
    p("  caras suaves", int(suave.sum()), "de", len(suave))
    vivas = np.empty(len(me.edges), dtype=bool); me.edges.foreach_get("use_edge_sharp", vivas)
    p("  aristas vivas", int(vivas.sum()))
    p("  capas uv", [(u.name, u.active, u.active_render) for u in me.uv_layers])
    p("  atributos", [(a.name, a.domain, a.data_type) for a in me.attributes])
    p("  normales personalizadas", me.has_custom_normals, "dominio de normales", me.normals_domain)
    p("  modificadores", [(m.name, m.type) for m in o.modifiers])
    p("  grupos de vertices", [g.name for g in o.vertex_groups])
    p("  materiales", [m.name if m else None for m in me.materials])
    idx = np.empty(len(me.polygons), dtype=np.int32); me.polygons.foreach_get("material_index", idx)
    p("  indices de material usados", np.unique(idx).tolist())

for m in bpy.data.materials:
    p("material", m.name, "usuarios", m.users, "nodos", m.use_nodes, "blend", getattr(m, "blend_method", None), "surface_render_method", getattr(m, "surface_render_method", None),
      "backface_culling", m.use_backface_culling)
    if not m.node_tree:
        continue
    for n in m.node_tree.nodes:
        extra = ""
        if n.type == "TEX_IMAGE":
            extra = "imagen=%s interp=%s ext=%s" % (n.image.name if n.image else None, n.interpolation, n.extension)
        if n.type == "NORMAL_MAP":
            extra = "espacio=%s uv=%r fuerza=%s" % (n.space, n.uv_map, n.inputs["Strength"].default_value)
        if n.type == "UVMAP":
            extra = "uv=%r" % n.uv_map
        p("  nodo", n.type, repr(n.name), extra)
        if n.type == "BSDF_PRINCIPLED":
            for s in n.inputs:
                if s.is_linked:
                    p("     ", s.name, "<-", s.links[0].from_node.type, s.links[0].from_socket.name)
                else:
                    v = s.default_value if hasattr(s, "default_value") else None
                    try:
                        v = tuple(round(x, 4) for x in v)
                    except TypeError:
                        pass
                    p("     ", s.name, "=", v)
    for l in m.node_tree.links:
        p("  enlace", l.from_node.type, l.from_socket.name, "->", l.to_node.type, l.to_socket.name)

for im in bpy.data.images:
    p("imagen", im.name, tuple(im.size), "fuente", im.source, "ruta", im.filepath, "empaquetada", im.packed_file is not None,
      "espacio", im.colorspace_settings.name, "alpha", im.alpha_mode, "canales", im.channels, "profundidad", im.depth)
