using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TheFog.Entorno;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheFog.EditorTools
{
    /// <summary>
    /// Hilo visual (2/12/2026): diagnóstico de puertas, torre e iluminación en la escena del Bosque. Escribe un informe y
    /// capturas en Logs/Visual/ (no se versiona). THE FOG → Visual → Diagnóstico.
    /// </summary>
    public static class DiagnosticoVisual
    {
        const string Salida = "Logs/Visual";

        [MenuItem("THE FOG/Visual/Diagnóstico (informe y capturas)", false, 300)]
        public static void Diagnostico()
        {
            if (!Application.isPlaying && EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Bosque.unity")
                EditorSceneManager.OpenScene("Assets/Scenes/Bosque.unity");
            Directory.CreateDirectory(Salida);
            var sb = new StringBuilder();
            sb.AppendLine("== PUERTAS");
            foreach (var p in UnityEngine.Object.FindObjectsByType<PuertaAbatible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var b = p.transform;
                var edificio = b.parent;
                while (edificio != null && edificio.parent != null && !edificio.name.ToUpper().Contains("CASA") && !edificio.name.ToUpper().Contains("TORRE") && !edificio.name.ToUpper().Contains("CUARTEL")) edificio = edificio.parent;
                var rends = p.GetComponentsInChildren<Renderer>();
                Bounds hb = rends.Length > 0 ? rends[0].bounds : new Bounds(b.position, Vector3.zero);
                foreach (var r in rends) hb.Encapsulate(r.bounds);
                Vector3 centroEdif = edificio != null ? Limites(edificio.gameObject).center : hb.center;
                Vector3 haciaFuera = Vector3.ProjectOnPlane(hb.center - centroEdif, Vector3.up).normalized;
                // Hacia dónde va el canto libre al abrir.
                Vector3 libre = Vector3.ProjectOnPlane(hb.center - b.position, Vector3.up);
                Vector3 abierto = Quaternion.AngleAxis(p.anguloAbierta, Vector3.up) * libre;
                float sale = Vector3.Dot(abierto.normalized, haciaFuera);
                sb.AppendLine($"{Ruta(b)}  ángulo {p.anguloAbierta:0}  bisagra {b.position:F2}  hoja {hb.size:F2}  edificio {(edificio ? edificio.name : "?")}");
                sb.AppendLine($"   al abrir el canto va {(sale > 0.2f ? "HACIA FUERA" : sale < -0.2f ? "HACIA DENTRO" : "de lado")} ({sale:0.00})");
                // Piezas de la hoja con nombre de pomo o manilla, o piezas pequeñas (el pomo suele ser una malla aparte o un submesh).
                foreach (var r in rends)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    string n = (r.name + " " + (mf && mf.sharedMesh ? mf.sharedMesh.name : "")).ToLower();
                    sb.AppendLine($"   pieza {r.name}  malla {(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")}  submallas {(mf && mf.sharedMesh ? mf.sharedMesh.subMeshCount : 0)}  materiales {string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name))}  tamaño {r.bounds.size:F2}");
                }
                // Busca el pomo dentro de la malla: vértices que sobresalen de la cara (lo más grueso de la hoja).
                foreach (var mf in p.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null || !m.isReadable) { sb.AppendLine("   (malla no legible para buscar el pomo)"); continue; }
                    var vs = m.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
                    Vector3 fuera = b.forward; // la bisagra mira hacia la cara hacia la que abre (según el constructor)
                    float[] prof = vs.Select(v => Vector3.Dot(v - hb.center, fuera)).ToArray();
                    float max = prof.Max(), min = prof.Min();
                    // El pomo: los vértices con más relieve a cualquiera de los dos lados, lejos del plano medio.
                    var lejos = vs.Where((v, i) => Mathf.Abs(prof[i]) > (max - min) * 0.5f * 1.6f).ToArray();
                    if (lejos.Length > 0)
                    {
                        Vector3 cp = lejos.Aggregate(Vector3.zero, (a, v) => a + v) / lejos.Length;
                        float lado = Vector3.Dot(Vector3.ProjectOnPlane(cp - b.position, Vector3.up), libre.normalized);
                        sb.AppendLine($"   relieve (posible pomo) en {cp:F2}: a {lado:0.00} m de la bisagra a lo ancho (hoja de {libre.magnitude * 2f:0.00} m)");
                    }
                    sb.AppendLine($"   grosor de la malla {max - min:0.000} m");
                }
            }

            sb.AppendLine();
            sb.AppendLine("== TORRE");
            var torre = GameObject.Find("TORRE DE DANIEL");
            if (torre == null) sb.AppendLine("no hay TORRE DE DANIEL");
            else
            {
                foreach (var r in torre.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    var m = mf.sharedMesh;
                    string bordes = "?";
                    if (m.isReadable)
                    {
                        var cuenta = new Dictionary<long, int>();
                        var tr = m.triangles; var v = m.vertices;
                        // Vértices soldados por posición para contar bordes abiertos.
                        var idx = new Dictionary<Vector3, int>(); var map = new int[v.Length];
                        for (int i = 0; i < v.Length; i++) { var k = new Vector3(Mathf.Round(v[i].x * 1000), Mathf.Round(v[i].y * 1000), Mathf.Round(v[i].z * 1000)); if (!idx.TryGetValue(k, out int id)) { id = idx.Count; idx[k] = id; } map[i] = id; }
                        for (int i = 0; i < tr.Length; i += 3)
                            for (int e = 0; e < 3; e++)
                            {
                                int a = map[tr[i + e]], c = map[tr[i + (e + 1) % 3]];
                                long key = a < c ? ((long)a << 32) | (uint)c : ((long)c << 32) | (uint)a;
                                cuenta[key] = cuenta.TryGetValue(key, out int x) ? x + 1 : 1;
                            }
                        int abiertos = cuenta.Values.Count(x => x == 1);
                        bordes = $"{abiertos} bordes abiertos de {cuenta.Count}";
                    }
                    var mats = string.Join(",", r.sharedMaterials.Where(x => x).Select(x => $"{x.name}[{x.shader.name}{(x.HasProperty("_Cull") ? " cull=" + x.GetFloat("_Cull") : "")}{(x.HasProperty("_Surface") ? " surf=" + x.GetFloat("_Surface") : "")}]"));
                    sb.AppendLine($"{r.name}  malla {m.name}  tris {m.triangles.Length / 3}  {bordes}  tamaño {r.bounds.size:F2}  {mats}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("== LUCES");
            var luces = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"{luces.Length} luces, {luces.Count(l => l.shadows != LightShadows.None)} con sombra");
            foreach (var l in luces) sb.AppendLine($"{Ruta(l.transform)}  {l.type}  i={l.intensity:0.00} r={l.range:0.0} sombras={l.shadows} activa={l.isActiveAndEnabled} modo={l.lightmapBakeType}");
            var urp = GraphicsSettings.currentRenderPipeline;
            sb.AppendLine("pipeline: " + (urp ? urp.name : "ninguno"));
            sb.AppendLine($"niebla {RenderSettings.fog} {RenderSettings.fogMode} densidad {RenderSettings.fogDensity} ambiente {RenderSettings.ambientMode}");

            File.WriteAllText(Path.Combine(Salida, "informe.txt"), sb.ToString());
            Capturas();
            Debug.Log("[Visual] Informe y capturas en " + Path.GetFullPath(Salida));
        }

        static void Capturas()
        {
            var puntos = new List<(string nombre, Vector3 desde, Vector3 hacia)>();
            foreach (var p in UnityEngine.Object.FindObjectsByType<PuertaAbatible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var b = p.transform; Vector3 f = Vector3.ProjectOnPlane(b.forward, Vector3.up).normalized;
                var rends = p.GetComponentsInChildren<Renderer>(); if (rends.Length == 0) continue;
                Vector3 c = rends[0].bounds.center;
                string n = (b.parent ? b.parent.name : "puerta").Replace(" ", "_");
                puntos.Add(("puerta_" + n + "_lado_a", c + f * 2.6f + Vector3.up * 0.5f, c));
                puntos.Add(("puerta_" + n + "_lado_b", c - f * 2.6f + Vector3.up * 0.5f, c));
            }
            var torre = GameObject.Find("TORRE DE DANIEL");
            if (torre != null)
            {
                var cab = torre.transform.Cast<Transform>().FirstOrDefault(t => t.name == "Cube_022");
                Bounds cb = cab ? cab.GetComponent<Renderer>().bounds : Limites(torre);
                puntos.Add(("torre_dentro_1", cb.center + Vector3.up * 0.2f, cb.center + new Vector3(3, 0, 0)));
                puntos.Add(("torre_dentro_2", cb.center + Vector3.up * 0.2f, cb.center + new Vector3(0, 0, 3)));
                puntos.Add(("torre_dentro_3", cb.center + Vector3.up * 0.2f, cb.center + new Vector3(-3, 0, -2)));
                puntos.Add(("torre_fuera_cabina", cb.center + new Vector3(9, 1, 9), cb.center));
                Bounds tb = Limites(torre);
                puntos.Add(("torre_fuera_pie", new Vector3(tb.center.x + 10, tb.min.y + 1.7f, tb.center.z + 6), new Vector3(tb.center.x, tb.min.y + 2, tb.center.z)));
            }
            var go = new GameObject("CamaraDiagnostico");
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            foreach (var pt in puntos)
            {
                go.transform.position = pt.desde; go.transform.LookAt(pt.hacia);
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Salida, pt.nombre + ".png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        }

        /// <summary>En Play: lo mismo pero con la cámara de Daniel (su recorte, su oclusión y la luz del juego) y las puertas entreabiertas.</summary>
        [MenuItem("THE FOG/Visual/Capturas con la cámara de Daniel (en Play)", false, 301)]
        public static void CapturasPlay()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Visual] Entra en Play primero."); return; }
            Directory.CreateDirectory(Salida);
            var walker = UnityEngine.Object.FindFirstObjectByType<EntornoWalker>();
            Camera cam = walker != null && walker.cam != null ? walker.cam : Camera.main;
            if (cam == null) { Debug.LogWarning("[Visual] No hay cámara."); return; }
            var sb = new StringBuilder();
            sb.AppendLine($"cámara {cam.name} near={cam.nearClipPlane} far={cam.farClipPlane} fov={cam.fieldOfView} oclusion={cam.useOcclusionCulling} capas={cam.cullingMask}");
            var puntos = new List<(string, Vector3, Vector3)>();
            var torre = GameObject.Find("TORRE DE DANIEL");
            if (torre != null)
            {
                var cab = torre.transform.Cast<Transform>().FirstOrDefault(t => t.name == "Cube_022");
                Bounds cb = cab ? cab.GetComponent<Renderer>().bounds : Limites(torre);
                Vector3 ojo = new Vector3(cb.center.x, cb.min.y + 0.1f, cb.center.z);
                for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, 90 * i, 0) * Vector3.forward; puntos.Add(("play_torre_dentro_" + i, ojo, ojo + d * 3f)); }
                var pt = torre.GetComponentInChildren<PuertaAbatible>();
                if (pt != null)
                {
                    var rr = pt.GetComponentInChildren<Renderer>(); Vector3 c = rr ? rr.bounds.center : pt.transform.position;
                    Vector3 f = Vector3.ProjectOnPlane(pt.transform.forward, Vector3.up).normalized;
                    puntos.Add(("play_torre_puerta_fuera", c + f * 1.5f, c - f * 3f));
                    puntos.Add(("play_torre_puerta_dentro", c - f * 1.2f, c - f * 4f));
                }
                puntos.Add(("play_torre_fuera_lejos", cb.center + new Vector3(12, 0.5f, 12), cb.center));
            }
            foreach (var p in UnityEngine.Object.FindObjectsByType<PuertaAbatible>(FindObjectsSortMode.None))
            {
                var rr = p.GetComponentInChildren<Renderer>(); if (rr == null) continue;
                Vector3 c = rr.bounds.center; Vector3 f = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up).normalized;
                string n = (p.transform.parent ? p.transform.parent.name : "puerta").Replace(" ", "_");
                var antes = p.transform.rotation;
                p.transform.rotation = Quaternion.AngleAxis(p.anguloAbierta * 0.6f, Vector3.up) * antes;
                Captura(cam, "play_puerta_" + n + "_abierta_lado_a", c + f * 2.4f + Vector3.up * 0.3f, c, sb);
                Captura(cam, "play_puerta_" + n + "_abierta_lado_b", c - f * 2.4f + Vector3.up * 0.3f, c, sb);
                p.transform.rotation = antes;
            }
            foreach (var pt in puntos) Captura(cam, pt.Item1, pt.Item2, pt.Item3, sb);
            File.WriteAllText(Path.Combine(Salida, "play.txt"), sb.ToString());
            Debug.Log("[Visual] Capturas en Play en " + Path.GetFullPath(Salida));
        }

        static void Captura(Camera cam, string nombre, Vector3 desde, Vector3 hacia, StringBuilder sb)
        {
            var t = cam.transform; var p0 = t.position; var r0 = t.rotation; var rt0 = cam.targetTexture;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            t.position = desde; t.LookAt(hacia);
            cam.Render();
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Salida, nombre + ".png"), tex.EncodeToPNG());
            cam.targetTexture = rt0; t.position = p0; t.rotation = r0;
            UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
            sb.AppendLine(nombre + " desde " + desde.ToString("F2"));
        }

        static string Ruta(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

        static Bounds Limites(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }
    }
}
