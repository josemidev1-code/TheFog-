using System.Collections.Generic;
using System.Linq;
using TheFog.EditorTools.Entorno;
using UnityEditor;
using UnityEngine;

namespace TheFog.EditorTools.Valdara
{
    /// <summary>
    /// Ambientación de Valdara (pedido de Jose, 12/12/2026: «le falta árboles, fuentes, parques, carreteras, bosque,
    /// vegetación… lo de un pueblo»). Solo con modelos que ya están en el proyecto:
    /// - Monte alrededor del pueblo con el kit del bosque (pinos, árboles de hoja, secos hacia la mina, rocas, troncos,
    ///   arbustos y hierba), más espeso cuanto más lejos de las casas. Además se copia de TorreDaniel el «ENTORNO TRIPO»
    ///   (encinas, pinos, postes de luz del camino), para que el monte sea el mismo que se ve desde la torre.
    /// - Paseo de árboles a los lados de la carretera de entrada, y el nogal donde aparca Daniel (lore 4.1).
    /// - Malas hierbas al pie de las fachadas y en los patios de detrás, y ortigas y arbustos secos en los solares.
    /// - Corrales con valla de madera detrás de las casas: los de la calle de abajo (plano, 21) y el del abuelo (16).
    /// - El cuartel viejo de la Guardia Civil (plano, 19) en la calle de abajo, con un modelo de Tripo.
    /// Lo que no tiene modelo (lavadero, surtidor, poste de la parada, cabina, jaulas…) no se sustituye: se apunta en
    /// «faltan» con su tamaño. Usa su propio System.Random (1987 + 23): lo anterior no se mueve.
    /// </summary>
    public static partial class ValdaraBuilder
    {
        const string KitBosque = "Assets/Models/Retro/Bosque/Modelos/";
        /// <summary>Hasta dónde llega el monte desde la plaza (con la niebla de Valdara, a 60–70 m ya no se ve nada).</summary>
        const float RadioMonte = 115f;
        const float CeldaMonte = 6.5f;

        static System.Random rngAmb;
        static readonly List<Vector3> ocupadoAmb = new List<Vector3>();   // x, z, radio
        static readonly List<Rect> plantas = new List<Rect>();            // planta de cada edificio del pueblo
        static readonly Dictionary<Mesh, Vector3> troncosAmb = new Dictionary<Mesh, Vector3>();

        static void Ambiente(Transform pueblo)
        {
            rngAmb = new System.Random(Semilla + 23);
            ocupadoAmb.Clear(); troncosAmb.Clear();
            Physics.SyncTransforms();
            Plantas(pueblo);
            // Lo que ya hay en el monte copiado de la torre: no se planta encima. Y lo que ese monte tenga pegado a la
            // carretera (allí solo había un sendero de 1 m) se quita: un pino quedaba en el mismo bordillo (prueba del 12/12).
            var entorno = GameObject.Find("ENTORNO TRIPO");
            if (entorno != null)
            {
                var monte = entorno.transform.Find("Monte");
                int quitados = 0;
                if (monte != null)
                    for (int i = monte.childCount - 1; i >= 0; i--)
                    {
                        var t = monte.GetChild(i);
                        if (DistanciaACarretera(new Vector2(t.position.x, t.position.z)) < MargenCarretera) { UnityEngine.Object.DestroyImmediate(t.gameObject); quitados++; }
                    }
                if (quitados > 0) Debug.Log("[Valdara] Quitados " + quitados + " árboles, rocas o matas del monte de la torre que pisaban la carretera.");
                foreach (Transform grupo in entorno.transform)
                    foreach (Transform t in grupo) ocupadoAmb.Add(new Vector3(t.position.x, t.position.z, 2.5f));
            }

            var raiz = new GameObject("AMBIENTE DE VALDARA").transform;
            int arboles = Monte(Grupo(raiz, "Monte"));
            int paseo = Paseo(Grupo(raiz, "Paseo de la entrada"));
            int bajo = Sotobosque(Grupo(raiz, "Sotobosque"));
            int hierbas = HierbaEnElPueblo(Grupo(raiz, "Hierba del pueblo"));
            int corrales = Corrales(Grupo(raiz, "Corrales"));
            puestos.Add("ambiente: " + arboles + " árboles en el monte, " + paseo + " en el paseo y el nogal, " + bajo
                        + " rocas, troncos y arbustos, " + hierbas + " matas en el pueblo, " + corrales + " corrales");

            faltan.Add("lavadero cubierto de la calle de la Fuente (plano, 18): tejadillo sobre cuatro pilares y dos pilas de piedra, unos 8 × 4 m");
            faltan.Add("surtidor de manivela de la gasolinera (plano, 1), 1,8 m, y su caseta, 3 × 2,5 m");
            faltan.Add("poste de la parada del coche de línea con disco y horario de chapa (plano, 2), 2,4 m, y banco de piedra de 1,6 m");
            faltan.Add("cabina de teléfono de Telefónica de los 80 (plano, 15), 1 × 1 × 2,3 m");
            faltan.Add("jaulas de conejos vacías del corral del abuelo, 1 × 0,6 × 0,8 m");
            faltan.Add("letrero «CASA CUARTEL / TODO POR LA PATRIA» del cuartel viejo, 2,5 × 0,6 m");
            faltan.Add("nogal (12 m, copa ancha): se ha puesto un árbol de hoja del kit del bosque en su lugar");
            faltan.Add("chopos o álamos para el río y la entrada (el paseo usa los árboles de hoja del kit)");
        }

