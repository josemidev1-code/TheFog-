using System.Collections.Generic;
using System.Linq;
using TheFog.EditorTools.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Valdara
{
    /// <summary>
    /// Casas, pisos, coches y mobiliario de Tripo que subió Jose (10/12/2026), preparados con tools/valdara_preparar.py
    /// (tamaño real, fondo ensanchado en las casas «planas», la grande aligerada de 5 M a 24.000 triángulos y el color
    /// llevado a la paleta). Están en Assets/Models/Retro/Tripo/Valdara/.
    ///
    /// - Casas: en cada fila de PuebloBuilder, algunas casas de piezas se cambian por un modelo de ancho parecido. La
    ///   raíz «Casa N» se queda (mismo nombre, sitio y giro), así que siguen funcionando la puerta llamable, el apagón,
    ///   la humedad y la degradación. La puerta del modelo está pintada en la textura: se le pone una «Puerta» sin malla
    ///   (solo colisión) en el sitio de la puerta pintada. No se toca la primera casa habitada de ninguna fila: ahí
    ///   están el vecino, el dispensario, la casa de la radio y la de la tele, que necesitan una hoja de puerta de verdad.
    /// - Pisos: dos bloques al fondo de la calle Mayor, uno a cada lado, como viviendas de la Compañía (PROPUESTA sin canon: el lore no habla de pisos; si Josemi no los
    ///   quiere, poner PisosActivos = false).
    /// - Coches de época, bancos y papeleras de la plaza, farolas de calle (apagadas: hay apagón) y la carretera de entrada.
    /// Usa su propio System.Random (semilla 1987 + 11): no cambia nada de lo que ya colocaba ValdaraBuilder.
    /// </summary>
    public static partial class ValdaraBuilder
    {
        const string TV = "Assets/Models/Retro/Tripo/Valdara/";
        static string RutaTripo(string n) => TV + n + "/" + n + ".gltf";

        /// <summary>Con false no se ponen los dos bloques de pisos (son propuesta, no canon).</summary>
        public const bool PisosActivos = true;
        /// <summary>Proporción de casas de piezas (no reservadas) que pasan a ser un modelo de Tripo.</summary>
        const float ParteDeCasasTripo = 0.6f;
        /// <summary>
        /// Giro del modelo dentro de la raíz de la casa. La raíz mira con la fachada hacia -Z local; los modelos se
        /// exportan con la fachada hacia +Z (glTF), así que van girados 180°. Si en Play las casas dan la espalda a la
        /// calle, poner 0.
        /// </summary>
        const float GiroFachada = 180f;

        /// <summary>Casa de Tripo: nombre de la carpeta y dónde está su puerta pintada (0 = borde izquierdo de la fachada mirándola de frente, 1 = derecho).</summary>
        struct CasaTripo { public string nombre; public float puerta; public CasaTripo(string n, float p) { nombre = n; puerta = p; } }

        static readonly CasaTripo[] CasasTripo =
        {
            new CasaTripo("casa_estrecha", 0.82f),      // 6,5 m, tres alturas, contraventanas
            new CasaTripo("casa_alta", 0.50f),          // 8,0 m, dos plantas altas
            new CasaTripo("casa_balcon", 0.50f),        // 8,1 m, balcón de forja sobre la puerta en arco
            new CasaTripo("casa_rejas", 0.82f),         // 8,4 m, rejas abajo
            new CasaTripo("casa_porche", 0.45f),        // 8,5 m, porche de madera
            new CasaTripo("casa_dos_plantas", 0.47f),   // 9,0 m
            new CasaTripo("casa_baja", 0.50f),          // 9,1 m, una planta, mampostería
            new CasaTripo("casa_piedra_grande", 0.55f), // 9,9 m, esquinas de sillar
            new CasaTripo("casa_anexo", 0.45f),         // 10,2 m, con cochera al lado
            new CasaTripo("casa_tejadillos", 0.60f),    // 11,9 m, con tejadillo y cobertizo
        };

        static System.Random rngTripo;

        static void CosasDeTripo(Transform pueblo, Transform vida)
        {
            rngTripo = new System.Random(Semilla + 11);
            if (PisosActivos)
            {
                Pisos(pueblo, "Calles/Calle este, sur", "pisos_portal");
                Pisos(pueblo, "Calles/Calle este, norte", "pisos_balcones");
            }
            CasasDeTripo(pueblo);
            Coches(Grupo(vida, "Coches de epoca"));
            Plaza(Grupo(vida, "Bancos y papeleras"));
            FarolasDeCalle(Grupo(vida, "Farolas de calle"));
            Carretera(Grupo(vida, "Carretera"));
        }

        static float AzarT(float a, float b) => a + (float)rngTripo.NextDouble() * (b - a);

        // ------------------------------------------------------------------ Casas

        static void CasasDeTripo(Transform pueblo)
        {
            // Ancho de cada modelo, medido una vez.
            var anchos = new Dictionary<string, float>();
            foreach (var c in CasasTripo)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaTripo(c.nombre));
                if (prefab == null) { faltan.Add("casa de Tripo " + c.nombre + " (" + RutaTripo(c.nombre) + ")"); continue; }
                var prueba = UnityEngine.Object.Instantiate(prefab);
                anchos[c.nombre] = LimitesLocales(prueba).size.x;
                UnityEngine.Object.DestroyImmediate(prueba);
            }
            if (anchos.Count == 0) return;

            int puestas = 0;
            var usos = new Dictionary<string, int>();
            foreach (var fila in pueblo.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Calle ") || t.name.StartsWith("Plaza ")).ToList())
            {
                Transform reservada = null;
                foreach (Transform c in fila)
                    if (c.name.StartsWith("Casa ") && !c.name.Contains("abandonada") && c.Find("Puerta") != null) { reservada = c; break; }
                foreach (var casa in fila.Cast<Transform>().ToList())
                {
                    if (!casa.name.StartsWith("Casa ") || casa == reservada || casa.name.Contains("(") || casa.name.Contains("abandonada")) continue;   // las abandonadas se quedan: las usa la humedad
                    if (rngTripo.NextDouble() > ParteDeCasasTripo) continue;
                    var lb = LimitesLocales(casa.gameObject);
                    float ancho = lb.size.x;
                    // El modelo de ancho más parecido, sin escalarlo más de un 15 % (si no, cambiaría la altura de las plantas).
                    // Entre los que valen, el menos usado, para que no se repitan seguidos.
                    var validos = CasasTripo.Where(m => anchos.ContainsKey(m.nombre) && ancho / anchos[m.nombre] > 0.85f && ancho / anchos[m.nombre] < 1.15f).ToList();
                    if (validos.Count == 0) continue;
                    int menos = validos.Min(m => usos.TryGetValue(m.nombre, out var u) ? u : 0);
                    var candidatos = validos.Where(m => (usos.TryGetValue(m.nombre, out var u) ? u : 0) == menos).ToList();
                    var elegido = candidatos[rngTripo.Next(candidatos.Count)];
                    if (CambiarPorModelo(casa, elegido.nombre, ancho / anchos[elegido.nombre], elegido.puerta))
                    {
                        usos[elegido.nombre] = (usos.TryGetValue(elegido.nombre, out var u2) ? u2 : 0) + 1;
                        puestas++;
                    }
                }
            }
            if (puestas > 0) puestos.Add(puestas + " casas de Tripo (" + string.Join(", ", usos.Select(kv => kv.Key + " ×" + kv.Value)) + ")");
        }

        /// <summary>Vacía la raíz de la casa (las piezas de PuebloBuilder) y pone dentro el modelo, con la fachada en la línea de la calle.</summary>
        static bool CambiarPorModelo(Transform casa, string nombre, float escala, float puerta)
        {
            var ruta = RutaTripo(nombre);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta) == null) return false;
            for (int i = casa.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(casa.GetChild(i).gameObject);
            foreach (var c in casa.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);

            var m = Modelo(ruta, casa, "Modelo " + nombre, casa.position, casa.eulerAngles.y + GiroFachada, 0f, true);
            if (m == null) return false;
            m.transform.localScale = Vector3.one * escala;
            Physics.SyncTransforms();
            // La fachada (cara más cercana a la calle, -Z de la raíz) justo en la línea de la calle.
            var lb = LimitesLocalesEn(m, casa);
            m.transform.position += casa.TransformVector(new Vector3(-lb.center.x, 0f, -lb.min.z));
            var b = LimitesMundo(m);
            float suelo = Suelo(new Vector2(casa.position.x, casa.position.z)).y;
            m.transform.position += Vector3.up * (suelo - b.min.y - 0.05f);   // 5 cm hundida: no se ve la junta con el suelo
            Physics.SyncTransforms();

            // Puerta sin malla en el sitio de la pintada, para llamar (PuertaLlamable la busca por nombre).
            lb = LimitesLocalesEn(m, casa);
            var hoja = new GameObject("Puerta").transform;
            hoja.SetParent(casa, false);
            hoja.localPosition = new Vector3(lb.min.x + puerta * lb.size.x, 1.05f, lb.min.z + 0.05f);
            var col = hoja.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(1.1f, 2.1f, 0.3f);
            // El nombre de la raíz no cambia: el id de la puerta («<fila>.<casa>») tiene que seguir siendo el mismo.
            return true;
        }

        /// <summary>Caja de las mallas de go en el espacio local de otra raíz (la casa).</summary>
        static Bounds LimitesLocalesEn(GameObject go, Transform raiz)
        {
            bool hay = false; var res = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var mat = raiz.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var p = mat.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                    if (!hay) { res = new Bounds(p, Vector3.zero); hay = true; } else res.Encapsulate(p);
                }
            }
            return res;
        }

        // ------------------------------------------------------------------ Pisos

        /// <summary>
        /// Un bloque de pisos al fondo de la fila (lo más lejos de la plaza): junta las últimas casas (o corrales) hasta tener sitio, las vacía y pone
        /// el bloque en la primera, que pasa a llamarse «Casa N (pisos)». Las demás raíces se borran.
        /// </summary>
        static void Pisos(Transform pueblo, string fila, string nombre)
        {
            var f = pueblo.Find(fila);
            var ruta = RutaTripo(nombre);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (f == null || prefab == null) { if (prefab == null) faltan.Add("bloque de pisos " + nombre + " (" + ruta + ")"); return; }
            var prueba = UnityEngine.Object.Instantiate(prefab);
            float anchoModelo = LimitesLocales(prueba).size.x;
            UnityEngine.Object.DestroyImmediate(prueba);

            var hijos = f.Cast<Transform>().ToList();
            Transform reservada = hijos.FirstOrDefault(c => c.name.StartsWith("Casa ") && !c.name.Contains("abandonada") && c.Find("Puerta") != null);
            // Desde el fondo de la fila (lo más lejos de la plaza) hacia la plaza, hasta la casa reservada.
            var plaza = new Vector3(EntornoLayout.Plaza.x, 0f, EntornoLayout.Plaza.y);
            hijos = hijos.OrderByDescending(c => Vector3.Distance(new Vector3(c.position.x, 0f, c.position.z), plaza)).ToList();
            var tomadas = new List<Transform>();
            float desde = float.MaxValue, hasta = float.MinValue;
            var eje = f.childCount > 0 ? f.GetChild(0).right : Vector3.right;   // a lo largo de la fila (X local de las raíces)
            for (int i = 0; i < hijos.Count; i++)
            {
                var c = hijos[i];
                if (c == reservada) break;
                var b = LimitesMundo(c.gameObject);
                float p0 = Vector3.Dot(b.min, eje), p1 = Vector3.Dot(b.max, eje);
                tomadas.Add(c);
                desde = Mathf.Min(desde, Mathf.Min(p0, p1)); hasta = Mathf.Max(hasta, Mathf.Max(p0, p1));
                if (hasta - desde >= anchoModelo * 0.9f) break;
            }
            float hueco = hasta - desde;
            if (tomadas.Count == 0 || hueco < anchoModelo * 0.85f) { Debug.LogWarning("[Valdara] No hay sitio para «" + nombre + "» en " + fila + "."); return; }

            // La raíz que se queda: la primera tomada (la del fondo), movida al centro del hueco.
            var raiz = tomadas[0];
            var centro = raiz.position + eje * ((desde + hasta) / 2f - Vector3.Dot(raiz.position, eje));
            foreach (var c in tomadas.Skip(1)) UnityEngine.Object.DestroyImmediate(c.gameObject);
            raiz.position = new Vector3(centro.x, raiz.position.y, centro.z);
            raiz.name = "Casa " + (f.childCount + 1) + " (pisos)";   // número nuevo: no repite el de ninguna casa de la fila
            float escala = Mathf.Min(1f, hueco / anchoModelo);
            if (CambiarPorModelo(raiz, nombre, escala, 0.5f)) puestos.Add("bloque de pisos " + nombre + " al fondo de " + fila + " (propuesta)");
        }

        // ------------------------------------------------------------------ Coches, bancos, farolas

        static void Coches(Transform g)
        {
            float borde = EntornoLayout.CalleMedia - 1.15f;   // arrimado a la acera: deja 4,3 m de paso
            // (modelo, nombre, sitio, rumbo en grados: 0 = hacia el norte (+Z), 90 = hacia el este)
            var lista = new (string m, string n, Vector2 p, float yaw)[]
            {
                ("coche_utilitario", "Utilitario rojo", new Vector2(borde, -126f), 180f),          // calle Real, bajando a la plaza
                ("coche_berlina", "Berlina azul", new Vector2(-6.5f, -139f - 2.0f), 90f),           // plaza, ante el ayuntamiento
                ("coche_compacto", "Compacto blanco", new Vector2(42f, -150f + borde), 270f),       // calle Mayor
                ("todoterreno", "Todoterreno (Land Rover de Vértice, propuesta)", new Vector2(-borde, -176f), 0f),  // calle de abajo, frente al cuartel viejo
            };
            int n = 0;
            foreach (var c in lista)
            {
                // Con GiroFachada = 180 el morro del modelo es su +Z: el rumbo va tal cual (si GiroFachada pasa a 0, se gira).
                var go = Modelo(RutaTripo(c.m), g, c.n, Suelo(c.p), c.yaw + GiroFachada + 180f + AzarT(-3f, 3f), 0f, true);
                if (go == null) continue;
                var paso = Mathf.Abs(Mathf.Sin(c.yaw * Mathf.Deg2Rad)) > 0.5f ? new Vector3(1.2f, 0f, 0f) : new Vector3(0f, 0f, -1.2f);
                Despejar(go, paso);
                n++;
            }
            if (n > 0)
            {
                puestos.Add(n + " coches de época de Tripo");
                faltan.RemoveAll(f => f.StartsWith("coche de época"));
            }
        }

        /// <summary>Dos bancos a los lados de la fuente, mirándola, cada uno con su papelera.</summary>
        static void Plaza(Transform g)
        {
            var P = EntornoLayout.Plaza;
            int n = 0;
            foreach (var lado in new[] { -1f, 1f })
            {
                var pos = P + new Vector2(lado * 6.5f, -1.5f);
                // El banco mira hacia la fuente (su frente, el asiento, va hacia -X si está al este).
                var banco = Modelo(RutaTripo("banco"), g, "Banco", Suelo(pos), (lado > 0 ? 270f : 90f) + GiroFachada + 180f + AzarT(-4f, 4f), 0f, true);
                var papelera = Modelo(RutaTripo("papelera"), g, "Papelera", Suelo(pos + new Vector2(0f, 1.6f)), AzarT(0f, 360f), 0f, true);
                if (banco != null) n++;
                if (papelera != null) n++;
            }
            if (n > 0) puestos.Add("bancos y papeleras en la plaza (" + n + ")");
        }

        /// <summary>
        /// Farolas de forja por las calles, una cada ~16 m, alternando acera, con el brazo hacia el centro de la calle.
        /// Sin luz: con el apagón no hace falta; si Apagon = false, se les pone una luz como a las de la plaza.
        /// </summary>
        static void FarolasDeCalle(Transform g)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaTripo("farola_calle")) == null) { faltan.Add("farola de calle (" + RutaTripo("farola_calle") + ")"); return; }
            float acera = EntornoLayout.CalleMedia - 0.6f;
            int n = 0, k = 0;
            foreach (var calle in EntornoLayout.Calles)
            {
                var a = calle[0]; var b = calle[1];
                var d = b - a; float len = d.magnitude; var dir = d / len;
                var normal = new Vector2(-dir.y, dir.x);
                for (float s = 5f; s < len - 3f; s += 16f, k++)
                {
                    float lado = (k % 2 == 0) ? 1f : -1f;
                    var p = a + dir * s + normal * (lado * acera);
                    var brazo = new Vector3(-normal.x * lado, 0f, -normal.y * lado);   // hacia el eje de la calle
                    // El brazo sale hacia la derecha del modelo visto de frente: frente = up × brazo.
                    var frente = Vector3.Cross(Vector3.up, brazo);
                    float yaw = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
                    var f = Modelo(RutaTripo("farola_calle"), g, "Farola de calle", Suelo(p), yaw + GiroFachada + 180f, 0f, true);
                    if (f == null) continue;
                    if (Choca(f)) { UnityEngine.Object.DestroyImmediate(f); continue; }   // contra una fachada o un portal: se quita
                    n++;
                    if (!Apagon)
                    {
                        var luz = new GameObject("Luz").AddComponent<Light>();
                        luz.transform.SetParent(f.transform, false);
                        var bb = LimitesMundo(f);
                        luz.transform.position = new Vector3(p.x + brazo.x * 1.1f, bb.max.y - 0.6f, p.y + brazo.z * 1.1f);
                        luz.type = LightType.Point; luz.color = Sodio; luz.range = 10f; luz.intensity = 1.6f;
                    }
                }
            }
            if (n > 0) puestos.Add(n + " farolas de calle de Tripo" + (Apagon ? " (apagadas)" : ""));
        }

        // ------------------------------------------------------------------ Carretera

        /// <summary>
        /// La carretera del puerto (lore 4.1): entra por el norte y muere en la calle Real. Tramos de 24 m de la
        /// «carretera corregida» de Jose, desde la boca de la calle Real hacia el norte, inclinados con el terreno.
        /// </summary>
        static void Carretera(Transform g)
        {
            const string ruta = "Assets/Models/Retro/Valdara/carretera/carretera_corregida.glb";   // de Jose, ya en metros (no es de Tripo)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta) == null) { faltan.Add("carretera (" + ruta + ")"); return; }
            // Puntos del eje: de la calle Real (0, -107) hacia el puerto, por el lado de la gasolinera (11, -96).
            var eje = new[] { new Vector2(0f, -107f), new Vector2(3.5f, -84f), new Vector2(9f, -61f) };
            int n = 0;
            for (int i = 0; i + 1 < eje.Length; i++)
            {
                var a = eje[i]; var b = eje[i + 1];
                var c = (a + b) / 2f; var d = b - a;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                var t = Modelo(ruta, g, "Carretera " + (i + 1), Suelo(c), yaw - 90f, 0f, false);
                if (t == null) continue;
                // El modelo es largo en X (24 m × 8,4 m × 0,3 m): Y(-90) lleva su X al norte, luego se inclina con la
                // pendiente entre los extremos del tramo y se gira hacia el siguiente punto.
                float pend = Mathf.Atan2(Suelo(b).y - Suelo(a).y, d.magnitude) * Mathf.Rad2Deg;
                t.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-pend, 0f, 0f) * Quaternion.Euler(0f, -90f, 0f);
                // El firme 4 cm por encima del terreno en el centro del tramo (Daniel aparece encima, a 10 cm del suelo).
                Physics.SyncTransforms();
                var bb = LimitesMundo(t);
                t.transform.position += Vector3.up * (Suelo(c).y + 0.04f - 0.15f - bb.center.y);
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                n++;
            }
            if (n > 0) puestos.Add("carretera de entrada (" + n + " tramos)");
        }
    }
}
