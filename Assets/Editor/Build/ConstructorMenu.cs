using System.Collections.Generic;
using System.IO;
using TheFog.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheFog.EditorTools.Build
{
    /// <summary>
    /// Hilo menú: construye Assets/Scenes/Menu.unity, la escena del menú principal. No se edita a mano: se rehace con
    /// THE FOG → Compilar → Construir escena del menú (y la compilación de Windows la rehace si falta).
    ///
    /// Lo que se ve: la torre de Daniel (Torre_Vigia del kit) a media distancia, con una sola luz cálida en la cabina, en
    /// una niebla sucia gris verdosa; árboles secos del kit alrededor, sobre un terreno con la tierra del bosque. Cámara
    /// baja que respira (FondoMenu) con el mismo pixelado y paleta que el juego (PixelArtCamera). Suena el viento en bucle.
    /// Solo modelos del proyecto: nada de primitivas. Semilla fija (System.Random), nunca UnityEngine.Random.
    /// </summary>
    public static class ConstructorMenu
    {
        public const string RutaEscena = "Assets/Scenes/Menu.unity";
        const string CarpetaDatos = "Assets/Scenes/Menu";
        const string Modelos = "Assets/Models/Retro/Bosque/Modelos/";
        const string Edificios = "Assets/Models/Retro/Bosque/Edificios/";
        const string Suelo = "Assets/Art/Retro/Suelo/forrest_ground_03/forrest_ground_03";
        const int Semilla = 1987;
        const float Lado = 240f, AltoMax = 12f;
        const int Resolucion = 129;

        static readonly Color ColorNiebla = new Color(0.30f, 0.31f, 0.26f);
        static readonly Vector3 SitioTorre = new Vector3(0f, 0f, 46f);
        static readonly Vector3 SitioCamara = new Vector3(-4.5f, 1.55f, -6f);

        [MenuItem("THE FOG/Compilar/Construir escena del menú", false, 10)]
        public static void ConstruirDesdeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Construir();
        }

        /// <summary>Rehace y guarda la escena. Devuelve false si falta algo imprescindible (lo dice en la consola).</summary>
        public static bool Construir()
        {
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var azar = new System.Random(Semilla);
            if (!AssetDatabase.IsValidFolder(CarpetaDatos)) AssetDatabase.CreateFolder("Assets/Scenes", "Menu");

            // Niebla y luz ambiente: sucias, frías, sin cielo.
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ColorNiebla;
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.21f, 0.19f);

            var raiz = new GameObject("MENÚ · ESCENARIO").transform;
            var terreno = Terreno(raiz, azar);

            // La torre
            var torre = Instanciar(Edificios + "Torre_Vigia.fbx", "TORRE DE DANIEL", raiz);
            if (torre == null) { Debug.LogError("[Menú] Falta el modelo Torre_Vigia.fbx: no se construye la escena."); return false; }
            torre.transform.position = EnSuelo(terreno, SitioTorre) + Vector3.up * 0.05f;
            torre.transform.rotation = Quaternion.Euler(0f, 205f, 0f);
            Bounds bt = Limites(torre);

            // La luz de la cabina: lo único cálido del cuadro.
            var luzGo = new GameObject("Luz cabina");
            luzGo.transform.SetParent(raiz, false);
            luzGo.transform.position = new Vector3(bt.center.x, bt.max.y - Mathf.Min(2.2f, bt.size.y * 0.18f), bt.center.z) + (SitioCamara - bt.center).normalized * 0.6f;
            var luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.70f, 0.40f);
            luz.intensity = 4f;
            luz.range = 11f;
            luz.shadows = LightShadows.Soft;

            // Una luna que casi no llega.
            var lunaGo = new GameObject("Luna");
            lunaGo.transform.SetParent(raiz, false);
            lunaGo.transform.rotation = Quaternion.Euler(28f, 150f, 0f);
            var luna = lunaGo.AddComponent<Light>();
            luna.type = LightType.Directional;
            luna.color = new Color(0.55f, 0.60f, 0.68f);
            luna.intensity = 0.22f;
            luna.shadows = LightShadows.Soft;

            // Árboles secos, de semilla fija, sin tapar la torre.
            var arboles = new List<GameObject>();
            foreach (string n in new[] { "Arbol_A_Seco", "Arbol_B_Seco", "Arbol_C_Seco", "Arbol_D_Seco", "Arbol_E_Seco", "Pino_A_Seco", "Pino_B_Seco", "Pino_C_Seco", "Pino_D_Seco" })
            {
                var m = AssetDatabase.LoadAssetAtPath<GameObject>(Modelos + n + ".fbx");
                if (m != null) arboles.Add(m); else Debug.LogWarning("[Menú] Falta el modelo " + n + ".fbx");
            }
            var bosque = new GameObject("Árboles secos").transform;
            bosque.SetParent(raiz, false);
            int puestos = 0;
            Vector3 haciaTorre = (SitioTorre - SitioCamara); haciaTorre.y = 0f; haciaTorre.Normalize();
            for (int i = 0; i < 400 && puestos < 34 && arboles.Count > 0; i++)
            {
                float ang = (float)(azar.NextDouble() * System.Math.PI * 2.0), dist = 7f + (float)azar.NextDouble() * 70f;
                var p = SitioCamara + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * dist;
                Vector3 d = p - SitioCamara; d.y = 0f;
                float lateral = Vector3.Cross(haciaTorre, d.normalized).magnitude * d.magnitude;
                if (Vector3.Dot(d, haciaTorre) > 0f && lateral < 6f + d.magnitude * 0.06f) continue;   // el pasillo hasta la torre, libre
                if (Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(SitioTorre.x, 0f, SitioTorre.z)) < 8f) continue;
                var a = (GameObject)PrefabUtility.InstantiatePrefab(arboles[azar.Next(arboles.Count)], bosque);
                a.name = "Árbol seco " + puestos;
                a.transform.position = EnSuelo(terreno, p) - Vector3.up * 0.1f;
                a.transform.rotation = Quaternion.Euler(0f, (float)azar.NextDouble() * 360f, 0f);
                a.transform.localScale = Vector3.one * (0.85f + (float)azar.NextDouble() * 0.4f);
                puestos++;
            }

            // La cámara
            var camGo = new GameObject("Cámara del menú");
            camGo.transform.position = EnSuelo(terreno, SitioCamara) + Vector3.up * SitioCamara.y;
            camGo.transform.LookAt(new Vector3(bt.center.x, bt.min.y + bt.size.y * 0.62f, bt.center.z));
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColorNiebla;
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 160f;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            var pixel = camGo.AddComponent<TheFog.Pixel.PixelArtCamera>();
            pixel.paleta = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Pixel/paleta_thefog.png");
            pixel.shader = Shader.Find("TheFog/PixelPaleta");
            pixel.fidelidad = 0.45f;
            pixel.tramado = 0.25f;
            var fondo = camGo.AddComponent<FondoMenu>();
            fondo.luzCalida = luz;
            fondo.nieblaBase = RenderSettings.fogDensity;

            // El viento
            var viento = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/Ambiente/viento_bucle.wav");
            if (viento != null)
            {
                var fuente = camGo.AddComponent<AudioSource>();
                fuente.clip = viento; fuente.loop = true; fuente.playOnAwake = true; fuente.volume = 0.35f; fuente.spatialBlend = 0f;
            }
            else Debug.LogWarning("[Menú] Falta Audio/Ambiente/viento_bucle.wav: el menú queda en silencio.");

            // La letra
            new GameObject("MENÚ PRINCIPAL").AddComponent<MenuPrincipal>();

            bool ok = EditorSceneManager.SaveScene(escena, RutaEscena);
            Debug.Log(ok ? "[Menú] Escena del menú construida: " + RutaEscena + " (" + puestos + " árboles)." : "[Menú] No se pudo guardar " + RutaEscena);
            return ok;
        }

        static GameObject Instanciar(string ruta, string nombre, Transform padre)
        {
            var m = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (m == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(m, padre);
            go.name = nombre;
            return go;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position + Vector3.up * 8f, new Vector3(4f, 16f, 4f));
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Terrain Terreno(Transform raiz, System.Random azar)
        {
            string ruta = CarpetaDatos + "/TerrenoMenu.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(ruta);
            if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, ruta); }
            td.heightmapResolution = Resolucion;
            td.size = new Vector3(Lado, AltoMax, Lado);
            string rutaCapa = CarpetaDatos + "/TierraMenu.terrainlayer";
            var capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(rutaCapa);
            if (capa == null) { capa = new TerrainLayer(); AssetDatabase.CreateAsset(capa, rutaCapa); }
            capa.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Suelo + "_Color.jpg");
            capa.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Suelo + "_NormalGL.jpg");
            capa.tileSize = new Vector2(3f, 3f);
            capa.smoothness = 0.04f;
            if (capa.diffuseTexture == null) Debug.LogWarning("[Menú] Falta la textura " + Suelo + "_Color.jpg");
            EditorUtility.SetDirty(capa);
            td.terrainLayers = new[] { capa };
            // Suelo casi llano con lomas suaves; la torre sobre un pequeño alto. Desfase del ruido de semilla fija.
            float ox = (float)azar.NextDouble() * 100f, oz = (float)azar.NextDouble() * 100f;
            var h = new float[Resolucion, Resolucion];
            for (int zi = 0; zi < Resolucion; zi++)
                for (int xi = 0; xi < Resolucion; xi++)
                {
                    float x = -Lado / 2f + Lado * xi / (Resolucion - 1), z = -Lado / 2f + Lado * zi / (Resolucion - 1);
                    float alto = 1.2f + Mathf.PerlinNoise(ox + x * 0.035f, oz + z * 0.035f) * 2.2f + Mathf.PerlinNoise(ox + x * 0.12f, oz + z * 0.12f) * 0.4f;
                    float dt = Vector2.Distance(new Vector2(x, z), new Vector2(SitioTorre.x, SitioTorre.z));
                    alto += Mathf.Clamp01(1f - dt / 30f) * 1.6f;
                    h[zi, xi] = Mathf.Clamp01(alto / AltoMax);
                }
            td.SetHeights(0, 0, h);
            EditorUtility.SetDirty(td);
            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terreno";
            go.transform.SetParent(raiz, false);
            go.transform.position = new Vector3(-Lado / 2f, 0f, -Lado / 2f);
            return go.GetComponent<Terrain>();
        }

        static Vector3 EnSuelo(Terrain t, Vector3 p)
        {
            float y = t != null ? t.SampleHeight(new Vector3(p.x, 0f, p.z)) + t.transform.position.y : 0f;
            return new Vector3(p.x, y, p.z);
        }
    }
}