        static float AzarA(float a, float b) => a + (float)rngAmb.NextDouble() * (b - a);
        static T Uno<T>(IList<T> l) => l[rngAmb.Next(l.Count)];
        static float Suave(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        /// <summary>Planta (rectángulo en XZ) de todo lo construido en el pueblo: casas, corrales, edificios de la plaza.</summary>
        static void Plantas(Transform pueblo)
        {
            plantas.Clear();
            foreach (var t in pueblo.GetComponentsInChildren<Transform>(true))
            {
                if (t.parent == null) continue;
                bool edificio = t.name.StartsWith("Casa ") || t.name == "Corral" || t.name.StartsWith("Cuartel")
                                || (t.parent.name == "Plaza mayor" && t.GetComponentInChildren<Renderer>() != null && t.name != "Farola");
                if (!edificio) continue;
                var b = LimitesMundo(t.gameObject);
                if (b.size.sqrMagnitude < 0.01f) continue;
                plantas.Add(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
            }
        }

        static bool EnEdificio(Vector2 p, float margen)
        {
            foreach (var r in plantas)
                if (p.x > r.xMin - margen && p.x < r.xMax + margen && p.y > r.yMin - margen && p.y < r.yMax + margen) return true;
            return false;
        }

        static bool LibreAmb(Vector2 p, float r)
        {
            foreach (var o in ocupadoAmb)
                if ((p.x - o.x) * (p.x - o.x) + (p.y - o.y) * (p.y - o.y) < (r + o.z) * (r + o.z) * 0.25f) return false;
            return true;
        }

        /// <summary>Distancia a los caminos y a la carretera (el camino de la casa de Daniel lleva la carretera encima).</summary>
        static float DistanciaACaminos(Vector2 p) => Mathf.Min(EntornoLayout.SenderoDistance(p), EntornoLayout.CalleDistance(p));

        /// <summary>La carretera mide 4,2 m a cada lado del eje; un árbol necesita además sitio para la copa.</summary>
        const float MargenCarretera = 9.5f;

        /// <summary>Distancia al eje del tramo asfaltado (los tres tramos de Carretera(), ~70 m desde la calle Real).</summary>
        static float DistanciaACarretera(Vector2 p)
        {
            var camino = EntornoLayout.Senderos[1].Reverse().ToList();
            float d = float.MaxValue;
            for (float s = 0f; s < 70f; s += 4f)
                d = Mathf.Min(d, EntornoLayout.SegmentDistance(p, PuntoDelCamino(camino, s), PuntoDelCamino(camino, s + 4f)));
            return d;
        }

        static List<GameObject> KitAmb(params string[] nombres)
        {
            var l = new List<GameObject>();
            foreach (var n in nombres)
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(KitBosque + n + ".fbx");
                if (g != null) l.Add(g);
            }
            return l;
        }

        /// <summary>Planta un modelo del kit conservando el giro y la escala de su raíz (los FBX traen su propio giro).</summary>
        static GameObject PlantarAmb(GameObject prefab, Transform padre, Vector2 xz, float escala, float hundir, float inclinar = 0f)
        {
            var go = PrefabUtility.InstantiatePrefab(prefab, padre) as GameObject;
            if (go == null) go = UnityEngine.Object.Instantiate(prefab, padre);
            go.name = prefab.name;
            var giro = Quaternion.Euler(AzarA(-inclinar, inclinar), AzarA(0f, 360f), AzarA(-inclinar, inclinar));
            go.transform.SetPositionAndRotation(Suelo(xz) + Vector3.down * hundir * escala, giro * prefab.transform.localRotation);
            go.transform.localScale = prefab.transform.localScale * escala;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            return go;
        }

        /// <summary>Cápsula en el tronco, medida en la malla entre 0,7 y 1,8 m (Daniel choca con el tronco y pasa bajo las ramas).</summary>
        static void TroncoAmb(GameObject go)
        {
            var mf = go.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var mesh = mf.sharedMesh;
            if (!troncosAmb.TryGetValue(mesh, out var t))
            {
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (var v in mesh.vertices)
                {
                    if (v.y < 0.7f || v.y > 1.8f) continue;
                    minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x); minZ = Mathf.Min(minZ, v.z); maxZ = Mathf.Max(maxZ, v.z);
                }
                t = minX > maxX ? new Vector3(0f, 0f, 0.35f)
                    : new Vector3((minX + maxX) / 2f, (minZ + maxZ) / 2f, Mathf.Clamp(Mathf.Min(maxX - minX, maxZ - minZ) / 2f, 0.18f, 1.1f));
                troncosAmb[mesh] = t;
            }
            var c = mf.gameObject.AddComponent<CapsuleCollider>();
            c.direction = 1; c.radius = t.z; c.height = 6f; c.center = new Vector3(t.x, 2.6f, t.y);
        }

