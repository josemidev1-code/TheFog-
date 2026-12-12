using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheFog.EditorTools.Entorno;
using TheFog.Valdara;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheFog.EditorTools.Valdara
{
    /// <summary>
    /// Escena propia del pueblo (Assets/Scenes/Valdara.unity), con el mismo aspecto que el bosque.
    /// - Copia de TorreDaniel el terreno (TERRENO), Daniel (EntornoWalker, el mismo controlador que en el bosque),
    ///   la luna, el post-proceso, los sistemas y la niebla, igual que hace BosqueBuilder.
    /// - Levanta el pueblo llamando a PuebloBuilder.Build() (calles, plaza, ayuntamiento, iglesia, bar, casas).
    /// - Encima pone la «vida detenida» SOLO con modelos que ya hay en el proyecto (si falta alguno, no pone nada en su
    ///   lugar y lo apunta en la consola): furgoneta a la entrada, coche tapado, carro, mesas y sillas del bar, farolas de
    ///   Josemi, cartel de entrada y valla de la zona acordonada.
    /// - Marca las puertas de las casas habitadas como llamables (PuertaLlamable, con id) y pone las anclas del guion.
    /// - Cámara como en el bosque: pixelada a 540, fidelidad 0,45, tramado 0,25, plano lejano 130 m.
    /// Semilla fija (1987, System.Random propio): mismo resultado cada vez. Rehace la escena entera.
    /// Norma de Josemi: nada de cubos ni primitivas haciendo de objetos. Los límites del pueblo son colliders sin malla.
    /// </summary>
    public static partial class ValdaraBuilder
    {
        public const string ScenePath = "Assets/Scenes/Valdara.unity";
        const string TorrePath = "Assets/Scenes/TorreDaniel.unity";
        const int Semilla = 1987;
        const float Lejos = 130f;   // igual que el bosque: la niebla ya lo tapa todo antes

        /// <summary>
        /// Canon: el 12/11 a las 04:00 se va la luz en todo Valdara. Con true, el pueblo está apagado: farolas, faroles y
        /// ventanas sin luz (las luces quedan desactivadas, no borradas, para que otra capa pueda devolver la corriente).
        /// Solo quedan tres puntos cálidos aislados: la radio de la casa de la puerta entreabierta, una ventana al fondo
        /// de la calle sur y el rosetón de la iglesia (velas). Con false, el pueblo queda como lo deja PuebloBuilder.
        /// </summary>
        public const bool Apagon = true;
        /// <summary>Más espesa que el bosque (0,024): cada calle se pierde a 40–50 m y la plaza no se ve entera desde una esquina.</summary>
        public const float DensidadNiebla = 0.032f;
        /// <summary>Gris sucio que tira a amarillo verdoso (la del bosque es 0,205 / 0,235 / 0,224, más azulada). Misma luminancia.</summary>
        public static readonly Color ColorNiebla = new Color(0.226f, 0.230f, 0.180f);
        /// <summary>Luz de sodio de las farolas de la plaza: naranja, que tiembla y se corta.</summary>
        public static readonly Color Sodio = new Color(1f, 0.52f, 0.16f);

        // ---- Modelos que ya están en el proyecto (si no existen, se saltan y se apuntan) ----
        const string Kit = "Assets/Models/Retro/Bosque/Edificios/";          // pack Elbolilloduro (CC0), el mismo del bosque
        const string PolyRetro = "Assets/Models/Retro/PolyHaven/";
        const string PolyOpt = "Assets/Models/Optimized/PolyHaven/";
        const string Opt = "Assets/Models/Optimized/";                       // modelos de Josemi optimizados
        const string Tripo = "Assets/Models/Retro/Tripo/";
        public const string MFurgoneta = Kit + "Coche.fbx";
        public const string MTaza = Kit + "Prop_Cup.fbx";
        public const string MPlatos = Kit + "Prop_dishes.fbx";
        public const string MComida = Kit + "Prop_Food.fbx";
        public const string MRadio = Tripo + "radio_antigua/radio_antigua.gltf";                              // la radio de Josemi
        public const string MRadioAlt = PolyRetro + "vintage_radio_transceiver/vintage_radio_transceiver_1k.gltf";
        public const string MMesaCasa = PolyRetro + "painted_wooden_table/painted_wooden_table_1k.gltf";
        public const string MTele = PolyRetro + "television_02/television_02_1k.gltf";
        public const string MSilueta = "Assets/Models/Retro/Bosque/Figura/Silueta.fbx";               // la del sendero del bosque
        const string MatSilueta = "Assets/Models/Retro/Bosque/Materiales/Silueta.mat";
        public const string MCocheTapado = PolyOpt + "covered_car/covered_car.gltf";
        public const string MCarro = Tripo + "carro/carro.gltf";
        public const string MMesaBar = PolyRetro + "wooden_table_02/wooden_table_02_1k.gltf";
        public const string MSillaBar = PolyRetro + "painted_wooden_chair_01/painted_wooden_chair_01_1k.gltf";
        public const string MBarriles = PolyRetro + "wooden_barrels_01/wooden_barrels_01_1k.gltf";
        public const string MCaja = PolyOpt + "wooden_crate_02/wooden_crate_02.gltf";
        public const string MFarola = Opt + "ENV_Farola-FAROLA DE VALDARA.glb";
        public const string MCartel = Opt + "ENV_CartelValdara-CARTEL DE ENTRADA A VALDARA.glb";
        public const string MValla = Opt + "ENV_VallaMadera-VALLA RURAL DE VALDARA.glb";

        // ---- Lugares (XZ del mundo; el trazado del pueblo es el de EntornoLayout) ----
        /// <summary>Donde para la furgoneta: el camino de la casa de Daniel, justo antes de la calle norte (Real).</summary>
        public static readonly Vector2 Llegada = new Vector2(-4.4f, -99f);
        /// <summary>Daniel aparece junto a la furgoneta, mirando calle abajo, hacia la plaza.</summary>
        public static readonly Vector2 InicioDaniel = new Vector2(-1.2f, -103.5f);
        public static readonly Vector2 MiraDaniel = new Vector2(0f, -150f);
        /// <summary>Fondo de la calle sur, donde se corta el paso (zona acordonada).</summary>
        public static readonly Vector2 Acordonada = new Vector2(0f, -195f);

        // Anclas del guion: nombre del objeto → id.
        public static readonly string[][] Anclas =
        {
            new[] { "Ancla Llegada furgoneta", "llegada_furgoneta" },
            new[] { "Ancla Puerta del vecino", "puerta_vecino" },
            new[] { "Ancla Dispensario", "dispensario" },
            new[] { "Ancla Zona acordonada", "zona_acordonada" },
            new[] { "Ancla Bar", "bar" },
            new[] { "Ancla Plaza", "plaza" },
        };
        public const string IdVecino = "vecino", IdDispensario = "dispensario", IdCasaRadio = "casa_radio";

        static System.Random rng;
        static GameObject plantillaNiebla;
        static Terrain terrain;
        static readonly List<string> faltan = new List<string>();
        static readonly List<string> puestos = new List<string>();

        [MenuItem("THE FOG/Valdara/1. Construir escena de Valdara")]
        public static void Construir()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[Valdara] Guarda antes la escena abierta."); return; }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TorrePath) == null) { Debug.LogError("[Valdara] Falta " + TorrePath + " (de ahí salen Daniel, la luz y la niebla)."); return; }

            faltan.Clear(); puestos.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CopiarDeTorre(scene);
            SceneManager.SetActiveScene(scene);
            if (RenderSettings.fogMode != FogMode.Linear) RenderSettings.fogDensity = DensidadNiebla;
            RenderSettings.fogColor = ColorNiebla;

            terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            if (terrain == null)
            {
                Debug.LogWarning("[Valdara] TorreDaniel no tiene TERRENO: se construye con SueloBuilder.");
                SueloBuilder.Build();
                terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            }

            SueloDeValdara();   // mismo relieve, pintado de monte, prado y tierra en vez de la tierra seca de la torre (ValdaraBuilder.Suelo.cs)

            // El pueblo, tal cual lo hace PuebloBuilder (misma semilla, mismo resultado que en TorreDaniel).
            PuebloBuilder.Build();
            var pueblo = GameObject.Find("PUEBLO DE VALDARA");
            if (pueblo == null) { Debug.LogError("[Valdara] PuebloBuilder no ha creado «PUEBLO DE VALDARA»."); return; }

            rng = new System.Random(Semilla);
            var vida = new GameObject("VALDARA VIDA").transform;
            Physics.SyncTransforms();
            CosasDeTripo(pueblo.transform, vida);   // casas, pisos, coches y mobiliario de Tripo (ValdaraBuilder.Tripo.cs)
            PlazaDeCodex(pueblo.transform, vida);   // fuente, ayuntamiento, portada y campanas de Codex (ValdaraBuilder.Plaza.cs)
            Physics.SyncTransforms();
            Farolas(pueblo.transform);
            if (Apagon) ApagarPueblo(pueblo.transform);
            FarolasDeSodio(pueblo.transform);
            Humedad(pueblo.transform);
            Entrada(Grupo(vida, "Entrada"));
            Bar(pueblo.transform, Grupo(vida, "Bar"));
            Vehiculos(Grupo(vida, "Vehiculos aparcados"));
            ZonaAcordonada(Grupo(vida, "Zona acordonada"));
            Ambiente(pueblo.transform);   // monte, paseo, hierba, corrales (ValdaraBuilder.Ambiente.cs)
            faltan.Add("ropa tendida (no hay modelo de tendedero ni de ropa en el proyecto)");
            faltan.Add("bicicleta tirada en la calle (no hay modelo)");
            var puertas = Puertas(pueblo.transform);
            var radio = CasaDeLaRadio(puertas, Grupo(vida, "Casa de la radio"));
            var tele = CasaDeLaTele(puertas, Grupo(vida, "Casa de la tele"));
            Siluetas(new GameObject("SILUETAS").transform);
            NieblaBaja(new GameObject("NIEBLA BAJA").transform);
            Sonidos(new GameObject("SONIDOS AMBIENTE").transform, pueblo.transform, puertas, radio, tele);
            AnclasDelGuion(new GameObject("ANCLAS DEL GUION").transform, pueblo.transform, puertas);
            Limites(new GameObject("LIMITES (invisibles)").transform);
            ColocarDaniel();
            // Hilo degradación: deja en la escena el director del pueblo por días, las plantillas de sus modelos y las puertas sin marca de estático.
            TheFog.Valdara.Degradacion.EditorTools.DegradacionEscena.Preparar();

            EditorSceneManager.SaveScene(scene, ScenePath);
            // En Build Settings, al final (no cambia la primera escena del juego).
            var lista = EditorBuildSettings.scenes.ToList();
            if (!lista.Any(s => s.path == ScenePath))
            {
                lista.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = lista.ToArray();
            }

            var sb = new StringBuilder("[Valdara] Escena construida en " + ScenePath + ". Puertas llamables: " + puertas.Count + ".\n");
            sb.AppendLine("Puesto: " + (puestos.Count > 0 ? string.Join(", ", puestos) : "(nada)"));
            sb.AppendLine("Pendiente de modelo (no se ha puesto nada en su lugar): " + (faltan.Count > 0 ? string.Join("; ", faltan) : "(nada)"));
            Debug.Log(sb.ToString());
            ValdaraComprobacion.Comprobar();
        }

        // ------------------------------------------------------------------ Copia de TorreDaniel

        /// <summary>Terreno, Daniel, la luna, el post-proceso, los sistemas y la niebla, iguales que en TorreDaniel (como BosqueBuilder.CopiarDeTorre).</summary>
        static void CopiarDeTorre(Scene dst)
        {
            var src = EditorSceneManager.OpenScene(TorrePath, OpenSceneMode.Additive);
            foreach (var name in new[] { "TERRENO", "AMBIENTE", "Daniel", "SISTEMAS", "ENTORNO TRIPO" })   // ENTORNO TRIPO: el monte y los postes que se ven desde la torre
            {
                var go = src.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                if (go == null) { Debug.LogWarning("[Valdara] TorreDaniel no tiene " + name); continue; }
                var copy = UnityEngine.Object.Instantiate(go);
                copy.name = name;
                SceneManager.MoveGameObjectToScene(copy, dst);
            }
            // Plantilla para la niebla baja: uno de los bancos de partículas de TorreDaniel (lleva su material de niebla).
            var valdara = src.GetRootGameObjects().FirstOrDefault(g => g.name == "VALDARA");
            var banco = valdara != null ? valdara.transform.Find("BancosNiebla/Banco0") : null;
            plantillaNiebla = null;
            if (banco != null)
            {
                plantillaNiebla = UnityEngine.Object.Instantiate(banco.gameObject);
                plantillaNiebla.name = "Plantilla niebla";
                SceneManager.MoveGameObjectToScene(plantillaNiebla, dst);
            }
            SceneManager.SetActiveScene(src);
            bool fog = RenderSettings.fog; var fogMode = RenderSettings.fogMode; var fogColor = RenderSettings.fogColor;
            float fogDensity = RenderSettings.fogDensity, fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance;
            var ambMode = RenderSettings.ambientMode; var amb = RenderSettings.ambientLight;
            var ambSky = RenderSettings.ambientSkyColor; var ambEq = RenderSettings.ambientEquatorColor; var ambGr = RenderSettings.ambientGroundColor;
            float ambInt = RenderSettings.ambientIntensity, refInt = RenderSettings.reflectionIntensity;
            var sky = RenderSettings.skybox; var shadow = RenderSettings.subtractiveShadowColor;
            SceneManager.SetActiveScene(dst);
            RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.ambientMode = ambMode; RenderSettings.ambientLight = amb;
            RenderSettings.ambientSkyColor = ambSky; RenderSettings.ambientEquatorColor = ambEq; RenderSettings.ambientGroundColor = ambGr;
            RenderSettings.ambientIntensity = ambInt; RenderSettings.reflectionIntensity = refInt;
            RenderSettings.skybox = sky; RenderSettings.subtractiveShadowColor = shadow;
            EditorSceneManager.CloseScene(src, true);
        }

        static void ColocarDaniel()
        {
            var daniel = GameObject.Find("Daniel");
            if (daniel == null) { Debug.LogError("[Valdara] No hay Daniel en la escena."); return; }
            var p = SueloFirme(InicioDaniel); p.y += 0.1f;   // la raíz de Daniel está a la altura de los pies (sobre la carretera si la hay)
            var mira = MiraDaniel - InicioDaniel;
            daniel.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, Mathf.Atan2(mira.x, mira.y) * Mathf.Rad2Deg, 0f));
            var cc = daniel.GetComponent<CharacterController>();
            if (cc != null) { cc.stepOffset = 0.45f; cc.slopeLimit = 50f; }   // como en el bosque: escalones y atrios
            var cam = daniel.GetComponentInChildren<Camera>();
            if (cam != null) cam.farClipPlane = Lejos;
            var pixel = daniel.GetComponentInChildren<TheFog.Pixel.PixelArtCamera>();
            if (pixel != null) { pixel.fidelidad = 0.45f; pixel.tramado = 0.25f; }   // los mismos valores que BosqueBuilder
            if (daniel.GetComponent<LlamadorPuertas>() == null) daniel.AddComponent<LlamadorPuertas>();
        }

        // ------------------------------------------------------------------ Vida detenida

        /// <summary>Las cuatro farolas de la plaza: PuebloBuilder las hace con cajas; si existe la farola de Josemi, se cambia por ella (se queda la luz).</summary>
        static void Farolas(Transform pueblo)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MFarola) == null) { faltan.Add("farola de la plaza (" + MFarola + "): se quedan las de PuebloBuilder"); return; }
            int n = 0;
            foreach (var f in pueblo.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Farola" && t.parent != null && t.parent.name == "Plaza mayor").ToList())
            {
                Light luz = null;
                for (int i = f.childCount - 1; i >= 0; i--)
                {
                    var c = f.GetChild(i);
                    if (c.GetComponent<Light>() != null) { luz = c.GetComponent<Light>(); continue; }
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
                }
                var m = Modelo(MFarola, f, "Farola de Valdara", f.position, f.eulerAngles.y + (float)rng.NextDouble() * 20f - 10f, 4.3f, true);
                if (m != null && luz != null) luz.transform.position = new Vector3(f.position.x, LimitesMundo(m).max.y - 0.5f, f.position.z);
                n++;
            }
            if (n > 0) puestos.Add(n + " farolas de Josemi en la plaza");
        }

        static void Entrada(Transform g)
        {
            // La furgoneta que trae a Daniel, parada en el camino, de cara al pueblo.
            var dir = new Vector2(0f, -110f) - Llegada;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            var furgo = Modelo(MFurgoneta, g, "Furgoneta", SueloFirme(Llegada), yaw, 0f, true);   // sobre la carretera si la hay
            if (furgo != null) puestos.Add("furgoneta (Coche.fbx del kit del bosque) a la entrada");
            // Cartel de entrada al pueblo, a la izquierda del camino según se llega.
            var cartel = Modelo(MCartel, g, "Cartel de entrada", Suelo(new Vector2(-8.2f, -104.5f)), 15f, 2.2f, true);
            if (cartel != null) puestos.Add("cartel de entrada de Josemi");
        }

        /// <summary>Bar de la plaza: dentro, dos mesas con sillas y vasos; al fondo, barriles y cajas; fuera, una mesa entre las sillas de la terraza.</summary>
        static void Bar(Transform pueblo, Transform g)
        {
            var bar = pueblo.Find("Plaza mayor/Bar");
            if (bar == null) { Debug.LogWarning("[Valdara] No encuentro el bar de PuebloBuilder."); return; }
            // Medidas del bar en PuebloBuilder: ancho = PlazaMedioZ - CalleMedia (7,8 m), fondo 10 m, fachada en z = 0,
            // el interior hacia +Z local; la puerta en x = -ancho/2 + 0,3·ancho, el escaparate a la derecha.
            float ancho = EntornoLayout.PlazaMedioZ - EntornoLayout.CalleMedia;
            int mesas = 0;
            var sillasBar = new List<Transform>();
            foreach (var z in new[] { 2.8f, 5.9f })
            {
                var centro = new Vector3(ancho * 0.18f, 0f, z);
                var mesa = Modelo(MMesaBar, g, "Mesa del bar", EnSuelo(bar.TransformPoint(centro)), bar.eulerAngles.y + 90f + Azar(-6f, 6f), 0f, true);
                if (mesa == null) break;
                mesas++;
                var bm = LimitesMundo(mesa);
                float arriba = bm.max.y;
                // Media mesa a lo largo del fondo del bar (z local), para que las sillas no se metan en ella.
                var fz = bar.forward;
                float media = Mathf.Abs(fz.x) * bm.extents.x + Mathf.Abs(fz.z) * bm.extents.z;
                // Sillas a los dos lados, mirando a la mesa (una algo separada, como si alguien se hubiera levantado).
                for (int s = -1; s <= 1; s += 2)
                {
                    var ls = centro + new Vector3(0f, 0f, s * (media + 0.3f + (s > 0 ? Azar(0.1f, 0.35f) : 0f)));
                    var mira = bar.TransformDirection(new Vector3(0f, 0f, -s));
                    // Casi bien: no miran a la mesa, miran todas a la puerta (se giran al final, con las de la terraza).
                    var silla = Modelo(MSillaBar, g, "Silla del bar", EnSuelo(bar.TransformPoint(ls)), 0f, 0f, true);
                    if (silla != null) sillasBar.Add(silla.transform);
                }
                // La mesa puesta y dejada a medias: nadie ha vuelto a por ella.
                var pt = mesa.transform.position;
                if (mesas == 1)
                {
                    // Primera mesa: la cena sin terminar y el vaso a medio beber.
                    Modelo(MComida, g, "Comida a medias", new Vector3(pt.x + Azar(-0.15f, 0.15f), arriba, pt.z + Azar(-0.15f, 0.15f)), Azar(0f, 360f), 0f, false);
                    Modelo(MPlatos, g, "Platos", new Vector3(pt.x + Azar(-0.25f, 0.25f), arriba, pt.z + Azar(-0.25f, 0.25f)), Azar(0f, 360f), 0f, false);
                    Modelo(MTaza, g, "Vaso", new Vector3(pt.x + Azar(-0.2f, 0.2f), arriba, pt.z + Azar(-0.2f, 0.2f)), Azar(0f, 360f), 0f, false);
                }
                else
                {
                    // Segunda mesa: un vaso volcado. Nada más.
                    var vaso = Modelo(MTaza, g, "Vaso volcado", new Vector3(pt.x + Azar(-0.2f, 0.2f), arriba, pt.z + Azar(-0.2f, 0.2f)), 0f, 0f, false);
                    if (vaso != null) { vaso.transform.rotation = Quaternion.Euler(0f, Azar(0f, 360f), 90f); Apoyar(vaso, arriba); }
                }
            }
            if (mesas > 0) puestos.Add(mesas + " mesas del bar (una con la cena a medias, otra con un vaso volcado)");
            else faltan.Add("mesas del bar (" + MMesaBar + ")");
            faltan.Add("barra de bar con botellero (no hay modelo de barra: el interior queda sin ella)");

            // Fondo del bar, lado de la puerta: barriles y una caja de botellas.
            if (Modelo(MBarriles, g, "Barriles", EnSuelo(bar.TransformPoint(new Vector3(-ancho / 2f + 0.9f, 0f, 8.7f))), bar.eulerAngles.y + Azar(0f, 360f), 0f, true) != null)
                puestos.Add("barriles al fondo del bar");
            Modelo(MCaja, g, "Caja", EnSuelo(bar.TransformPoint(new Vector3(-ancho / 2f + 2.1f, 0f, 9.0f))), bar.eulerAngles.y + Azar(-10f, 10f), 0f, true);

            // Todas las sillas del bar, dentro y en la terraza (las de plástico de PuebloBuilder), mirando a la puerta.
            // OJO: se supone que el frente de los modelos de Poly Haven es su +Z; si en Unity miran al revés, sumar 180 aquí.
            var puertaBar = bar.Find("PuertaCristal");
            if (puertaBar != null)
            {
                foreach (Transform c in bar) if (c.name.StartsWith("plastic_monobloc")) sillasBar.Add(c);
                foreach (var silla in sillasBar)
                {
                    var d = puertaBar.position - silla.position; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) silla.rotation = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(0f, Azar(-4f, 4f), 0f);
                }
                puestos.Add(sillasBar.Count + " sillas del bar mirando a la puerta");
            }

            // Terraza: PuebloBuilder ya pone cuatro sillas de plástico, separadas 1,3 × 1,4 m. Entre ellas solo cabe un
            // velador (mesa de bar pequeña) y no hay modelo: no se pone la mesa de madera, que se metería en las sillas.
            faltan.Add("velador de terraza (mesa de bar pequeña, redonda, de chapa o mármol)");
        }

        static void Vehiculos(Transform g)
        {
            // Coche tapado con una lona en la calle este, arrimado a la acera sur; se corre por la calle si choca con algo.
            var coche = Modelo(MCocheTapado, g, "Coche tapado", Suelo(new Vector2(30f, -152.0f)), 90f + Azar(-3f, 3f), 0f, true);
            if (coche != null) { Despejar(coche, new Vector3(1.5f, 0f, 0f)); puestos.Add("coche tapado (Poly Haven) en la calle este"); }
            else faltan.Add("coche aparcado (" + MCocheTapado + ")");
            // Carro de labranza en la calle oeste.
            var carro = Modelo(MCarro, g, "Carro", Suelo(new Vector2(-45f, -151.9f)), 90f + Azar(-5f, 5f), 0f, true);
            if (carro != null) { Despejar(carro, new Vector3(1.5f, 0f, 0f)); puestos.Add("carro (Tripo) en la calle oeste"); }
            faltan.Add("coche de época (SEAT 127 / Renault 12…): el único coche descubierto es la furgoneta");
        }

        /// <summary>Fondo de la calle sur: se corta el paso con la valla rural de Josemi (provisional: falta una valla de obra / de la Policía Municipal).</summary>
        static void ZonaAcordonada(Transform g)
        {
            float media = EntornoLayout.CalleMedia;
            int n = Tramo(MValla, g, "Valla", new Vector2(-media, Acordonada.y), new Vector2(media, Acordonada.y), 1.1f);
            if (n > 0) puestos.Add("valla de Josemi cortando la calle sur (" + n + " tramos)");
            else faltan.Add("valla de la zona acordonada (" + MValla + ")");
            faltan.Add("valla de obra o barrera de la Policía Municipal con cinta (para la zona acordonada)");
        }

        // ------------------------------------------------------------------ Apagón

        /// <summary>
        /// Todo Valdara sin luz: se desactivan las luces del pueblo y las ventanas encendidas pasan a cristal oscuro, salvo
        /// UNA al fondo de la calle sur (quién tiene luz ahí, y con qué, no se explica) y el rosetón de la iglesia (velas).
        /// </summary>
        static void ApagarPueblo(Transform pueblo)
        {
            int luces = 0;
            foreach (var l in pueblo.GetComponentsInChildren<Light>(true)) { if (l.enabled) luces++; l.enabled = false; }
            var dir = ArquiKit.MatDir + "/";
            var encendida = AssetDatabase.LoadAssetAtPath<Material>(dir + "Pueblo_VentanaEncendida.mat");
            var cristal = AssetDatabase.LoadAssetAtPath<Material>(dir + "Casa_Cristal.mat");
            var apagados = new Dictionary<string, Material>
            {
                { "Pueblo_VentanaEncendida", cristal },
                { "Casa_Bombilla", AssetDatabase.LoadAssetAtPath<Material>(dir + "Casa_Hierro.mat") },
                { "Pueblo_LetreroBar", AssetDatabase.LoadAssetAtPath<Material>(dir + "Pueblo_TablasViejas.mat") },
                { "Pueblo_RelojEsfera", AssetDatabase.LoadAssetAtPath<Material>(dir + "Pueblo_CalSucia.mat") },
            };
            // La ventana que sigue encendida: una de la calle sur, la más lejana a la plaza que haya.
            Renderer queda = null; float lejos = 0f;
            foreach (var r in pueblo.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != encendida || encendida == null || r.name != "Cristal") continue;
                if (r.transform.parent == null || r.transform.parent.parent == null || !r.transform.parent.parent.name.StartsWith("Calle sur")) continue;
                float d = EntornoLayout.Plaza.y - r.transform.position.z;
                if (d > lejos) { lejos = d; queda = r; }
            }
            int ventanas = 0;
            foreach (var r in pueblo.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null || r == queda || r.name == "Roseton") continue;
                if (apagados.TryGetValue(m.name, out var nuevo) && nuevo != null) { r.sharedMaterial = nuevo; if (m == encendida) ventanas++; }
            }
            if (queda != null)
            {
                var l = Luz("Luz ventana calle sur", queda.transform, queda.transform.position + queda.transform.parent.forward * 0.8f, new Color(1f, 0.66f, 0.36f), 0.9f, 5f);
                l.transform.SetParent(queda.transform.parent, true);
            }
            puestos.Add("apagón: " + luces + " luces desactivadas y " + ventanas + " ventanas apagadas; quedan la ventana del fondo de la calle sur" + (queda != null ? "" : " (no encontrada)") + " y el rosetón");
            faltan.Add("farol fernandino apagado: si el modelo trae bombilla emisiva, seguirá brillando en el apagón (revisar en Unity)");
        }

        static Light Luz(string nombre, Transform padre, Vector3 pos, Color color, float intensidad, float alcance)
        {
            var l = new GameObject(nombre).AddComponent<Light>();
            l.transform.SetParent(padre, false);
            l.transform.position = pos;
            l.type = LightType.Point; l.color = color; l.intensity = intensidad; l.range = alcance;
            l.shadows = LightShadows.Soft;
            return l;
        }

        // ------------------------------------------------------------------ La casa de la radio

        /// <summary>
        /// La puerta de la casa «casa_radio» entreabierta hacia dentro y, en la casa vacía, una mesa con la radio puesta y
        /// la única luz cálida de la calle (el dial). Devuelve la radio (o null) para el punto de sonido.
        /// </summary>
        static Transform CasaDeLaRadio(List<PuertaLlamable> puertas, Transform g)
        {
            var puerta = puertas.FirstOrDefault(p => p.id == IdCasaRadio);
            if (puerta == null) { Debug.LogWarning("[Valdara] No hay casa para la radio (Calle oeste, sur)."); return null; }
            var hoja = puerta.transform; var casa = hoja.parent;
            var mf = hoja.GetComponent<MeshFilter>();
            float media = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.extents.x : 0.5f;
            // Gira sobre su canto izquierdo hacia el interior (+Z local de la casa): -35° en Unity.
            hoja.RotateAround(hoja.TransformPoint(new Vector3(-media, 0f, 0f)), Vector3.up, -35f);
            hoja.gameObject.isStatic = false;
            puestos.Add("puerta entreabierta (" + puerta.casa + ")");

            // Dentro: mesa a 2,2 m de la fachada, frente a la puerta, con la radio encima.
            var lp = casa.InverseTransformPoint(hoja.position);
            var mesa = Modelo(MMesaCasa, g, "Mesa de la casa", EnSuelo(casa.TransformPoint(new Vector3(lp.x, 0f, 2.2f))), casa.eulerAngles.y + Azar(-5f, 5f), 0f, true);
            if (mesa == null) return null;
            float arriba = LimitesMundo(mesa).max.y;
            var radioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MRadio) != null ? MRadio : MRadioAlt;
            var radio = Modelo(radioPrefab, g, "Radio encendida", new Vector3(mesa.transform.position.x, arriba, mesa.transform.position.z), casa.eulerAngles.y + 180f + Azar(-15f, 15f), 0f, false);
            if (radio == null) { faltan.Add("radio para la casa vacía (" + MRadio + ")"); return null; }
            var b = LimitesMundo(radio);
            Luz("Luz radio (dial)", radio.transform, b.center - casa.forward * 0.25f, new Color(1f, 0.62f, 0.30f), 0.7f, 3.2f);
            puestos.Add("radio encendida en la casa vacía, con la luz del dial");
            faltan.Add("quinqué o vela (para justificar una luz cálida aislada en una ventana durante el apagón)");
            return radio.transform;
        }

        // ------------------------------------------------------------------ Luz de sodio

        /// <summary>
        /// Las farolas de la plaza siguen en un circuito que va y viene: luz de sodio naranja que tiembla. Una aguanta, otra
        /// se muere a tirones, una está fundida y la última parpadea de vez en cuando. Lo demás del pueblo, apagado.
        /// </summary>
        static void FarolasDeSodio(Transform pueblo)
        {
            var luces = pueblo.GetComponentsInChildren<Light>(true).Where(l => l.name == "Luz" && l.transform.parent != null && l.transform.parent.name == "Farola").ToList();
            float[][] modo = { new[] { 2.2f, 0.18f, 6f }, new[] { 1.8f, 0.7f, 14f }, new[] { 0f, 0f, 0f }, new[] { 2.0f, 0.4f, 3f } };   // intensidad, cantidad, velocidad
            for (int i = 0; i < luces.Count; i++)
            {
                var l = luces[i]; var m = modo[i % modo.Length];
                l.color = Sodio; l.range = 12f; l.shadows = LightShadows.Soft;
                l.enabled = m[0] > 0f;
                l.intensity = m[0];
                if (m[0] > 0f)
                {
                    var p = l.GetComponent<TheFog.Entorno.LuzParpadeo>();
                    if (p == null) p = l.gameObject.AddComponent<TheFog.Entorno.LuzParpadeo>();
                    p.cantidad = m[1]; p.velocidad = m[2];
                }
            }
            if (luces.Count > 0) puestos.Add(luces.Count + " farolas de sodio en la plaza (" + luces.Count(l => l.enabled) + " encendidas, parpadeando)");
            faltan.Add("farola de sodio de los 80 (báculo de chapa con globo/lámpara naranja): la de Josemi es de forja, de otra época");
        }

        // ------------------------------------------------------------------ Humedad

        /// <summary>
        /// Humedad que avanza hacia la mina: en la calle sur (la que lleva a la zona acordonada) y en las casas abandonadas
        /// la cal pasa a una cal húmeda, oscura y verdosa; en el resto, algunos zócalos ennegrecidos. Son materiales, no
        /// objetos. Las manchas de verdad (chorreones, moho en las esquinas) necesitan una textura de mancha (pendiente).
        /// </summary>
        static void Humedad(Transform pueblo)
        {
            var calHumeda = ArquiKit.Mat("Valdara_CalHumeda", "Plaster001", 1f / 2.5f, 0.32f, new Color(0.50f, 0.52f, 0.44f));
            var zocaloHumedo = ArquiKit.Mat("Valdara_ZocaloHumedo", "Concrete031", 1f / 1.5f, 0.38f, new Color(0.30f, 0.32f, 0.27f));
            int casas = 0, zocalos = 0;
            foreach (Transform fila in pueblo.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Calle ") || t.name.StartsWith("Plaza ")).ToList())
                foreach (Transform casa in fila)
                {
                    if (!casa.name.StartsWith("Casa ") && casa.name != "Corral") continue;
                    bool toda = fila.name.StartsWith("Calle sur") || casa.name.Contains("abandonada");
                    bool zocalo = toda || rng.NextDouble() < 0.35;
                    if (toda) casas++;
                    foreach (var r in casa.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var m = r.sharedMaterial; if (m == null) continue;
                        if (toda && (m.name == "Casa_CalExterior" || m.name == "Pueblo_CalSucia") && r.name != "Hastial") r.sharedMaterial = calHumeda;
                        else if (zocalo && r.name == "Zocalo") { r.sharedMaterial = zocaloHumedo; zocalos++; }
                    }
                }
            puestos.Add("humedad: " + casas + " casas con cal húmeda (calle sur y abandonadas) y " + zocalos + " zócalos ennegrecidos");
            faltan.Add("textura de mancha de humedad / moho para calcomanías (chorreones bajo ventanas, esquinas negras)");
        }

        // ------------------------------------------------------------------ La casa de la tele

        /// <summary>Otra casa vacía con una tele encendida sin emisión, vista por la ventana de abajo: luz fría y temblona.</summary>
        static Transform CasaDeLaTele(List<PuertaLlamable> puertas, Transform g)
        {
            var puerta = puertas.FirstOrDefault(p => p.casa != null && p.casa.StartsWith("Calle este, sur/") && p.id != IdCasaRadio);
            if (puerta == null) return null;
            var casa = puerta.transform.parent;
            var ventana = casa.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Cristal" && t.position.y - casa.position.y < 2.5f)
                .OrderBy(t => Vector3.Distance(t.position, puerta.transform.position)).FirstOrDefault();
            if (ventana == null) return null;
            var dentro = ventana.position + casa.forward * 1.3f;
            var mesa = Modelo(MMesaCasa, g, "Mesa de la tele", EnSuelo(dentro), casa.eulerAngles.y + 90f, 0f, true);
            if (mesa == null) return null;
            var tele = Modelo(MTele, g, "Tele con nieve", new Vector3(mesa.transform.position.x, LimitesMundo(mesa).max.y, mesa.transform.position.z),
                casa.eulerAngles.y + 180f, 0f, false);   // la pantalla hacia la ventana (comprobar el frente en Unity)
            if (tele == null) return null;
            var l = Luz("Luz tele (nieve)", tele.transform, LimitesMundo(tele).center - casa.forward * 0.35f, new Color(0.62f, 0.72f, 0.82f), 0.8f, 3.5f);
            var p = l.gameObject.AddComponent<TheFog.Entorno.LuzParpadeo>(); p.cantidad = 0.45f; p.velocidad = 22f;
            puestos.Add("tele con nieve encendida en una casa vacía (" + puerta.casa + ")");
            faltan.Add("pantalla de nieve animada para la tele (textura o material; hoy solo la luz tiembla)");
            return tele.transform;
        }

        // ------------------------------------------------------------------ Siluetas

        // x, z, giro, visible al empezar (1) o no (0). Mirando al sur = hacia la zona acordonada y la mina.
        static readonly float[][] PuntosSilueta =
        {
            new[] { 0.6f, -186f, 180f, 1f },     // 1: calle sur, delante de la valla, de espaldas
            new[] { -50f, -149.2f, 90f, 1f },   // 2: fondo de la calle oeste, mirando hacia la plaza
            new[] { 52f, -151f, 180f, 0f },     // 3: fondo de la calle este
            new[] { -13f, -82f, 200f, 0f },     // 4: camino de vuelta, detrás de la furgoneta (se ve al girarse)
            new[] { 15.5f, -163.5f, 180f, 0f }, // 5: esquina del atrio de la iglesia
        };

        /// <summary>Puntos «Silueta N» con la silueta negra del bosque, quieta a media distancia (SiluetaQuieta decide cuándo no está).</summary>
        static void Siluetas(Transform g)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MSilueta);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatSilueta);
            if (prefab == null) faltan.Add("silueta (" + MSilueta + "): quedan los puntos vacíos");
            for (int i = 0; i < PuntosSilueta.Length; i++)
            {
                var d = PuntosSilueta[i];
                var punto = new GameObject("Silueta " + (i + 1));
                punto.transform.SetParent(g, false);
                punto.transform.SetPositionAndRotation(Suelo(new Vector2(d[0], d[1])), Quaternion.Euler(0f, d[2], 0f));
                punto.AddComponent<AnclaGuion>().id = "silueta_" + (i + 1);
                var q = punto.AddComponent<SiluetaQuieta>();
                q.visibleAlEmpezar = d[3] > 0.5f;
                if (prefab == null) continue;
                var fig = PrefabUtility.InstantiatePrefab(prefab, punto.transform) as GameObject;
                if (fig == null) continue;
                fig.name = "Figura";
                // Como en el bosque: un poco más alta de lo normal; la cabeza algo ladeada en la 2.
                fig.transform.localPosition = Vector3.up * 0.02f;
                fig.transform.localRotation = Quaternion.Euler(0f, 0f, i == 1 ? 5f : 0f) * prefab.transform.rotation;
                fig.transform.localScale = prefab.transform.localScale * 1.09f;
                foreach (var r in fig.GetComponentsInChildren<Renderer>())
                {
                    if (mat != null) r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            if (prefab != null) puestos.Add(PuntosSilueta.Length + " puntos de silueta (" + PuntosSilueta.Count(x => x[3] > 0.5f) + " visibles al empezar)");
            if (mat == null) faltan.Add("material negro de la silueta (" + MatSilueta + ", lo crea el constructor del bosque): la figura saldrá con su material del FBX");
        }

        // ------------------------------------------------------------------ Niebla baja

        /// <summary>
        /// Niebla pegada al suelo por las calles: copias del banco de partículas de TorreDaniel, bajas (0,6 m), alargadas
        /// a lo largo de cada calle, amarillentas y lentas. Es un efecto, no un objeto. Más espesa hacia la calle sur.
        /// </summary>
        static void NieblaBaja(Transform g)
        {
            if (plantillaNiebla == null) { faltan.Add("niebla baja: TorreDaniel no tiene VALDARA/BancosNiebla para copiar el material"); return; }
            int n = 0;
            var tramos = new List<Vector2[]>(EntornoLayout.Calles) { new[] { new Vector2(-12f, -150f), new Vector2(12f, -150f) } };   // y la plaza
            foreach (var calle in tramos)
                for (int i = 0; i < calle.Length - 1; i++)
                {
                    var a = calle[i]; var b = calle[i + 1]; float len = Vector2.Distance(a, b);
                    var dir = (b - a) / len;
                    for (float s = 6f; s < len; s += 12f)
                    {
                        var c = a + dir * s;
                        bool sur = c.y < -165f;
                        var go = UnityEngine.Object.Instantiate(plantillaNiebla, g);
                        go.name = "Niebla baja";
                        go.transform.SetPositionAndRotation(Suelo(c) + Vector3.up * 0.35f, Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y), Vector3.up));
                        go.transform.localScale = Vector3.one;
                        var ps = go.GetComponent<ParticleSystem>();
                        if (ps == null) continue;
                        var main = ps.main;
                        main.startLifetime = 30f; main.startSpeed = 0.05f;
                        main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
                        main.startColor = new Color(0.60f, 0.60f, 0.48f, sur ? 0.42f : 0.30f);
                        main.maxParticles = sur ? 40 : 28; main.prewarm = true; main.playOnAwake = true; main.gravityModifier = 0f;
                        var em = ps.emission; em.rateOverTime = sur ? 1.5f : 1.0f;
                        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(EntornoLayout.CalleMedia * 1.8f, 0.4f, 12f);
                        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
                        vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); vel.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
                        vel.z = new ParticleSystem.MinMaxCurve(-0.15f, -0.02f);   // deriva lenta, siempre hacia el mismo lado de la calle
                        var r = go.GetComponent<ParticleSystemRenderer>(); if (r != null) r.maxParticleSize = 1.2f;
                        n++;
                    }
                }
            UnityEngine.Object.DestroyImmediate(plantillaNiebla);
            plantillaNiebla = null;
            puestos.Add(n + " bancos de niebla baja por las calles");
        }

        // ------------------------------------------------------------------ Sonidos

        /// <summary>
        /// Sitios con nombre para la capa de audio. El pueblo está en silencio; estos sonidos son pocos, sueltos y casi
        /// normales (CALIDAD.md, 3.2). Aquí no suena nada: solo se marca dónde y cómo.
        /// </summary>
        static void Sonidos(Transform g, Transform pueblo, List<PuertaLlamable> puertas, Transform radio, Transform tele)
        {
            if (tele != null)
                Sonido(g, "Sonido Tele nieve", "tele_nieve", tele.position + Vector3.up * 0.3f, true, 8f, 0.3f,
                    "Ruido blanco de una tele sin emisión detrás de una ventana. Se oye pegado a la fachada, apagado por el cristal.");
            var farola = pueblo.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == "Luz" && l.enabled && l.transform.parent != null && l.transform.parent.name == "Farola");
            if (farola != null)
                Sonido(g, "Sonido Farola zumbido", "farola_zumbido", farola.transform.position, true, 7f, 0.25f,
                    "El zumbido eléctrico de la lámpara de sodio, con chasquidos cuando se corta. Que se calle a la vez que la luz.");
            Sonido(g, "Sonido Tarareo lejano", "tarareo_lejano", Suelo(new Vector2(0f, -190f)) + Vector3.up * 1.5f, false, 35f, 0.2f,
                "Alguien tararea siempre la misma frase, muy bajo, al fondo de la calle sur (donde está la Silueta 1). Se corta si Daniel se acerca.", 120f, 300f);
            var aRadio = radio != null ? radio.position : puertas.FirstOrDefault(p => p.id == IdCasaRadio)?.transform.position;
            if (aRadio.HasValue)
                Sonido(g, "Sonido Radio casa", "radio_casa", aRadio.Value + Vector3.up * 0.2f, true, 9f, 0.35f,
                    "Una emisora mal sintonizada, bajita, en una casa con la puerta abierta y nadie dentro. Música de baile o el parte, entre estática. Se oye desde la calle a pocos metros, nunca desde lejos.");
            Sonido(g, "Sonido Perro lejano", "perro_lejano", Suelo(new Vector2(78f, -228f)) + Vector3.up, false, 140f, 0.4f,
                "Un perro ladra tres o cuatro veces fuera del pueblo y se calla de golpe, a media serie. Muy de vez en cuando.", 90f, 240f);
            var casaPersiana = pueblo.Find("Calles/Calle este, norte");
            var pPersiana = casaPersiana != null && casaPersiana.childCount > 1 ? casaPersiana.GetChild(1).position + Vector3.up * 4f : Suelo(new Vector2(30f, -146.8f)) + Vector3.up * 4f;
            Sonido(g, "Sonido Persiana", "persiana", pPersiana, false, 22f, 0.45f,
                "Una persiana de madera mal enrollada que golpea con el aire. Dos golpes, pausa larga. Que se parezca a alguien llamando.", 25f, 70f);
            var porton = pueblo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Porton");
            if (porton != null)
                Sonido(g, "Sonido Puerta batiendo", "puerta_batiendo", porton.position, false, 18f, 0.4f,
                    "El portón de un corral que cede y vuelve con el viento. Un crujido largo y un golpe seco.", 35f, 90f);
            Sonido(g, "Sonido Fuente goteo", "fuente_goteo", Suelo(EntornoLayout.Plaza) + Vector3.up * 1.2f, true, 10f, 0.3f,
                "Gotas sueltas en el pilón (el caño casi seco). Lo único que suena en la plaza. Si para, que se note.");
            Sonido(g, "Sonido Pasos esquina", "pasos_esquina", Suelo(new Vector2(-14f, -155f)), false, 16f, 0.3f,
                "Pasos sobre empedrado tras la esquina de la calle oeste con la plaza, a otro ritmo que los de Daniel; uno arrastrado. Muy raro (una vez por visita como mucho) y nunca hay nadie al asomarse.", 300f, 600f);
            var campanario = pueblo.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Campanario");
            if (campanario != null)
                Sonido(g, "Sonido Campanario viento", "campanario_viento", campanario.position + Vector3.up * 14.5f, false, 60f, 0.25f,
                    "El viento en el campanario y, muy de tarde en tarde, la campana que roza el badajo sin llegar a tocar.", 60f, 180f);
            var disp = puertas.FirstOrDefault(p => p.id == IdDispensario);
            if (disp != null)
                Sonido(g, "Sonido Generador dispensario", "generador_dispensario", disp.transform.position + disp.transform.parent.forward * 4f, true, 20f, 0.3f,
                    "Propuesta (depende del canon): un grupo electrógeno pequeño en el patio del dispensario. El único zumbido del pueblo: seguridad. Si un día no suena, es mala señal.");
        }

        static void Sonido(Transform g, string nombre, string id, Vector3 pos, bool bucle, float distancia, float volumen, string notas, float cadaMin = 0f, float cadaMax = 0f)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(g, false);
            go.transform.position = pos;
            var s = go.AddComponent<PuntoSonido>();
            s.id = id; s.bucle = bucle; s.distanciaMax = distancia; s.volumen = volumen; s.notas = notas;
            if (!bucle) s.intervalo = new Vector2(cadaMin, cadaMax);
        }

        // ------------------------------------------------------------------ Puertas llamables

        /// <summary>Hoja «Puerta» de cada casa habitada de PuebloBuilder: collider (ya no se entra en la casa hueca) y PuertaLlamable con id.</summary>
        static List<PuertaLlamable> Puertas(Transform pueblo)
        {
            var lista = new List<PuertaLlamable>();
            Transform vecino = PrimeraCasa(pueblo, "Calles/Calle norte, oeste");      // la primera casa según se entra al pueblo
            // Canon pendiente: el dispensario de Elena no tiene edificio propio en PuebloBuilder; se usa la primera casa
            // habitada de la plaza, lado este norte. Cuando haya edificio, cambiar solo esta línea.
            Transform dispensario = PrimeraCasa(pueblo, "Plaza mayor/Plaza este norte");
            // La casa de la puerta entreabierta y la radio encendida (no hay nadie).
            Transform casaRadio = PrimeraCasa(pueblo, "Calles/Calle oeste, sur");
            foreach (var hoja in pueblo.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Puerta").ToList())
            {
                var casa = hoja.parent;
                if (casa == null || !casa.name.StartsWith("Casa ") || casa.name.Contains("abandonada")) continue;
                var fila = casa.parent;
                if (hoja.GetComponent<Collider>() == null) hoja.gameObject.AddComponent<BoxCollider>();   // se ajusta a la malla de la hoja
                var p = hoja.GetComponent<PuertaLlamable>();
                if (p == null) p = hoja.gameObject.AddComponent<PuertaLlamable>();
                p.id = casa == vecino ? IdVecino : casa == dispensario ? IdDispensario : casa == casaRadio ? IdCasaRadio
                     : Slug(fila != null ? fila.name : "") + "." + Slug(casa.name);
                p.casa = (fila != null ? fila.name + "/" : "") + casa.name;
                p.rotulo = "llamar";
                lista.Add(p);
            }
            if (vecino == null) Debug.LogWarning("[Valdara] No hay casa habitada en «Calle norte, oeste» para la puerta del vecino.");
            if (dispensario == null) Debug.LogWarning("[Valdara] No hay casa habitada en «Plaza este norte» para el dispensario.");
            return lista;
        }

        static Transform PrimeraCasa(Transform pueblo, string fila)
        {
            var f = pueblo.Find(fila);
            if (f == null) return null;
            foreach (Transform c in f)
                if (c.name.StartsWith("Casa ") && !c.name.Contains("abandonada") && c.Find("Puerta") != null) return c;
            return null;
        }

        static string Slug(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
                else if ((ch == ' ' || ch == ',' || ch == '-' || ch == '_') && sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            return sb.ToString().Trim('_');
        }

        // ------------------------------------------------------------------ Anclas del guion

        static void AnclasDelGuion(Transform g, Transform pueblo, List<PuertaLlamable> puertas)
        {
            var aPueblo = (MiraDaniel - Llegada);
            Ancla(g, 0, Suelo(Llegada), new Vector3(aPueblo.x, 0f, aPueblo.y));
            DelanteDe(g, 1, puertas.FirstOrDefault(p => p.id == IdVecino)?.transform);
            DelanteDe(g, 2, puertas.FirstOrDefault(p => p.id == IdDispensario)?.transform);
            Ancla(g, 3, Suelo(Acordonada + new Vector2(0f, 3.5f)), Vector3.back);
            DelanteDe(g, 4, pueblo.Find("Plaza mayor/Bar/PuertaCristal"));
            Ancla(g, 5, Suelo(EntornoLayout.Plaza + new Vector2(0f, 6f)), Vector3.back);   // al norte de la fuente, mirándola
        }

        /// <summary>Ancla a 1,4 m delante de una puerta (del lado de la calle), mirando a la puerta.</summary>
        static void DelanteDe(Transform g, int i, Transform puerta)
        {
            if (puerta == null) { Debug.LogWarning("[Valdara] Sin sitio para «" + Anclas[i][0] + "»: se deja en la plaza."); Ancla(g, i, Suelo(EntornoLayout.Plaza), Vector3.back); return; }
            var edificio = puerta.parent;                       // la fachada de PuebloBuilder mira a la calle por -Z local
            var fuera = -edificio.forward; fuera.y = 0f; fuera.Normalize();
            var p = puerta.position + fuera * 1.4f;
            Ancla(g, i, Suelo(new Vector2(p.x, p.z)), -fuera);
        }

        static void Ancla(Transform g, int i, Vector3 pos, Vector3 mira)
        {
            var go = new GameObject(Anclas[i][0]);
            go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira.sqrMagnitude > 0.001f ? mira : Vector3.forward, Vector3.up));
            go.AddComponent<AnclaGuion>().id = Anclas[i][1];
        }

        // ------------------------------------------------------------------ Límites

        /// <summary>Paredes invisibles (solo collider, sin malla) alrededor del pueblo y de la llegada: el resto del terreno está vacío en esta escena.</summary>
        static void Limites(Transform g)
        {
            var r = EntornoLayout.Pueblo;
            float x0 = r.xMin - 2f, x1 = r.xMax + 2f, z0 = r.yMin - 2f, z1 = -86f;   // por el norte, hasta pasada la furgoneta
            Pared(g, new Vector3((x0 + x1) / 2f, 0f, z1), new Vector3(x1 - x0, 8f, 1f));
            Pared(g, new Vector3((x0 + x1) / 2f, 0f, z0), new Vector3(x1 - x0, 8f, 1f));
            Pared(g, new Vector3(x0, 0f, (z0 + z1) / 2f), new Vector3(1f, 8f, z1 - z0));
            Pared(g, new Vector3(x1, 0f, (z0 + z1) / 2f), new Vector3(1f, 8f, z1 - z0));
        }

        static void Pared(Transform g, Vector3 centro, Vector3 tam)
        {
            var go = new GameObject("Limite");
            go.transform.SetParent(g, false);
            go.transform.position = new Vector3(centro.x, Suelo(new Vector2(centro.x, centro.z)).y + tam.y / 2f - 1f, centro.z);
            go.AddComponent<BoxCollider>().size = tam;
            go.isStatic = true;
        }

        // ------------------------------------------------------------------ Utilidades

        static Transform Grupo(Transform padre, string nombre)
        {
            var t = new GameObject(nombre).transform; t.SetParent(padre, false); return t;
        }

        static float Azar(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static Vector3 Suelo(Vector2 xz)
        {
            float y = terrain != null ? terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y : 0f;
            return new Vector3(xz.x, y, xz.y);
        }

        static Vector3 EnSuelo(Vector3 p) => Suelo(new Vector2(p.x, p.z));

        /// <summary>
        /// Pone un modelo del proyecto con su base en pos.y. alto > 0: se escala para que mida eso de alto (modelos de
        /// Josemi sin escala real); alto = 0: tamaño original (Poly Haven y el kit ya vienen en metros).
        /// Si el modelo no existe no pone nada y lo apunta en «faltan».
        /// </summary>
        static GameObject Modelo(string ruta, Transform padre, string nombre, Vector3 pos, float yaw, float alto, bool colision)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (prefab == null) { if (!faltan.Any(f => f.Contains(ruta))) faltan.Add(nombre.ToLowerInvariant() + " (" + ruta + ")"); return null; }
            var go = PrefabUtility.InstantiatePrefab(prefab, padre) as GameObject;
            if (go == null) go = UnityEngine.Object.Instantiate(prefab, padre);
            go.name = nombre;
            // glTFast, con un solo nodo raíz, deja el giro y la escala de ese nodo en la raíz del prefab (la farola y el
            // cartel de Josemi vienen de Blender con +90° en X para ponerlos de pie). Pisarlos los tumbaba: se conservan.
            bool gltf = ruta.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase) || ruta.EndsWith(".gltf", System.StringComparison.OrdinalIgnoreCase);
            var giroPrefab = gltf ? prefab.transform.localRotation : Quaternion.identity;
            var escalaPrefab = gltf ? prefab.transform.localScale : Vector3.one;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f) * giroPrefab);
            go.transform.localScale = escalaPrefab;
            var b = LimitesMundo(go);
            if (alto > 0f && b.size.y > 0.001f)
            {
                go.transform.localScale = escalaPrefab * (alto / b.size.y);
                b = LimitesMundo(go);
            }
            go.transform.position += Vector3.up * (pos.y - b.min.y);   // apoyado en el suelo, sea donde sea su pivote
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            if (colision && go.GetComponentInChildren<Collider>() == null)
            {
                var lb = LimitesLocales(go);
                if (lb.size.sqrMagnitude > 0f) { var c = go.AddComponent<BoxCollider>(); c.center = lb.center; c.size = lb.size; }
            }
            Physics.SyncTransforms();
            return go;
        }

        /// <summary>Baja o sube el objeto para que su caja toque y en esa altura (tras girarlo).</summary>
        static void Apoyar(GameObject go, float y)
        {
            var b = LimitesMundo(go);
            go.transform.position += Vector3.up * (y - b.min.y);
            Physics.SyncTransforms();
        }

        /// <summary>Copias de un modelo de a a b, una tras otra por su lado largo.</summary>
        static int Tramo(string ruta, Transform padre, string nombre, Vector2 a, Vector2 b, float alto)
        {
            var d = b - a; float len = d.magnitude; var dir = d / len;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            var prueba = Modelo(ruta, padre, nombre, Suelo(a), 0f, alto, false);
            if (prueba == null) return 0;
            var lb = LimitesLocales(prueba);
            var s = prueba.transform.localScale.x;
            bool largoEnX = lb.size.x >= lb.size.z;
            float seg = Mathf.Max(lb.size.x, lb.size.z) * s;
            UnityEngine.Object.DestroyImmediate(prueba);
            if (seg < 0.2f) return 0;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / seg - 0.15f));
            float paso = len / n;
            for (int i = 0; i < n; i++)
            {
                var c = a + dir * (paso * (i + 0.5f));
                Modelo(ruta, padre, nombre, Suelo(c), yaw + (largoEnX ? -90f : 0f) + Azar(-4f, 4f), alto, true);
            }
            return n;
        }

        /// <summary>Si el modelo se mete en una pared, un escalón u otro objeto, se corre paso a paso.</summary>
        static void Despejar(GameObject go, Vector3 paso, int intentos = 10)
        {
            for (int i = 0; i < intentos; i++)
            {
                if (!Choca(go)) return;
                go.transform.position += paso;
                Physics.SyncTransforms();
            }
            Debug.LogWarning("[Valdara] «" + go.name + "» sigue tocando algo tras correrlo " + intentos + " veces: revisarlo a mano.");
        }

        static bool Choca(GameObject go)
        {
            Physics.SyncTransforms();
            var b = LimitesMundo(go);
            var hits = Physics.OverlapBox(b.center + Vector3.up * 0.05f, b.extents * 0.92f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h is TerrainCollider || h.transform.IsChildOf(go.transform)) continue;
                return true;
            }
            return false;
        }

        public static Bounds LimitesMundo(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Caja de las mallas en el espacio local de la raíz (para un BoxCollider que gire con el modelo).</summary>
        static Bounds LimitesLocales(GameObject go)
        {
            var raiz = go.transform.worldToLocalMatrix;
            bool hay = false; var res = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var m = raiz * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var esquina = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(esquina);
                    if (!hay) { res = new Bounds(p, Vector3.zero); hay = true; } else res.Encapsulate(p);
                }
            }
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null) continue;
                var mb = smr.sharedMesh.bounds; var m = raiz * smr.transform.localToWorldMatrix;
                foreach (var p in new[] { mb.min, mb.max }) { var q = m.MultiplyPoint3x4(p); if (!hay) { res = new Bounds(q, Vector3.zero); hay = true; } else res.Encapsulate(q); }
            }
            return res;
        }
    }
}
