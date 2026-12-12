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
    /// - Casas: en cada fila de PuebloBuilder, todas las casas de piezas habitadas se cambian por un modelo de
    ///   ancho parecido (escala 0,85–1,2) o, si el hueco es ancho, por dos modelos adosados. La raíz «Casa N» se queda
    ///   (mismo nombre, sitio y giro), así que siguen funcionando la puerta llamable y su id. La puerta del modelo está
    ///   pintada en la textura: se le pone una «Puerta» sin malla (solo colisión) en el sitio de la puerta pintada. No se
    ///   tocan las abandonadas (tablas en las ventanas, humedad) ni las cuatro casas del guion (vecino, dispensario, radio y
    ///   tele), que necesitan una hoja de puerta de verdad.
    /// - Pisos: dos bloques en la calle Mayor, uno a cada lado, en el tramo empedrado, como viviendas de la Compañía
    ///   (PROPUESTA sin canon: el lore no habla de pisos; si Josemi no los quiere, poner PisosActivos = false).
    /// - Coches de época, bancos y papeleras de la plaza, farolas de calle (apagadas: hay apagón; nunca delante de una puerta) y la carretera sobre el camino de entrada.
    /// Usa su propio System.Random (semilla 1987 + 11): no cambia nada de lo que ya colocaba ValdaraBuilder.
    /// </summary>
    public static partial class ValdaraBuilder
    {
        const string TV = "Assets/Models/Retro/Tripo/Valdara/";
        static string RutaTripo(string n) => TV + n + "/" + n + ".gltf";

        /// <summary>Con false no se ponen los dos bloques de pisos (son propuesta, no canon).</summary>
        public const bool PisosActivos = true;
        /// <summary>Proporción de casas de piezas (no reservadas ni abandonadas) que pasan a ser un modelo de Tripo (prueba del 12/12: con 0,6 y 0,75 salían 6–7 casas).</summary>
        const float ParteDeCasasTripo = 1f;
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
            anchosTripo = null;
            if (PisosActivos)
            {
                Pisos(pueblo, "Calles/Calle este, sur", "pisos_portal");
                Pisos(pueblo, "Calles/Calle este, norte", "pisos_balcones");
            }
            Cuartel(pueblo);
            CasasDeTripo(pueblo);
            Coches(Grupo(vida, "Coches de epoca"));
            Plaza(Grupo(vida, "Bancos y papeleras"));
            FarolasDeCalle(Grupo(vida, "Farolas de calle"));
            Carretera(Grupo(vida, "Carretera"));
        }

        static float AzarT(float a, float b) => a + (float)rngTripo.NextDouble() * (b - a);

        // ------------------------------------------------------------------ Casas

        static Dictionary<string, float> anchosTripo;
        /// <summary>Filas donde la primera casa habitada la usa el guion (PrimeraCasa en Puertas y CasaDeLaTele).</summary>
        static readonly string[] FilasConCasaDeGuion = { "Calle norte, oeste", "Plaza este norte", "Calle oeste, sur", "Calle este, sur" };

        /// <summary>Ancho de fachada de cada modelo, medido una vez (los que no están en el proyecto se apuntan y no se usan).</summary>
        static Dictionary<string, float> AnchosTripo()
        {
            if (anchosTripo != null) return anchosTripo;
            anchosTripo = new Dictionary<string, float>();
            foreach (var c in CasasTripo)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaTripo(c.nombre));
                if (prefab == null) { faltan.Add("casa de Tripo " + c.nombre + " (" + RutaTripo(c.nombre) + ")"); continue; }
                var prueba = UnityEngine.Object.Instantiate(prefab);
                anchosTripo[c.nombre] = LimitesLocales(prueba).size.x;
                UnityEngine.Object.DestroyImmediate(prueba);
            }
            return anchosTripo;
        }

        /// <summary>Ancho de la casa de piezas: el de su muro de fachada (sin el vuelo del tejado ni el balcón).</summary>
        static float AnchoDeCasa(Transform casa)
        {
            var fachada = casa.Find("Fachada");
            float w = fachada != null ? LimitesLocalesEn(fachada.gameObject, casa).size.x : 0f;
            return w > 1f ? w : LimitesLocalesEn(casa.gameObject, casa).size.x - 0.7f;
        }

        static void CasasDeTripo(Transform pueblo)
        {
            var anchos = AnchosTripo();
            if (anchos.Count == 0) return;
            var modelos = CasasTripo.Where(m => anchos.ContainsKey(m.nombre)).ToList();
            int puestas = 0, dobles = 0;
            var usos = modelos.ToDictionary(m => m.nombre, m => 0);
            int Uso(CasaTripo m) => usos[m.nombre];

            foreach (var fila in pueblo.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Calle ") || t.name.StartsWith("Plaza ")).ToList())
            {
                // Solo se reserva la casa con papel en el guion en las cuatro filas que lo tienen (vecino, dispensario,
                // radio y tele): son la primera habitada de su fila. En las demás filas se cambian todas.
                Transform reservada = null;
                if (FilasConCasaDeGuion.Contains(fila.name))
                    foreach (Transform c in fila)
                        if (c.name.StartsWith("Casa ") && !c.name.Contains("abandonada") && c.Find("Puerta") != null) { reservada = c; break; }
                foreach (var casa in fila.Cast<Transform>().ToList())
                {
                    if (!casa.name.StartsWith("Casa ") || casa == reservada || casa.name.Contains("(pisos)") || casa.name.Contains("abandonada")) continue;   // las abandonadas se quedan: las usa la humedad
                    if (rngTripo.NextDouble() > ParteDeCasasTripo) continue;
                    float ancho = AnchoDeCasa(casa);

                    // 1) Un modelo de ancho parecido: escala entre 0,85 y 1,2 (más cambiaría mucho la altura de las plantas).
                    //    Entre los que valen, el menos usado, para que salgan todos y no se repitan seguidos.
                    var uno = modelos.Where(m => ancho / anchos[m.nombre] >= 0.85f && ancho / anchos[m.nombre] <= 1.2f).ToList();
                    List<CasaTripo> elegidos = null;
                    if (uno.Count > 0)
                    {
                        int menos = uno.Min(m => Uso(m));
                        var cand = uno.Where(m => Uso(m) == menos).ToList();
                        elegidos = new List<CasaTripo> { cand[rngTripo.Next(cand.Count)] };
                    }
                    else
                    {
                        // 2) Hueco ancho: dos casas juntas (adosadas), con la misma escala.
                        var pares = new List<(CasaTripo a, CasaTripo b)>();
                        foreach (var a in modelos)
                            foreach (var b in modelos)
                            {
                                if (a.nombre == b.nombre) continue;
                                float r = ancho / (anchos[a.nombre] + anchos[b.nombre]);
                                if (r >= 0.85f && r <= 1.2f) pares.Add((a, b));
                            }
                        if (pares.Count > 0)
                        {
                            int menos = pares.Min(pr => Uso(pr.a) + Uso(pr.b));
                            var cand = pares.Where(pr => Uso(pr.a) + Uso(pr.b) == menos).ToList();
                            var pr0 = cand[rngTripo.Next(cand.Count)];
                            elegidos = new List<CasaTripo> { pr0.a, pr0.b };
                        }
                    }
                    if (elegidos == null) continue;
                    float suma = elegidos.Sum(m => anchos[m.nombre]);
                    if (CambiarPorModelos(casa, elegidos, ancho / suma))
                    {
                        foreach (var m in elegidos) usos[m.nombre]++;
                        puestas++;
                        if (elegidos.Count > 1) dobles++;
                    }
                }
            }
            if (puestas > 0)
                puestos.Add(puestas + " casas de Tripo" + (dobles > 0 ? " (" + dobles + " con dos modelos juntos)" : "") + ": "
                            + string.Join(", ", usos.Where(kv => kv.Value > 0).Select(kv => kv.Key + " ×" + kv.Value)));
            var sinUsar = usos.Where(kv => kv.Value == 0).Select(kv => kv.Key).ToList();
            if (sinUsar.Count > 0) Debug.Log("[Valdara] Casas de Tripo sin sitio esta vez: " + string.Join(", ", sinUsar));
        }

        /// <summary>
        /// Vacía la raíz de la casa (las piezas de PuebloBuilder) y pone dentro uno o dos modelos seguidos, con la misma
        /// escala, llenando el ancho y con la fachada en la línea de la calle. La «Puerta» (sin malla) va sobre la puerta
        /// pintada del primero.
        /// </summary>
        static bool CambiarPorModelos(Transform casa, List<CasaTripo> modelos, float escala)
        {
            if (modelos.Any(m => AssetDatabase.LoadAssetAtPath<GameObject>(RutaTripo(m.nombre)) == null)) return false;
            for (int i = casa.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(casa.GetChild(i).gameObject);
            foreach (var c in casa.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            float suelo = Suelo(new Vector2(casa.position.x, casa.position.z)).y;

            var puestosAqui = new List<GameObject>();
            foreach (var m in modelos)
            {
                var go = Modelo(RutaTripo(m.nombre), casa, "Modelo " + m.nombre, casa.position, casa.eulerAngles.y + GiroFachada, 0f, true);
                if (go == null) return false;
                go.transform.localScale = Vector3.one * escala;
                puestosAqui.Add(go);
            }
            Physics.SyncTransforms();
            // Anchos ya escalados y colocación de izquierda a derecha (X de la raíz), centrados en la raíz.
            var cajas = puestosAqui.Select(go => LimitesLocalesEn(go, casa)).ToList();
            float total = cajas.Sum(b => b.size.x), x = -total / 2f;
            for (int i = 0; i < puestosAqui.Count; i++)
            {
                var go = puestosAqui[i]; var lb = cajas[i];
                float cx = x + lb.size.x / 2f; x += lb.size.x;
                // La fachada (la cara más cercana a la calle, -Z de la raíz) justo en la línea de la calle.
                go.transform.position += casa.TransformVector(new Vector3(cx - lb.center.x, 0f, -lb.min.z));
                var b = LimitesMundo(go);
                go.transform.position += Vector3.up * (suelo - b.min.y - 0.05f);   // 5 cm hundida: no se ve la junta con el suelo
            }
            Physics.SyncTransforms();

            var l0 = LimitesLocalesEn(puestosAqui[0], casa);
            var hoja = new GameObject("Puerta").transform;
            hoja.SetParent(casa, false);
            hoja.localPosition = new Vector3(l0.min.x + modelos[0].puerta * l0.size.x, 1.05f, l0.min.z + 0.05f);
            hoja.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.1f, 2.1f, 0.3f);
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
        /// Un bloque de pisos en la fila, en el tramo empedrado: junta casas seguidas desde la casa reservada (la primera
        /// habitada) hacia el fondo, hasta tener sitio, las vacía y pone el bloque en la primera, que pasa a llamarse
        /// «Casa N (pisos)». Las demás raíces se borran. No se va al final de la fila porque ahí se acaba el empedrado.
        /// </summary>
        static void Pisos(Transform pueblo, string fila, string nombre)
        {
            var f = pueblo.Find(fila);
            var ruta = RutaTripo(nombre);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (prefab == null) { faltan.Add("bloque de pisos " + nombre + " (" + ruta + ")"); return; }
            if (f == null) return;
            var prueba = UnityEngine.Object.Instantiate(prefab);
            float anchoModelo = LimitesLocales(prueba).size.x;
            UnityEngine.Object.DestroyImmediate(prueba);

            // De la plaza hacia el fondo.
            var plaza = new Vector3(EntornoLayout.Plaza.x, 0f, EntornoLayout.Plaza.y);
            var hijos = f.Cast<Transform>().OrderBy(c => Vector3.Distance(new Vector3(c.position.x, 0f, c.position.z), plaza)).ToList();
            int r = hijos.FindIndex(c => c.name.StartsWith("Casa ") && !c.name.Contains("abandonada") && c.Find("Puerta") != null);
            var eje = f.childCount > 0 ? f.GetChild(0).right : Vector3.right;   // a lo largo de la fila (X local de las raíces)
            var tomadas = new List<Transform>();
            float desde = float.MaxValue, hasta = float.MinValue;
            // Se deja una casa de piezas entre la reservada y el bloque, y se para antes de los últimos 6 m de la calle.
            for (int i = r + 2; i < hijos.Count; i++)
            {
                var c = hijos[i];
                var b = LimitesMundo(c.gameObject);
                float p0 = Vector3.Dot(b.min, eje), p1 = Vector3.Dot(b.max, eje);
                tomadas.Add(c);
                desde = Mathf.Min(desde, Mathf.Min(p0, p1)); hasta = Mathf.Max(hasta, Mathf.Max(p0, p1));
                if (hasta - desde >= anchoModelo * 0.95f) break;
            }
            float hueco = hasta - desde;
            if (tomadas.Count == 0 || hueco < anchoModelo * 0.8f) { Debug.LogWarning("[Valdara] No hay sitio para «" + nombre + "» en " + fila + "."); return; }

            var raiz = tomadas[0];
            var centro = raiz.position + eje * ((desde + hasta) / 2f - Vector3.Dot(raiz.position, eje));
            foreach (var c in tomadas.Skip(1)) UnityEngine.Object.DestroyImmediate(c.gameObject);
            raiz.position = new Vector3(centro.x, raiz.position.y, centro.z);
            raiz.name = "Casa " + (f.childCount + 1) + " (pisos)";   // número nuevo: no repite el de ninguna casa de la fila
            float escala = Mathf.Min(1f, hueco / anchoModelo);
            if (CambiarPorModelos(raiz, new List<CasaTripo> { new CasaTripo(nombre, 0.5f) }, escala))
                puestos.Add("bloque de pisos " + nombre + " en " + fila + " (propuesta)");
        }

        // ------------------------------------------------------------------ Cuartel viejo

        /// <summary>
        /// El cuartel viejo de la Guardia Civil (plano, 19; «cerrado en 1980»): las primeras casas de la calle de abajo,
        /// lado oeste, según se baja de la plaza, pasan a ser una casa grande de Tripo (la de los tejadillos, o la del
        /// anexo si no cabe). La raíz se llama «Cuartel viejo de la Guardia Civil»: no empieza por «Casa », así que su
        /// puerta no se puede llamar (está cerrado). Falta el letrero: se apunta en «faltan».
        /// </summary>
        static void Cuartel(Transform pueblo)
        {
            var f = pueblo.Find("Calles/Calle sur, oeste");
            var anchos = AnchosTripo();
            if (f == null || anchos.Count == 0) return;
            var plaza = new Vector3(EntornoLayout.Plaza.x, 0f, EntornoLayout.Plaza.y);
            var hijos = f.Cast<Transform>().OrderBy(c => Vector3.Distance(new Vector3(c.position.x, 0f, c.position.z), plaza)).ToList();
            var eje = f.childCount > 0 ? f.GetChild(0).right : Vector3.right;
            var tomadas = new List<Transform>();
            float desde = float.MaxValue, hasta = float.MinValue;
            foreach (var c in hijos)
            {
                var b = LimitesMundo(c.gameObject);
                float p0 = Vector3.Dot(b.min, eje), p1 = Vector3.Dot(b.max, eje);
                tomadas.Add(c);
                desde = Mathf.Min(desde, Mathf.Min(p0, p1)); hasta = Mathf.Max(hasta, Mathf.Max(p0, p1));
                if (hasta - desde >= 10.5f) break;
            }
            float hueco = hasta - desde - 0.7f;   // sin el vuelo del tejado
            var modelo = new[] { "casa_tejadillos", "casa_anexo", "casa_piedra_grande" }
                .Where(m => anchos.ContainsKey(m)).OrderBy(m => Mathf.Abs(hueco / anchos[m] - 1f)).FirstOrDefault();
            if (modelo == null || tomadas.Count == 0) return;
            float escala = Mathf.Clamp(hueco / anchos[modelo], 0.8f, 1.2f);
            var raiz = tomadas[0];
            var centro = raiz.position + eje * ((desde + hasta) / 2f - Vector3.Dot(raiz.position, eje));
            foreach (var c in tomadas.Skip(1)) UnityEngine.Object.DestroyImmediate(c.gameObject);
            raiz.position = new Vector3(centro.x, raiz.position.y, centro.z);
            raiz.name = "Cuartel viejo de la Guardia Civil";
            var puerta = CasasTripo.FirstOrDefault(m => m.nombre == modelo).puerta;
            if (CambiarPorModelos(raiz, new List<CasaTripo> { new CasaTripo(modelo, puerta) }, escala))
                puestos.Add("cuartel viejo de la Guardia Civil (" + modelo + ") en la calle de abajo");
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
        /// Ninguna delante de una puerta (ni de piezas ni de modelo): si cae a menos de 2 m de una, se corre por la acera.
        /// Sin luz: con el apagón no hace falta; si Apagon = false, se les pone una luz como a las de la plaza.
        /// </summary>
        static void FarolasDeCalle(Transform g)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaTripo("farola_calle")) == null) { faltan.Add("farola de calle (" + RutaTripo("farola_calle") + ")"); return; }
            var pueblo = GameObject.Find("PUEBLO DE VALDARA");
            var puertas = pueblo != null
                ? pueblo.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Puerta" || t.name == "PuertaCristal" || t.name == "Porton").Select(t => new Vector2(t.position.x, t.position.z)).ToList()
                : new List<Vector2>();
            bool LibreDePuertas(Vector2 p) => puertas.All(q => Vector2.Distance(p, q) > 2.2f);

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
                    // Se prueba en el sitio y, si hay una puerta cerca, corriéndola por la acera hasta 4 m a cada lado.
                    Vector2? sitio = null;
                    foreach (var corrimiento in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4f, -4f })
                    {
                        var q = a + dir * Mathf.Clamp(s + corrimiento, 2f, len - 2f) + normal * (lado * acera);
                        if (LibreDePuertas(q)) { sitio = q; break; }
                    }
                    if (!sitio.HasValue) continue;
                    var p = sitio.Value;
                    var brazo = new Vector3(-normal.x * lado, 0f, -normal.y * lado);   // hacia el eje de la calle
                    // El brazo sale hacia la derecha del modelo visto de frente: frente = up × brazo.
                    var frente = Vector3.Cross(Vector3.up, brazo);
                    float yaw = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
                    var f = Modelo(RutaTripo("farola_calle"), g, "Farola de calle", Suelo(p), yaw + GiroFachada + 180f, 0f, true);
                    if (f == null) continue;
                    if (Choca(f)) { UnityEngine.Object.DestroyImmediate(f); continue; }   // contra una fachada, un coche o un escalón: se quita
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

        const string RutaCarretera = "Assets/Models/Retro/Valdara/carretera/carretera_corregida.glb";   // de Jose, ya en metros (no es de Tripo)
        /// <summary>Largo útil de cada tramo: el modelo mide 24 m; se solapan 1,5 m para que no se vea la junta en las curvas.</summary>
        const float PasoCarretera = 22.5f;
        /// <summary>
        /// El modelo tiene la base a 0, el asfalto a 0,15 m y bordillo y arcén a 0,30 m: sobre el terreno hacía un escalón
        /// de 30 cm (prueba del 12/12). Se aplasta en alto a un 35 % (bordillo de 10 cm) y el asfalto queda a ras.
        /// </summary>
        const float AplastarCarretera = 0.35f;
        const float AsfaltoSobreBase = 0.15f * AplastarCarretera;

        /// <summary>
        /// La carretera por la que llega la furgoneta: sigue el camino de tierra que entra en la calle Real
        /// (EntornoLayout.Senderos[1], de la calle hacia la casa de Daniel) durante tres tramos y luego sigue la pista.
        /// Cada tramo va con el rumbo del camino, inclinado con la pendiente y el peralte del terreno, y subido lo justo
        /// para que el asfalto no quede por debajo del terreno en ningún punto.
        /// </summary>
        static void Carretera(Transform g)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaCarretera) == null) { faltan.Add("carretera (" + RutaCarretera + ")"); return; }
            // El camino, empezando por la calle Real (sentido contrario al de EntornoLayout).
            var camino = EntornoLayout.Senderos[1].Reverse().ToList();
            const int Tramos = 3;
            int n = 0;
            for (int i = 0; i < Tramos; i++)
            {
                float s0 = i * PasoCarretera, s1 = s0 + 24f;
                var a = PuntoDelCamino(camino, s0); var b = PuntoDelCamino(camino, s1);
                if ((b - a).sqrMagnitude < 1f) break;
                var c = (a + b) / 2f; var d = (b - a).normalized;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                var lado = new Vector2(d.y, -d.x);   // derecha según se avanza
                // Pendiente (entre los extremos) y peralte (entre los dos bordes, en el centro).
                float pend = Mathf.Atan2(Suelo(b).y - Suelo(a).y, Vector2.Distance(a, b)) * Mathf.Rad2Deg;
                float per = Mathf.Atan2(Suelo(c + lado * 4.2f).y - Suelo(c - lado * 4.2f).y, 8.4f) * Mathf.Rad2Deg;
                var t = Modelo(RutaCarretera, g, "Carretera " + (i + 1), Suelo(c), 0f, 0f, false);
                if (t == null) continue;
                t.transform.localScale = Vector3.Scale(t.transform.localScale, new Vector3(1f, AplastarCarretera, 1f));
                // El modelo es largo en su X: Y(-90) lleva su X hacia +Z (el rumbo), X(-pend) la sube con la cuesta y
                // Z(per) levanta el borde derecho si el terreno sube por ese lado.
                t.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-pend, 0f, per) * Quaternion.Euler(0f, -90f, 0f) * t.transform.rotation;
                Physics.SyncTransforms();
                // Base del modelo en el plano del tramo; se sube lo que haga falta para que el asfalto quede por encima
                // del terreno en 15 puntos (5 a lo largo × 3 a lo ancho), 1,5 cm por encima.
                var arriba = t.transform.up; var origen = t.transform.position;
                float subir = float.MinValue;
                for (int u = 0; u <= 4; u++)
                    for (int v = -1; v <= 1; v++)
                    {
                        var q = Vector2.Lerp(a, b, u / 4f) + lado * (v * 2.3f);
                        var enPlano = new Vector3(q.x, 0f, q.y);
                        // Altura del plano de la base en ese punto (plano que pasa por origen con normal «arriba»).
                        float yPlano = origen.y - (arriba.x * (enPlano.x - origen.x) + arriba.z * (enPlano.z - origen.z)) / Mathf.Max(arriba.y, 0.2f);
                        subir = Mathf.Max(subir, Suelo(q).y + 0.015f - (yPlano + AsfaltoSobreBase));
                    }
                t.transform.position += Vector3.up * subir;
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                foreach (var tr in t.GetComponentsInChildren<Transform>(true)) tr.gameObject.isStatic = true;
                n++;
            }
            Physics.SyncTransforms();
            if (n > 0) puestos.Add("carretera de entrada sobre el camino de tierra (" + n + " tramos)");
        }

        /// <summary>Punto del camino a s metros de su principio (más allá del final, sigue en línea recta).</summary>
        static Vector2 PuntoDelCamino(List<Vector2> camino, float s)
        {
            for (int i = 0; i + 1 < camino.Count; i++)
            {
                float l = Vector2.Distance(camino[i], camino[i + 1]);
                if (s <= l || i + 2 == camino.Count) return camino[i] + (camino[i + 1] - camino[i]).normalized * s;
                s -= l;
            }
            return camino[camino.Count - 1];
        }

        /// <summary>El suelo donde se pisa: el terreno o, si pasa por ahí, la carretera (para la furgoneta y Daniel).</summary>
        static Vector3 SueloFirme(Vector2 xz)
        {
            var p = Suelo(xz);
            Physics.SyncTransforms();
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                var t = h.transform;
                while (t != null && !t.name.StartsWith("Carretera")) t = t.parent;
                if (t != null && h.point.y > p.y) p.y = h.point.y;
            }
            return p;
        }
    }
}