        /// <summary>Deja de dibujarse cuando ocupa menos de «corte» de la altura de pantalla (como en el bosque).</summary>
        static void LodAmb(GameObject go, float corte)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var lg = go.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(corte, rs) });
            lg.RecalculateBounds();
        }

        /// <summary>Si el tronco (no la copa) toca algo que no sea el terreno, el árbol sobra.</summary>
        static bool TroncoChoca(Vector2 p)
        {
            var b = Suelo(p);
            foreach (var h in Physics.OverlapCapsule(b + Vector3.up * 0.5f, b + Vector3.up * 2.5f, 0.7f, ~0, QueryTriggerInteraction.Ignore))
                if (!(h is TerrainCollider)) return true;
            return false;
        }

        // ------------------------------------------------------------------ Monte

        /// <summary>
        /// Rejilla alrededor del pueblo: nada a menos de 7 m de las casas, claro hasta 25 m y espeso más allá. Manchas de
        /// pinar y de árboles de hoja; hacia el sur (la mina) cada vez más secos. Ni en los caminos ni en la carretera.
        /// </summary>
        static int Monte(Transform g)
        {
            var pinos = KitAmb("Pino_A", "Pino_B", "Pino_C", "Pino_D");
            var pinosSecos = KitAmb("Pino_A_Seco", "Pino_B_Seco", "Pino_C_Seco", "Pino_D_Seco");
            var hoja = KitAmb("Arbol_A", "Arbol_B", "Arbol_C", "Arbol_D", "Arbol_E", "Arbol_F", "Arbol_G");
            var hojaSeca = KitAmb("Arbol_A_Seco", "Arbol_B_Seco", "Arbol_C_Seco", "Arbol_D_Seco", "Arbol_E_Seco", "Arbol_F_Seco", "Arbol_G_Seco");
            if (pinos.Count + hoja.Count == 0) { faltan.Add("árboles del kit del bosque (" + KitBosque + ")"); return 0; }
            var P = EntornoLayout.Plaza;
            int n = 0;
            for (float x = P.x - RadioMonte; x <= P.x + RadioMonte; x += CeldaMonte)
            for (float z = P.y - RadioMonte; z <= P.y + RadioMonte; z += CeldaMonte)
            {
                var p = new Vector2(x, z) + new Vector2(AzarA(-0.42f, 0.42f), AzarA(-0.42f, 0.42f)) * CeldaMonte;
                float tirada = (float)rngAmb.NextDouble(), tipo = (float)rngAmb.NextDouble(), seco = (float)rngAmb.NextDouble();
                if (Vector2.Distance(p, P) > RadioMonte) continue;
                float d = EntornoLayout.PuebloDistance(p);
                float densidad = d < 7f ? 0f : Mathf.Lerp(0.18f, 0.8f, Suave(10f, 30f, d));
                if (tirada > densidad) continue;
                if (DistanciaACaminos(p) < 6.5f || DistanciaACarretera(p) < MargenCarretera || EnEdificio(p, 4f) || !LibreAmb(p, 2.4f)) continue;
                if (Vector2.Distance(p, Llegada) < 12f || Vector2.Distance(p, new Vector2(11f, -96f)) < 9f) continue;   // furgoneta y gasolinera
                float pinar = Suave(0.38f, 0.55f, Mathf.PerlinNoise(p.x * 0.011f + 201f, p.y * 0.011f + 47f));
                bool esPino = tipo < Mathf.Lerp(0.2f, 0.9f, pinar);
                // Hacia la mina (sur) el monte se muere: secos del 20 % al 85 %.
                bool esSeco = seco < Mathf.Lerp(0.2f, 0.85f, Suave(-185f, -260f, p.y));
                var lista = esPino ? (esSeco ? pinosSecos : pinos) : (esSeco ? hojaSeca : hoja);
                if (lista.Count == 0) lista = esPino ? pinos : hoja;
                if (lista.Count == 0) continue;
                var go = PlantarAmb(Uno(lista), g, p, AzarA(0.75f, 1.08f), 0.2f, 2f);
                TroncoAmb(go);
                LodAmb(go, 0.03f);
                ocupadoAmb.Add(new Vector3(p.x, p.y, 2.4f));
                n++;
            }
            return n;
        }

        /// <summary>
        /// Paseo de árboles de hoja (casi todos ya sin hoja: es noviembre) a los dos lados de la carretera, desde la calle
        /// Real hacia fuera, y el nogal bajo el que aparca Daniel.
        /// </summary>
        static int Paseo(Transform g)
        {
            var hoja = KitAmb("Arbol_A", "Arbol_C", "Arbol_E", "Arbol_G");
            var desnudos = KitAmb("Arbol_A_Seco", "Arbol_C_Seco", "Arbol_E_Seco", "Arbol_G_Seco");
            if (hoja.Count + desnudos.Count == 0) return 0;
            int n = 0;
            var camino = EntornoLayout.Senderos[1].Reverse().ToList();
            for (float s = 9f; s <= 66f; s += 8.5f)
            {
                var a = PuntoDelCamino(camino, s); var b = PuntoDelCamino(camino, s + 0.5f);
                var d = (b - a).normalized; var lado = new Vector2(d.y, -d.x);
                foreach (float l in new[] { -1f, 1f })
                {
                    var p = a + lado * (l * 6.8f);
                    if (EnEdificio(p, 2f) || TroncoChoca(p) || Vector2.Distance(p, Llegada) < 5f) continue;
                    var lista = rngAmb.NextDouble() < 0.75 && desnudos.Count > 0 ? desnudos : hoja;
                    var go = PlantarAmb(Uno(lista), g, p, AzarA(0.85f, 1.0f), 0.2f, 1.5f);
                    TroncoAmb(go);
                    ocupadoAmb.Add(new Vector3(p.x, p.y, 2.4f));
                    n++;
                }
            }
            // El nogal (lore 4.1): copa ancha sobre la furgoneta. El viernes la tiene toda en el suelo; aquí aún con hoja.
            var nogal = new Vector2(Llegada.x - 5.2f, Llegada.y - 1.5f);
            if (hoja.Count > 0 && !TroncoChoca(nogal))
            {
                var go = PlantarAmb(hoja[0], g, nogal, 1.2f, 0.2f);
                go.name = "Nogal (árbol del kit, falta modelo)";
                TroncoAmb(go);
                ocupadoAmb.Add(new Vector3(nogal.x, nogal.y, 3f));
                n++;
            }
            return n;
        }

        /// <summary>Rocas, troncos caídos, tocones y arbustos en el monte, y una orla de arbustos y hierba en el borde del pueblo.</summary>
        static int Sotobosque(Transform g)
        {
            var rocas = KitAmb("Roca_01", "Roca_02", "Roca_03", "Roca_05", "Roca_07", "Roca_01_Musgo", "Roca_03_Musgo", "Roca_06_Musgo", "Roca_08_Musgo");
            var troncos = KitAmb("Tronco_A", "Tronco_B", "Tronco_C", "Tronco_A_Musgo", "Tronco_B_Musgo", "Tocon_A", "Tocon_A_Musgo", "Rama_Caida");
            var arbustos = KitAmb("Arbusto_A", "Arbusto_A_Seco", "Arbusto_B_Seco", "Arbusto_C_Seco");
            var hierba = KitAmb("Hierba_A", "Hierba_B", "Hierba_C", "Hierba_Mancha", "Hierba_A_Seca", "Hierba_B_Seca", "Hierba_C_Seca", "Hierba_Mancha_Seca");
            var P = EntornoLayout.Plaza;
            int n = 0;
            Vector2 Punto(float dMin, float dMax)
            {
                for (int i = 0; i < 30; i++)
                {
                    var p = P + new Vector2(AzarA(-RadioMonte, RadioMonte), AzarA(-RadioMonte, RadioMonte));
                    float d = EntornoLayout.PuebloDistance(p);
                    if (d >= dMin && d <= dMax && DistanciaACaminos(p) > 4.5f && DistanciaACarretera(p) > 5.2f && !EnEdificio(p, 1f)) return p;
                }
                return new Vector2(float.NaN, float.NaN);
            }
            void Poner(List<GameObject> lista, int cuantas, float dMin, float dMax, float r, float e0, float e1, bool malla)
            {
                if (lista.Count == 0) return;
                for (int i = 0; i < cuantas; i++)
                {
                    var p = Punto(dMin, dMax);
                    if (float.IsNaN(p.x) || !LibreAmb(p, r)) continue;
                    var go = PlantarAmb(Uno(lista), g, p, AzarA(e0, e1), 0.1f, 4f);
                    if (malla) foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    LodAmb(go, malla ? 0.02f : 0.04f);
                    ocupadoAmb.Add(new Vector3(p.x, p.y, r));
                    n++;
                }
            }
            Poner(rocas, 70, 9f, 110f, 1.6f, 0.5f, 1.4f, true);
            Poner(troncos, 45, 12f, 110f, 1.4f, 0.8f, 1.1f, true);
            Poner(arbustos, 260, 3f, 110f, 0.8f, 0.6f, 1.3f, false);
            Poner(hierba, 420, 1f, 60f, 0.5f, 0.7f, 1.4f, false);
            return n;
        }

        // ------------------------------------------------------------------ Dentro del pueblo

        /// <summary>
        /// Malas hierbas al pie de las fachadas (en la junta con la calle), y hierba seca, ortigas y algún arbusto en los
        /// patios y solares de detrás de las casas. Nada en mitad de la calle ni dentro de una casa.
        /// </summary>
        static int HierbaEnElPueblo(Transform g)
        {
            var pie = KitAmb("Hierba_A_Seca", "Hierba_B_Seca", "Hierba_C_Seca", "Hierba_Mancha_Seca", "Hierba_A", "Hierba_C");
            var solar = KitAmb("Hierba_Mancha", "Hierba_Mancha_Seca", "Hierba_B", "Arbusto_A_Seco", "Arbusto_C_Seco");
            var poly = new[] { "Assets/Models/Optimized/PolyHaven/nettle_plant/nettle_plant.gltf", "Assets/Models/Optimized/PolyHaven/weed_plant_02/weed_plant_02.gltf",
                               "Assets/Models/Retro/PolyHaven/grass_medium_01/grass_medium_01_1k.gltf", "Assets/Models/Retro/PolyHaven/grass_medium_02/grass_medium_02_1k.gltf" }
                       .Select(r => AssetDatabase.LoadAssetAtPath<GameObject>(r)).Where(x => x != null).ToList();
            solar.AddRange(poly);
            if (pie.Count + solar.Count == 0) return 0;
            var R = EntornoLayout.Pueblo;
            float media = EntornoLayout.CalleMedia;
            int n = 0;
            // Al pie de las fachadas: a lo largo de cada calle, pegado a las dos aceras.
            if (pie.Count > 0)
                foreach (var calle in EntornoLayout.Calles)
                {
                    var a = calle[0]; var b = calle[1]; var d = b - a; float len = d.magnitude; var dir = d / len; var normal = new Vector2(-dir.y, dir.x);
                    for (float s = AzarA(0.5f, 3f); s < len; s += AzarA(1.5f, 5f))
                    {
                        var p = a + dir * s + normal * ((rngAmb.NextDouble() < 0.5 ? -1f : 1f) * (media - 0.25f));
                        if (!LibreAmb(p, 0.3f)) continue;
                        PlantarAmb(Uno(pie), g, p, AzarA(0.4f, 0.8f), 0.05f);
                        ocupadoAmb.Add(new Vector3(p.x, p.y, 0.3f));
                        n++;
                    }
                }
            // Patios y solares: puntos al azar dentro del pueblo que no son calle, plaza ni casa.
            if (solar.Count > 0)
                for (int i = 0, puestas = 0; i < 2500 && puestas < 380; i++)
                {
                    var p = new Vector2(AzarA(R.xMin, R.xMax), AzarA(R.yMin, R.yMax));
                    if (EntornoLayout.CalleDistance(p) < media + 0.6f || EntornoLayout.PlazaDistance(p) < 1f || EnEdificio(p, 0.4f) || !LibreAmb(p, 0.5f)) continue;
                    var go = PlantarAmb(Uno(solar), g, p, AzarA(0.6f, 1.2f), 0.05f, 3f);
                    if (go.name.Contains("nettle") || go.name.Contains("weed") || go.name.Contains("grass")) go.transform.localScale *= 1.6f;   // Poly Haven viene a escala real (pequeño)
                    ocupadoAmb.Add(new Vector3(p.x, p.y, 0.5f));
                    puestas++; n++;
                }
            return n;
        }

        /// <summary>
        /// Corrales con la valla rural de Josemi detrás de las casas (plano: 21, al este de la calle de abajo, y el corral
        /// del abuelo, detrás de su casa en la calle de la Fuente), con un hueco de portón, leña, un bidón y hierba.
        /// </summary>
        static int Corrales(Transform g)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MValla) == null) { faltan.Add("valla de los corrales (" + MValla + ")"); return 0; }
            var lista = new[]
            {
                (centro: new Vector2(20f, -187f), ancho: 10f, fondo: 8f, nombre: "Corral de la calle de abajo"),
                (centro: new Vector2(20f, -199f), ancho: 10f, fondo: 7f, nombre: "Corral de la calle de abajo 2"),
                (centro: new Vector2(-40f, -130f), ancho: 12f, fondo: 7f, nombre: "Corral del abuelo"),
            };
            int n = 0;
            var rngGuardado = rng;   // Tramo() tira del azar general: se le presta el del ambiente para no mover lo que viene después
            rng = rngAmb;
            foreach (var c in lista)
            {
                if (EnEdificio(c.centro, 0f)) { Debug.LogWarning("[Valdara] «" + c.nombre + "» cae encima de una casa: no se pone."); continue; }
                var gc = Grupo(g, c.nombre);
                float hx = c.ancho / 2f, hz = c.fondo / 2f; var k = c.centro;
                var esquinas = new[] { k + new Vector2(-hx, -hz), k + new Vector2(hx, -hz), k + new Vector2(hx, hz), k + new Vector2(-hx, hz) };
                // Tres lados enteros y el cuarto con un hueco de 2,6 m para el portón.
                Tramo(MValla, gc, "Valla", esquinas[1], esquinas[2], 1.1f);
                Tramo(MValla, gc, "Valla", esquinas[2], esquinas[3], 1.1f);
                Tramo(MValla, gc, "Valla", esquinas[3], esquinas[0], 1.1f);
                var medio = (esquinas[0] + esquinas[1]) / 2f;
                Tramo(MValla, gc, "Valla", esquinas[0], medio - new Vector2(1.3f, 0f), 1.1f);
                Tramo(MValla, gc, "Valla", medio + new Vector2(1.3f, 0f), esquinas[1], 1.1f);
                // Dentro: hierba, leña y un bidón (Tripo), si están.
                var dentro = KitAmb("Hierba_Mancha_Seca", "Hierba_B_Seca", "Hierba_Mancha");
                for (int i = 0; i < 8 && dentro.Count > 0; i++)
                    PlantarAmb(Uno(dentro), gc, k + new Vector2(AzarA(-hx + 0.8f, hx - 0.8f), AzarA(-hz + 0.8f, hz - 0.8f)), AzarA(0.7f, 1.2f), 0.05f);
                Modelo(Tripo + "lena/lena.gltf", gc, "Leña", Suelo(k + new Vector2(hx - 1.2f, hz - 0.9f)), AzarA(0f, 30f), 0f, true);
                Modelo(Tripo + "bidon/bidon.gltf", gc, "Bidón", Suelo(k + new Vector2(-hx + 1f, hz - 1f)), AzarA(0f, 360f), 0f, true);
                if (c.nombre == "Corral del abuelo")
                    Modelo(Tripo + "gallinero/gallinero.gltf", gc, "Gallinero", Suelo(k + new Vector2(-hx + 2f, 0.5f)), 90f, 0f, true);
                n++;
            }
            rng = rngGuardado;
            return n;
        }
    }
}
