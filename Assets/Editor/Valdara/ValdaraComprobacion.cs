using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheFog.EditorTools.Entorno;
using TheFog.Entorno;
using TheFog.Valdara;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheFog.EditorTools.Valdara
{
    /// <summary>
    /// Lista «OK / FALTA» de la escena de Valdara (como BosqueComprobacion): jugador, anclas del guion, puertas llamables,
    /// colisiones del suelo, niebla y cámara, vida detenida y modelos pendientes. No cambia nada: solo escribe en la consola.
    /// Se ejecuta sola al acabar «1. Construir escena de Valdara».
    /// </summary>
    public static class ValdaraComprobacion
    {
        static StringBuilder sb;
        static int faltan;

        /// <summary>Para el modo sin ventana (-executeMethod TheFog.EditorTools.Valdara.ValdaraComprobacion.ComprobarValdara).</summary>
        public static void ComprobarValdara()
        {
            EditorSceneManager.OpenScene(ValdaraBuilder.ScenePath);
            Comprobar();
        }

        [MenuItem("THE FOG/Valdara/2. Comprobar escena")]
        public static void Comprobar()
        {
            sb = new StringBuilder();
            faltan = 0;
            var escena = EditorSceneManager.GetActiveScene();
            sb.AppendLine("[Valdara] COMPROBACIÓN — escena abierta: " + (string.IsNullOrEmpty(escena.path) ? "(sin guardar)" : escena.path));
            if (escena.path != ValdaraBuilder.ScenePath)
                sb.AppendLine("  AVISO  La escena abierta no es " + ValdaraBuilder.ScenePath + ": lo que sigue se refiere a la que está abierta.");
            Physics.SyncTransforms();
            var todos = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t != null && t.gameObject.scene.IsValid()).ToArray();

            // ---------------- Jugador
            sb.AppendLine("JUGADOR");
            var daniel = todos.FirstOrDefault(t => t.name == "Daniel" && t.parent == null);
            Linea(daniel != null, "Daniel en la escena");
            if (daniel != null)
            {
                Linea(daniel.GetComponent<CharacterController>() != null, "Daniel con CharacterController");
                Linea(daniel.GetComponent<EntornoWalker>() != null, "Daniel con EntornoWalker (el mismo controlador que en el bosque)");
                Linea(daniel.GetComponent<LlamadorPuertas>() != null, "Daniel con LlamadorPuertas (E llama a las puertas)");
                var cam = daniel.GetComponentInChildren<Camera>(true);
                Linea(cam != null, "cámara en Daniel" + (cam != null ? " (plano lejano " + cam.farClipPlane.ToString("0") + " m)" : ""));
                var pixel = daniel.GetComponentInChildren<TheFog.Pixel.PixelArtCamera>(true);
                Linea(pixel != null && pixel.enabled, "cámara pixelada (PixelArtCamera)" + (pixel != null ? " altura " + pixel.altura + ", fidelidad " + pixel.fidelidad.ToString("0.00") + ", tramado " + pixel.tramado.ToString("0.00") : ""));
                if (pixel != null && (Mathf.Abs(pixel.fidelidad - 0.45f) > 0.01f || Mathf.Abs(pixel.tramado - 0.25f) > 0.01f))
                    sb.AppendLine("  AVISO  La cámara no tiene los valores del bosque (fidelidad 0,45, tramado 0,25).");
                var p = new Vector2(daniel.position.x, daniel.position.z);
                float d = Vector2.Distance(p, ValdaraBuilder.Llegada);
                Linea(d < 10f, "Daniel aparece junto a la furgoneta (a " + d.ToString("0.0") + " m de la llegada)");
                Linea(Physics.Raycast(daniel.position + Vector3.up * 1f, Vector3.down, out var hit, 3f), "hay suelo con colisión bajo Daniel" + (hit.collider != null ? " (" + hit.collider.name + ")" : ""));
            }
            var retro = todos.FirstOrDefault(t => t.name == "Retro" && t.parent != null && t.parent.name == "SISTEMAS");
            Linea(retro != null && retro.GetComponent<TheFog.Retro.RetroRender>() != null, "SISTEMAS/Retro con RetroRender");

            // ---------------- Anclas
            sb.AppendLine("ANCLAS DEL GUION");
            foreach (var a in ValdaraBuilder.Anclas)
            {
                var t = todos.FirstOrDefault(x => x.name == a[0]);
                var ag = t != null ? t.GetComponent<AnclaGuion>() : null;
                bool suelo = t != null && Physics.Raycast(t.position + Vector3.up * 1.5f, Vector3.down, 3f);
                Linea(ag != null && ag.id == a[1] && suelo, a[0] + " (id «" + a[1] + "»)" + (t == null ? " — no existe" : ag == null ? " — sin AnclaGuion" : ag.id != a[1] ? " — id «" + ag.id + "»" : !suelo ? " — sin suelo debajo" : ""));
            }

            // ---------------- Puertas llamables
            sb.AppendLine("PUERTAS LLAMABLES");
            var puertas = todos.Select(t => t.GetComponent<PuertaLlamable>()).Where(p => p != null).ToList();
            Linea(puertas.Count > 0, puertas.Count + " puertas llamables");
            var repetidos = puertas.GroupBy(p => p.id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Linea(repetidos.Count == 0, "ids sin repetir" + (repetidos.Count > 0 ? " (repetidos: " + string.Join(", ", repetidos) + ")" : ""));
            int sinId = puertas.Count(p => string.IsNullOrEmpty(p.id));
            Linea(sinId == 0, "todas con id" + (sinId > 0 ? " (" + sinId + " sin id)" : ""));
            int sinCol = puertas.Count(p => p.GetComponent<Collider>() == null);
            Linea(sinCol == 0, "todas con collider" + (sinCol > 0 ? " (" + sinCol + " sin collider)" : ""));
            Linea(puertas.Any(p => p.id == ValdaraBuilder.IdVecino), "puerta del vecino (id «vecino»)");
            Linea(puertas.Any(p => p.id == ValdaraBuilder.IdDispensario), "puerta del dispensario (id «dispensario»)");

            // ---------------- Suelo
            sb.AppendLine("SUELO Y COLISIONES");
            var terreno = todos.Select(t => t.GetComponent<Terrain>()).FirstOrDefault(t => t != null);
            Linea(terreno != null && terreno.terrainData != null, "terreno con datos");
            Linea(terreno != null && terreno.GetComponent<TerrainCollider>() != null && terreno.GetComponent<TerrainCollider>().terrainData != null, "terreno con TerrainCollider");
            // Calles y plaza cada 4 m: debe haber colisión bajo cada punto.
            int puntos = 0, sinSuelo = 0; var primero = "";
            foreach (var calle in EntornoLayout.Calles)
                for (int i = 0; i < calle.Length - 1; i++)
                {
                    float len = Vector2.Distance(calle[i], calle[i + 1]);
                    for (float s = 0f; s <= len; s += 4f)
                    {
                        var q = Vector2.Lerp(calle[i], calle[i + 1], s / len);
                        puntos++;
                        if (!Physics.Raycast(new Vector3(q.x, 30f, q.y), Vector3.down, 60f)) { sinSuelo++; if (primero == "") primero = q.ToString(); }
                    }
                }
            Linea(sinSuelo == 0, "colisión bajo las calles (" + (puntos - sinSuelo) + "/" + puntos + " puntos)" + (primero != "" ? ", falla en " + primero : ""));
            int limites = todos.Count(t => t.name == "Limite" && t.GetComponent<BoxCollider>() != null && t.GetComponent<Renderer>() == null);
            Linea(limites == 4, "límites invisibles del pueblo (" + limites + "/4, sin malla)");

            // ---------------- Niebla y luz
            sb.AppendLine("NIEBLA Y LUZ");
            Linea(RenderSettings.fog, "niebla activada (" + RenderSettings.fogMode + ", densidad " + RenderSettings.fogDensity.ToString("0.000") + ")");
            Linea(RenderSettings.fogMode != FogMode.Linear ? RenderSettings.fogDensity > 0.005f : RenderSettings.fogEndDistance < 200f, "niebla lo bastante espesa para tapar el fondo");
            var luna = todos.FirstOrDefault(t => t.name == "Luna");
            var luz = luna != null ? luna.GetComponent<Light>() : null;
            Linea(luz != null && luz.type == LightType.Directional, "luz fría de la luna (AMBIENTE/Luna)");
            Linea(todos.Any(t => t.name == "PostProceso"), "post-proceso (AMBIENTE/PostProceso)");

            // ---------------- Atmósfera (CALIDAD.md, sección 3)
            sb.AppendLine("ATMÓSFERA");
            var c = RenderSettings.fogColor; var cq = ValdaraBuilder.ColorNiebla;
            Linea(Mathf.Abs(c.r - cq.r) + Mathf.Abs(c.g - cq.g) + Mathf.Abs(c.b - cq.b) < 0.03f, "niebla gris amarillenta (" + c.r.ToString("0.000") + ", " + c.g.ToString("0.000") + ", " + c.b.ToString("0.000") + ")");
            int bancos = todos.Count(t => t.name == "Niebla baja" && t.GetComponent<ParticleSystem>() != null);
            Linea(bancos > 0, bancos + " bancos de niebla baja por las calles");
            var encendidas = todos.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.enabled && l.type != LightType.Directional).ToList();
            if (ValdaraBuilder.Apagon)
                Linea(encendidas.Count <= 8, "apagón: solo " + encendidas.Count + " luces encendidas (" + string.Join(", ", encendidas.Select(l => (l.transform.parent != null ? l.transform.parent.name + "/" : "") + l.name).Distinct()) + ")");
            Linea(encendidas.Any(l => l.GetComponent<LuzParpadeo>() != null && l.transform.parent != null && l.transform.parent.name == "Farola"), "farolas de sodio parpadeando en la plaza");
            Linea(todos.Any(t => t.name == "Luz radio (dial)"), "punto cálido aislado: la radio de la casa vacía");
            Linea(puertas.Any(p => p.id == ValdaraBuilder.IdCasaRadio), "puerta entreabierta (id «casa_radio»)");
            for (int i = 1; i <= 5; i++)
            {
                var sil = todos.FirstOrDefault(t => t.name == "Silueta " + i);
                Linea(sil != null && sil.GetComponent<SiluetaQuieta>() != null, "Silueta " + i + (sil != null && sil.childCount == 0 ? " (punto vacío: falta el modelo)" : ""));
            }
            foreach (var n in new[] { "Sonido Radio casa", "Sonido Perro lejano", "Sonido Persiana", "Sonido Fuente goteo", "Sonido Pasos esquina" })
            {
                var t = todos.FirstOrDefault(x => x.name == n);
                Linea(t != null && t.GetComponent<PuntoSonido>() != null, n);
            }
            int fuentes = todos.Count(t => t.GetComponent<AudioSource>() != null);
            sb.AppendLine("  INFO   AudioSource en la escena: " + fuentes + " (el silencio es la base; los pone la capa de audio en los «Sonido …»)");

            // ---------------- Vida detenida
            sb.AppendLine("VIDA DETENIDA (solo modelos que ya existen)");
            Opcional(todos, "Furgoneta", ValdaraBuilder.MFurgoneta);
            Opcional(todos, "Coche tapado", ValdaraBuilder.MCocheTapado);
            Opcional(todos, "Carro", ValdaraBuilder.MCarro);
            Opcional(todos, "Mesa del bar", ValdaraBuilder.MMesaBar);
            Opcional(todos, "Silla del bar", ValdaraBuilder.MSillaBar);
            Opcional(todos, "Vaso", ValdaraBuilder.MTaza);
            Opcional(todos, "Comida a medias", ValdaraBuilder.MComida);
            Opcional(todos, "Radio encendida", ValdaraBuilder.MRadio);
            Opcional(todos, "Tele con nieve", ValdaraBuilder.MTele);
            Opcional(todos, "Farola de Valdara", ValdaraBuilder.MFarola);
            Opcional(todos, "Cartel de entrada", ValdaraBuilder.MCartel);
            Opcional(todos, "Valla", ValdaraBuilder.MValla);
            sb.AppendLine("  PENDIENTE  ropa tendida, bicicleta, perro atado, persiana, esquelas, barra del bar…: ver docs/hilos/valdara.md, sección 5");

            // ---------------- Norma de Josemi
            var vida = todos.FirstOrDefault(t => t.name == "VALDARA VIDA" && t.parent == null);
            var primitivas = new HashSet<string> { "Cube", "Sphere", "Capsule", "Cylinder", "Plane", "Quad" };
            int prim = vida == null ? 0 : vida.GetComponentsInChildren<MeshFilter>(true).Count(mf => mf.sharedMesh != null && primitivas.Contains(mf.sharedMesh.name));
            sb.AppendLine("NORMA DE JOSEMI");
            Linea(prim == 0, "ninguna primitiva de Unity haciendo de objeto en VALDARA VIDA" + (prim > 0 ? " (" + prim + ")" : ""));

            sb.Insert(0, faltan == 0 ? "[Valdara] TODO OK\n" : "[Valdara] FALTAN " + faltan + "\n");
            if (faltan == 0) Debug.Log(sb.ToString()); else Debug.LogWarning(sb.ToString());
        }

        static void Linea(bool ok, string texto)
        {
            if (!ok) faltan++;
            sb.AppendLine((ok ? "  OK     " : "  FALTA  ") + texto);
        }

        /// <summary>Los modelos de vida detenida no cuentan como fallo: si el modelo no está en el proyecto, se dice.</summary>
        static void Opcional(Transform[] todos, string nombre, string ruta)
        {
            int n = todos.Count(t => t.name == nombre);
            bool hayModelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta) != null;
            sb.AppendLine((n > 0 ? "  OK     " : "  --     ") + nombre + (n > 1 ? " ×" + n : "") + (n == 0 ? (hayModelo ? " — el modelo existe pero no se ha colocado" : " — no está el modelo " + ruta) : ""));
        }
    }
}
